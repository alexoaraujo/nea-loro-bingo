using System.Net;
using System.Net.Sockets;
using System.Collections.Concurrent;
using System.Security.Claims;
using System.Text.Json;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NeaLotoBingo.Api.Servicos;
using NeaLotoBingo.Api.TempoReal;
using NeaLotoBingo.Persistencia.PostgreSQL;
using NeaLotoBingo.Persistencia.PostgreSQL.Outbox;
using Npgsql;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;
using Xunit;

namespace NeaLotoBingo.Api.Testes;

public sealed class BackplaneSignalRRedisTests
{
    [Fact]
    public async Task EventoPublicadoNaInstanciaA_EEntregueAoClienteConectadoNaInstanciaB()
    {
        var redis = Environment.GetEnvironmentVariable("NEA_TEST_REDIS_CONNECTION")
            ?? throw new InvalidOperationException("NEA_TEST_REDIS_CONNECTION é obrigatório.");
        var prefixo = $"nea-test-{Guid.NewGuid():N}";
        var (portaA, portaB) = ObterPortasLivres();
        await using var instanciaA = await CriarInstanciaAsync(portaA, redis, prefixo);
        await using var instanciaB = await CriarInstanciaAsync(portaB, redis, prefixo);
        await using var clienteB = new HubConnectionBuilder()
            .WithUrl($"http://127.0.0.1:{portaB}/hubs/distribuicao", opcoes =>
            {
                opcoes.Transports = HttpTransportType.WebSockets;
            })
            .Build();

        var recebido = new TaskCompletionSource<string>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        clienteB.On<string>("Evento", payload => recebido.TrySetResult(payload));

        await clienteB.StartAsync();
        var hub = instanciaA.Services.GetRequiredService<IHubContext<HubDistribuicaoTeste>>();
        const string evento = "outbox-evento-redis-duas-instancias";
        await hub.Clients.All.SendAsync("Evento", evento);

        Assert.Equal(evento, await recebido.Task.WaitAsync(TimeSpan.FromSeconds(10)));
    }

