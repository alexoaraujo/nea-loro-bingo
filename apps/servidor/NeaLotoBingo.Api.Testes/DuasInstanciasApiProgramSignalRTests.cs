using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.SignalR;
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
        await clienteB.StopAsync();
        await instanciaB.Services.GetRequiredService<SinalizadorDesconexaoHub>().AguardarAsync();
    }


    [Fact]
    public async Task DoisProcessosReaisProgramRecuperamOutboxAposCrashEntreEnvioEAck()
    {
        var postgres = Environment.GetEnvironmentVariable("NEA_TEST_DATABASE_URL")
            ?? throw new InvalidOperationException("NEA_TEST_DATABASE_URL é obrigatório.");
        var redis = Environment.GetEnvironmentVariable("NEA_TEST_REDIS_CONNECTION")
            ?? throw new InvalidOperationException("NEA_TEST_REDIS_CONNECTION é obrigatório.");
        await using var fonteDados = NpgsqlDataSource.Create(postgres);
        var aplicador = new AplicadorMigracoesPostgreSQL(fonteDados);
        await aplicador.AplicarAsync(Path.Combine(AppContext.BaseDirectory, "Migrations"));

        var rodadaId = Guid.NewGuid();
        var salaId = Guid.NewGuid();
        var agora = DateTimeOffset.UtcNow;
        var usuarioA = $"auth0|processo-crash-a-{Guid.NewGuid():N}";
        var usuarioB = $"auth0|processo-crash-b-{Guid.NewGuid():N}";
        var codigoSala = $"P{Guid.NewGuid():N}"[..12];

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

            await using (var sala = new NpgsqlCommand("""
                INSERT INTO salas
                    (id, codigo, nome, tipo_acesso, estado, capacidade_jogadores,
                     criada_por_sub, criada_em_utc, atualizada_em_utc)
                VALUES
                    (@id, @codigo, 'Sala processo real', 'PUBLICA', 'ATIVA', 90,
                     'e2e|fixture', @agora, @agora)
                """, conexao))
            {
                sala.Parameters.AddWithValue("id", salaId);
                sala.Parameters.AddWithValue("codigo", codigoSala);
                sala.Parameters.AddWithValue("agora", agora);
                await sala.ExecuteNonQueryAsync();
            }

            await using (var rodada = new NpgsqlCommand(
                "INSERT INTO rodadas (id, estado, sala_id) VALUES (@id, 'ABERTA', @sala)", conexao))
            {
                rodada.Parameters.AddWithValue("id", rodadaId);
                rodada.Parameters.AddWithValue("sala", salaId);
                await rodada.ExecuteNonQueryAsync();
            }

            await using (var participantes = new NpgsqlCommand("""
                INSERT INTO participantes_rodada
                    (rodada_id, usuario_sub, associado_por, associado_em_utc)
                VALUES
                    (@id, @usuarioA, 'e2e|fixture', @agora),
                    (@id, @usuarioB, 'e2e|fixture', @agora)
                """, conexao))
            {
                participantes.Parameters.AddWithValue("id", rodadaId);
                participantes.Parameters.AddWithValue("usuarioA", usuarioA);
                participantes.Parameters.AddWithValue("usuarioB", usuarioB);
                participantes.Parameters.AddWithValue("agora", agora);
                await participantes.ExecuteNonQueryAsync();
            }
        }

        var prefixo = $"nea-process-crash-{Guid.NewGuid():N}";
        var portaB = ObterPortaLivre();
        var portaA = ObterPortaLivre();
        using var processoB = IniciarApiProcesso(
            postgres, redis, prefixo, portaB,
            crashAposEnvio: false, atrasoInicialSegundos: 15);
        Process? processoA = null;

        try
        {
            await AguardarProntidaoProcessoAsync(processoB, portaB);
            processoA = IniciarApiProcesso(
                postgres, redis, prefixo, portaA,
                crashAposEnvio: true, atrasoInicialSegundos: 0);
            await AguardarProntidaoProcessoAsync(processoA, portaA);

            await using var clienteB = new HubConnectionBuilder()
                .WithUrl($"http://127.0.0.1:{portaB}/hubs/painel-publico", opcoes =>
                {
                    opcoes.Transports = HttpTransportType.WebSockets;
                })
                .Build();

            var entregas = new ConcurrentQueue<JsonElement>();
            var duasEntregas = new TaskCompletionSource<bool>(
                TaskCreationOptions.RunContinuationsAsynchronously);
            clienteB.On<JsonElement>("PainelAtualizado", evento =>
            {
                entregas.Enqueue(evento.Clone());
                if (entregas.Count >= 2)
                    duasEntregas.TrySetResult(true);
            });
            await clienteB.StartAsync();
            await clienteB.InvokeAsync("InscreverRodada", rodadaId);

            var sorteio = new RepositorioSorteioPostgreSQL(fonteDados);
            await sorteio.PersistirProximaBolaAsync(
                rodadaId, 29, $"process-crash-outbox-{Guid.NewGuid():N}",
                agora.AddSeconds(1), CancellationToken.None);

            var primeiraEntrega = await AguardarEntregaAsync(
                entregas, 1, TimeSpan.FromSeconds(20));
            var mensagemId = primeiraEntrega.GetProperty("mensagemOutboxId").GetGuid();
            Assert.Equal(rodadaId, primeiraEntrega.GetProperty("rodadaId").GetGuid());
            Assert.Equal("BOLA_SORTEADA", primeiraEntrega.GetProperty("tipoEvento").GetString());

            await processoA.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(10));
            Assert.NotEqual(0, processoA.ExitCode);

            await duasEntregas.Task.WaitAsync(TimeSpan.FromSeconds(30));
            var recebidas = entregas.ToArray();
            Assert.Equal(2, recebidas.Length);
            Assert.All(recebidas, evento =>
            {
                Assert.Equal(rodadaId, evento.GetProperty("rodadaId").GetGuid());
                Assert.Equal(mensagemId, evento.GetProperty("mensagemOutboxId").GetGuid());
            });

            var idsProcessados = new HashSet<Guid>();
            var efeitosLogicos = recebidas.Count(evento =>
                idsProcessados.Add(evento.GetProperty("mensagemOutboxId").GetGuid()));
            Assert.Equal(1, efeitosLogicos);

            var limite = DateTimeOffset.UtcNow.AddSeconds(10);
            var publicada = false;
            while (DateTimeOffset.UtcNow < limite && !publicada)
            {
                await using var conexao = await fonteDados.OpenConnectionAsync();
                await using var comando = new NpgsqlCommand("""
                    SELECT publicada_em_utc IS NOT NULL
                      FROM outbox_mensagens
                     WHERE id = @id
                    """, conexao);
                comando.Parameters.AddWithValue("id", mensagemId);
                publicada = (bool)(await comando.ExecuteScalarAsync() ?? false);
                if (!publicada)
                    await Task.Delay(100);
            }
            Assert.True(publicada, "A segunda instância não confirmou a Outbox após a reentrega.");
        }
        finally
        {
            if (processoA is not null)
                await EncerrarProcessoAsync(processoA);
            await EncerrarProcessoAsync(processoB);
        }
    }

    private static Process IniciarApiProcesso(
        string postgres,
        string redis,
        string prefixo,
        int porta,
        bool crashAposEnvio,
        int atrasoInicialSegundos)
    {
        var workspace = Environment.GetEnvironmentVariable("GITHUB_WORKSPACE");
        var projeto = workspace is not null
            ? Path.Combine(workspace, "apps/servidor/NeaLotoBingo.Api/NeaLotoBingo.Api.csproj")
            : Path.GetFullPath(Path.Combine(
                AppContext.BaseDirectory,
                "../../../../NeaLotoBingo.Api/NeaLotoBingo.Api.csproj"));
        if (!File.Exists(projeto))
            throw new FileNotFoundException("Projeto da API não encontrado para teste de processo real.", projeto);

        var inicio = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = Path.GetDirectoryName(projeto)!,
            UseShellExecute = false
        };
        inicio.ArgumentList.Add("run");
        inicio.ArgumentList.Add("--project");
        inicio.ArgumentList.Add(projeto);
        inicio.ArgumentList.Add("--configuration");
        inicio.ArgumentList.Add("Release");
        inicio.ArgumentList.Add("--no-build");
        inicio.ArgumentList.Add("--no-launch-profile");
        inicio.Environment["ASPNETCORE_ENVIRONMENT"] = "Testing";
        inicio.Environment["ASPNETCORE_URLS"] = $"http://127.0.0.1:{porta}";
        inicio.Environment["NEA_DATABASE_URL"] = postgres;
        inicio.Environment["NEA_API_INSTANCE_MODE"] = "multi";
        inicio.Environment["NEA_SIGNALR_REDIS_CONNECTION"] = redis;
        inicio.Environment["NEA_SIGNALR_REDIS_CHANNEL_PREFIX"] = prefixo;
        inicio.Environment["NEA_OIDC_USE_LAST_KNOWN_GOOD_CONFIGURATION"] = "false";
        inicio.Environment["NEA_TEST_OUTBOX_CRASH_AFTER_SEND"] = crashAposEnvio ? "true" : "false";
        inicio.Environment["NEA_TEST_OUTBOX_LEASE_SECONDS"] = "3";
        inicio.Environment["NEA_TEST_OUTBOX_START_DELAY_SECONDS"] = atrasoInicialSegundos.ToString();
        return Process.Start(inicio)
            ?? throw new InvalidOperationException("Não foi possível iniciar o processo da API.");
    }

    private static async Task AguardarProntidaoProcessoAsync(Process processo, int porta)
    {
        using var cliente = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };
        var limite = DateTimeOffset.UtcNow.AddSeconds(40);
        while (DateTimeOffset.UtcNow < limite)
        {
            if (processo.HasExited)
                throw new InvalidOperationException(
                    $"Processo da API encerrou antes da prontidão; exitCode={processo.ExitCode}.");
            try
            {
                using var resposta = await cliente.GetAsync(
                    $"http://127.0.0.1:{porta}/api/v1/prontidao");
                if (resposta.StatusCode == HttpStatusCode.OK)
                    return;
            }
            catch (HttpRequestException) { }
            catch (TaskCanceledException) { }
            await Task.Delay(250);
        }
        throw new TimeoutException($"API em processo separado não ficou pronta na porta {porta}.");
    }

    private static async Task<JsonElement> AguardarEntregaAsync(
        ConcurrentQueue<JsonElement> entregas,
        int quantidade,
        TimeSpan limite)
    {
        var encerraEm = DateTimeOffset.UtcNow.Add(limite);
        while (DateTimeOffset.UtcNow < encerraEm)
        {
            if (entregas.Count >= quantidade)
                return entregas.ElementAt(quantidade - 1);
            await Task.Delay(25);
        }
        throw new TimeoutException($"Esperadas {quantidade} entregas no painel público.");
    }

    private static int ObterPortaLivre()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }

    private static async Task EncerrarProcessoAsync(Process processo)
    {
        if (processo.HasExited)
        {
            await processo.WaitForExitAsync();
            return;
        }

        processo.Kill(entireProcessTree: true);
        await processo.WaitForExitAsync();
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
                servicos.AddSingleton<SinalizadorDesconexaoHub>();
                servicos.Configure<HubOptions>(opcoes => opcoes.AddFilter<SinalizadorDesconexaoHub>());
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
