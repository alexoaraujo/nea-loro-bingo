using System.Net;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NeaLotoBingo.Persistencia.PostgreSQL;
using Npgsql;
using Xunit;

namespace NeaLotoBingo.Api.Testes;

[Collection("BancoRuntime")]
public sealed class DuasInstanciasApiProgramSignalRTests
{
    [Fact]
    public async Task DuasInstanciasCompletasProgramCompartilhamOutboxEBackplane()
    {
        var postgres = Environment.GetEnvironmentVariable("NEA_TEST_DATABASE_URL")
            ?? throw new InvalidOperationException("NEA_TEST_DATABASE_URL é obrigatório.");
        var redis = Environment.GetEnvironmentVariable("NEA_TEST_REDIS_CONNECTION")
            ?? throw new InvalidOperationException("NEA_TEST_REDIS_CONNECTION é obrigatório.");
        await using var fonteDados = NpgsqlDataSource.Create(postgres);
        var aplicador = new AplicadorMigracoesPostgreSQL(fonteDados);
        await aplicador.AplicarAsync(Path.Combine(AppContext.BaseDirectory, "Migrations"));

        var rodadaId = Guid.NewGuid();
        var usuarioSub = $"auth0|api-program-duas-instancias-{Guid.NewGuid():N}";
        var agora = DateTimeOffset.UtcNow;
        await using (var conexao = await fonteDados.OpenConnectionAsync())
        {
            await using (var limpeza = new NpgsqlCommand("""
                UPDATE outbox_mensagens
                   SET publicada_em_utc = @agora,
                       reservada_por = NULL,
                       reservada_ate_utc = NULL
                 WHERE publicada_em_utc IS NULL
                """, conexao))
            {
                limpeza.Parameters.AddWithValue("agora", agora);
                await limpeza.ExecuteNonQueryAsync();
            }

            await using (var rodada = new NpgsqlCommand(
                "INSERT INTO rodadas (id, estado) VALUES (@id, 'ABERTA')", conexao))
            {
                rodada.Parameters.AddWithValue("id", rodadaId);
                await rodada.ExecuteNonQueryAsync();
            }

            await using (var participantes = new NpgsqlCommand("""
                INSERT INTO participantes_rodada
                    (rodada_id, usuario_sub, associado_por, associado_em_utc)
                VALUES
                    (@id, @usuario, 'e2e|fixture', @agora),
                    (@id, 'auth0|segundo-jogador-api-program', 'e2e|fixture', @agora)
                """, conexao))
            {
                participantes.Parameters.AddWithValue("id", rodadaId);
                participantes.Parameters.AddWithValue("usuario", usuarioSub);
                participantes.Parameters.AddWithValue("agora", agora);
                await participantes.ExecuteNonQueryAsync();
            }
        }

        var prefixo = $"nea-full-api-{Guid.NewGuid():N}";
        using var instanciaA = new FabricaApiCompleta(postgres, redis, prefixo);
        using var instanciaB = new FabricaApiCompleta(postgres, redis, prefixo);

        using var httpA = instanciaA.CreateClient();
        using var httpB = instanciaB.CreateClient();
        Assert.NotNull(instanciaA.Services.GetService<NpgsqlDataSource>());
        Assert.NotNull(instanciaB.Services.GetService<NpgsqlDataSource>());
        Assert.Equal(HttpStatusCode.OK, (await httpA.GetAsync("/api/v1/saude")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await httpB.GetAsync("/api/v1/saude")).StatusCode);
        using var prontidaoA = await httpA.GetAsync("/api/v1/prontidao");
        var corpoProntidaoA = await prontidaoA.Content.ReadAsStringAsync();
        Assert.True(prontidaoA.StatusCode == HttpStatusCode.OK, corpoProntidaoA);
        using var prontidaoB = await httpB.GetAsync("/api/v1/prontidao");
        var corpoProntidaoB = await prontidaoB.Content.ReadAsStringAsync();
        Assert.True(prontidaoB.StatusCode == HttpStatusCode.OK, corpoProntidaoB);

        await using var clienteB = new HubConnectionBuilder()
            .WithUrl(new Uri(instanciaB.Server.BaseAddress, "/hubs/bingo"), opcoes =>
            {
                opcoes.Transports = HttpTransportType.LongPolling;
                opcoes.HttpMessageHandlerFactory = _ => instanciaB.Server.CreateHandler();
                opcoes.Headers.Add("X-Test-Auth", usuarioSub);
            })
            .Build();

        var recebido = new TaskCompletionSource<JsonElement>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        clienteB.On<JsonElement>("EventoRodada", evento =>
            recebido.TrySetResult(evento.Clone()));
        await clienteB.StartAsync();

        var sorteio = new RepositorioSorteioPostgreSQL(fonteDados);
        await sorteio.PersistirProximaBolaAsync(
            rodadaId, 53, $"full-program-outbox-{Guid.NewGuid():N}",
            agora.AddSeconds(1), CancellationToken.None);

        var evento = await recebido.Task.WaitAsync(TimeSpan.FromSeconds(25));
        Assert.Equal(rodadaId, evento.GetProperty("rodadaId").GetGuid());
        Assert.Equal("BOLA_SORTEADA", evento.GetProperty("tipoEvento").GetString());
        Assert.Equal(53, evento.GetProperty("conteudo").GetProperty("numero").GetInt32());

        var limite = DateTimeOffset.UtcNow.AddSeconds(10);
        var publicada = false;
        while (DateTimeOffset.UtcNow < limite && !publicada)
        {
            await using var conexao = await fonteDados.OpenConnectionAsync();
            await using var comando = new NpgsqlCommand("""
                SELECT publicada_em_utc IS NOT NULL
                  FROM outbox_mensagens
                 WHERE agregado_id = @id AND tipo_evento = 'BOLA_SORTEADA'
                 ORDER BY criada_em_utc DESC
                 LIMIT 1
                """, conexao);
            comando.Parameters.AddWithValue("id", rodadaId);
            publicada = (bool)(await comando.ExecuteScalarAsync() ?? false);
            if (!publicada)
                await Task.Delay(100);
        }
        Assert.True(publicada, "A Outbox não foi confirmada como publicada pelas instâncias completas da API.");
    }