    [Fact]
    public async Task OutboxPublicadaPorUmaDeDuasInstanciasChegaAoClienteDaOutra()
    {
        var redis = Environment.GetEnvironmentVariable("NEA_TEST_REDIS_CONNECTION")
            ?? throw new InvalidOperationException("NEA_TEST_REDIS_CONNECTION é obrigatório.");
        var postgres = Environment.GetEnvironmentVariable("NEA_TEST_DATABASE_URL")
            ?? throw new InvalidOperationException("NEA_TEST_DATABASE_URL é obrigatório.");
        await using var fonteDados = NpgsqlDataSource.Create(postgres);
        var aplicador = new AplicadorMigracoesPostgreSQL(fonteDados);
        await aplicador.AplicarAsync(Path.Combine(AppContext.BaseDirectory, "Migrations"));

        var rodadaId = Guid.NewGuid();
        await using (var conexao = await fonteDados.OpenConnectionAsync())
        {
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
                    (@id, 'auth0|cliente-outbox-multinstancia', 'e2e|fixture', NOW()),
                    (@id, 'auth0|segundo-jogador-outbox', 'e2e|fixture', NOW())
                """, conexao))
            {
                participantes.Parameters.AddWithValue("id", rodadaId);
                await participantes.ExecuteNonQueryAsync();
            }
        }

        var prefixo = $"nea-outbox-{Guid.NewGuid():N}";
        var (portaA, portaB) = ObterPortasLivres();
        await using var instanciaA = await CriarInstanciaOutboxAsync(portaA, redis, prefixo, fonteDados);
        await using var instanciaB = await CriarInstanciaOutboxAsync(portaB, redis, prefixo, fonteDados);
        await using var cliente = new HubConnectionBuilder()
            .WithUrl($"http://127.0.0.1:{portaB}/hubs/bingo", opcoes =>
            {
                opcoes.Transports = HttpTransportType.WebSockets;
                opcoes.Headers.Add("X-Test-Auth", "valid");
            })
            .Build();

        var eventosRecebidos = new ConcurrentQueue<JsonElement>();
        var primeiroEvento = new TaskCompletionSource<JsonElement>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        cliente.On<JsonElement>("EventoRodada", evento =>
        {
            eventosRecebidos.Enqueue(evento);
            primeiroEvento.TrySetResult(evento);
        });
        await cliente.StartAsync();

        var sorteio = new RepositorioSorteioPostgreSQL(fonteDados);
        await sorteio.PersistirProximaBolaAsync(
            rodadaId, 37, $"outbox-duas-instancias-{Guid.NewGuid():N}",
            DateTimeOffset.UtcNow, CancellationToken.None);

        var recebido = await primeiroEvento.Task.WaitAsync(TimeSpan.FromSeconds(20));
        Assert.Equal("BOLA_SORTEADA", recebido.GetProperty("tipoEvento").GetString());
        Assert.Equal(rodadaId, recebido.GetProperty("rodadaId").GetGuid());
        Assert.Equal(37, recebido.GetProperty("conteudo").GetProperty("numero").GetInt32());

        await AguardarOutboxPublicadaAsync(fonteDados, rodadaId);
        await Task.Delay(TimeSpan.FromSeconds(2));
        Assert.Single(eventosRecebidos);
    }

    private static async Task AguardarOutboxPublicadaAsync(
        NpgsqlDataSource fonteDados, Guid rodadaId)
    {
        var limite = DateTimeOffset.UtcNow.AddSeconds(10);
        while (DateTimeOffset.UtcNow < limite)
        {
            await using var conexao = await fonteDados.OpenConnectionAsync();
            await using var comando = new NpgsqlCommand(
                "SELECT COUNT(*) FROM outbox_mensagens WHERE agregado_id = @id AND publicada_em_utc IS NOT NULL",
                conexao);
            comando.Parameters.AddWithValue("id", rodadaId);
            if (Convert.ToInt64(await comando.ExecuteScalarAsync()) == 1)
                return;
            await Task.Delay(100);
        }
        throw new TimeoutException("A mensagem Outbox não foi confirmada como publicada.");
    }

    private static async Task<WebApplication> CriarInstanciaOutboxAsync(
        int porta, string redis, string prefixo, NpgsqlDataSource fonteDados)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls($"http://127.0.0.1:{porta}");
        builder.Services
            .AddAuthentication("Teste")
            .AddScheme<AuthenticationSchemeOptions, AutenticacaoOutboxTesteHandler>(
                "Teste", _ => { });
        builder.Services.AddAuthorization();
        builder.Services.AddSignalR().AddStackExchangeRedis(redis, options =>
        {
            options.Configuration.ChannelPrefix = RedisChannel.Literal(prefixo);
        });
        builder.Services.AddSingleton<IUserIdProvider, IdentificadorSignalRPorSub>();
        builder.Services.AddSingleton(fonteDados);
        builder.Services.AddSingleton<RepositorioParticipacaoRodadaPostgreSQL>();
        builder.Services.AddSingleton<RepositorioApuracaoPostgreSQL>();
        builder.Services.AddSingleton<RepositorioPainelPublicoPostgreSQL>();
        builder.Services.AddHostedService<PublicadorOutboxSignalR>();

        var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapHub<HubBingo>("/hubs/bingo").RequireAuthorization();
        await app.StartAsync();
        return app;
    }

    private sealed class AutenticacaoOutboxTesteHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Request.Headers.TryGetValue("X-Test-Auth", out var valor) || valor != "valid")
                return Task.FromResult(AuthenticateResult.NoResult());
            var identidade = new ClaimsIdentity(
                new[] { new Claim("sub", "auth0|cliente-outbox-multinstancia") },
                Scheme.Name);
            return Task.FromResult(AuthenticateResult.Success(
                new AuthenticationTicket(new ClaimsPrincipal(identidade), Scheme.Name)));
        }
    }

    private static async Task<WebApplication> CriarInstanciaAsync(
        int porta, string redis, string prefixo)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls($"http://127.0.0.1:{porta}");
        builder.Services.AddSignalR().AddStackExchangeRedis(redis, options =>
        {
            options.Configuration.ChannelPrefix = RedisChannel.Literal(prefixo);
        });
        var app = builder.Build();
        app.MapHub<HubDistribuicaoTeste>("/hubs/distribuicao");
        await app.StartAsync();
        return app;
    }

    private static (int PortaA, int PortaB) ObterPortasLivres()
    {
        using var primeiro = new TcpListener(IPAddress.Loopback, 0);
        using var segundo = new TcpListener(IPAddress.Loopback, 0);
        primeiro.Start();
        segundo.Start();
        return (((IPEndPoint)primeiro.LocalEndpoint).Port,
            ((IPEndPoint)segundo.LocalEndpoint).Port);
    }
}

public sealed class HubDistribuicaoTeste : Hub { }