    private sealed class FabricaApiCompleta(
        string postgres,
        string redis,
        string prefixo) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("NEA_DATABASE_URL", postgres);
            builder.UseSetting("NEA_API_INSTANCE_MODE", "multi");
            builder.UseSetting("NEA_SIGNALR_REDIS_CONNECTION", redis);
            builder.UseSetting("NEA_SIGNALR_REDIS_CHANNEL_PREFIX", prefixo);
            builder.UseSetting("NEA_OIDC_USE_LAST_KNOWN_GOOD_CONFIGURATION", "false");
            builder.ConfigureAppConfiguration((_, configuracao) =>
            {
                configuracao.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["NEA_DATABASE_URL"] = postgres,
                    ["NEA_API_INSTANCE_MODE"] = "multi",
                    ["NEA_SIGNALR_REDIS_CONNECTION"] = redis,
                    ["NEA_SIGNALR_REDIS_CHANNEL_PREFIX"] = prefixo,
                    ["NEA_OIDC_USE_LAST_KNOWN_GOOD_CONFIGURATION"] = "false"
                });
            });

            builder.ConfigureTestServices(servicos =>
            {
                servicos.AddAuthentication(opcoes =>
                {
                    opcoes.DefaultAuthenticateScheme = "TesteApiCompleta";
                    opcoes.DefaultChallengeScheme = "TesteApiCompleta";
                    opcoes.DefaultForbidScheme = "TesteApiCompleta";
                }).AddScheme<AuthenticationSchemeOptions, AutenticacaoApiCompletaHandler>(
                    "TesteApiCompleta", _ => { });
            });
        }
    }

    private sealed class AutenticacaoApiCompletaHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Request.Headers.TryGetValue("X-Test-Auth", out var valor) ||
                string.IsNullOrWhiteSpace(valor))
                return Task.FromResult(AuthenticateResult.NoResult());

            var identidade = new ClaimsIdentity(
                new[]
                {
                    new Claim("sub", valor.ToString()),
                    new Claim("role", "jogador")
                },
                Scheme.Name);
            return Task.FromResult(AuthenticateResult.Success(
                new AuthenticationTicket(new ClaimsPrincipal(identidade), Scheme.Name)));
        }
    }
}
