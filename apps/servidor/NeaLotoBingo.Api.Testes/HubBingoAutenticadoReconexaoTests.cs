using System.Net;
using System.Net.Sockets;
using System.Security.Claims;
using System.Text.Json;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NeaLotoBingo.Api.TempoReal;
using NeaLotoBingo.Dominio.Rodadas;
using NeaLotoBingo.Persistencia.PostgreSQL;
using Npgsql;
using Xunit;

namespace NeaLotoBingo.Api.Testes;

[Collection("BancoRuntime")]
public sealed class HubBingoAutenticadoReconexaoTests
{
    [Fact]
    public async Task UsuarioAutenticadoReconectaERecuperaEventosPersistidosDuranteDesconexao()
    {
        const string usuarioSub = "auth0|jogador-e2e";
        var connectionString = Environment.GetEnvironmentVariable("NEA_TEST_DATABASE_URL")
            ?? throw new InvalidOperationException("NEA_TEST_DATABASE_URL é obrigatório para o teste de recuperação.");

        await using var fonteDados = NpgsqlDataSource.Create(connectionString);
        var aplicador = new AplicadorMigracoesPostgreSQL(fonteDados);
        await aplicador.AplicarAsync(Path.Combine(AppContext.BaseDirectory, "Migrations"));

        var rodadaRepo = new RepositorioRodadaPostgreSQL(fonteDados);
        var participacoes = new RepositorioParticipacaoRodadaPostgreSQL(fonteDados);
        var sorteio = new RepositorioSorteioPostgreSQL(fonteDados);
        var agora = DateTimeOffset.UtcNow;
        var rodadaId = await rodadaRepo.CriarAsync(
            "e2e|operador-reconexao", agora, CancellationToken.None);

        await participacoes.AssociarAsync(rodadaId, usuarioSub,
            "e2e|operador-reconexao", agora.AddMilliseconds(1), CancellationToken.None);
        await participacoes.AssociarAsync(rodadaId, "auth0|segundo-jogador",
            "e2e|operador-reconexao", agora.AddMilliseconds(2), CancellationToken.None);

        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var porta = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        var url = $"http://127.0.0.1:{porta}";

        var primeiraAplicacao = await CriarAplicacaoAsync(porta, fonteDados);
        await using var conexao = new HubConnectionBuilder()
            .WithUrl($"{url}/hubs/bingo", opcoes =>
            {
                opcoes.Transports = HttpTransportType.WebSockets;
                opcoes.Headers.Add("X-Test-Auth", "valid");
            })
            .WithAutomaticReconnect(new[]
            {
                TimeSpan.Zero,
                TimeSpan.FromSeconds(1),
                TimeSpan.FromSeconds(2),
                TimeSpan.FromSeconds(5)
            })
            .Build();

        var reconectada = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        conexao.Reconnected += _ =>
        {
            reconectada.TrySetResult(true);
            return Task.CompletedTask;
        };

        await conexao.StartAsync();
        Assert.Equal(HubConnectionState.Connected, conexao.State);

        // Captura o cursor confirmado antes da interrupção.
        using var http = new HttpClient { BaseAddress = new Uri(url) };
        http.DefaultRequestHeaders.Add("X-Test-Auth", "valid");
        var respostaInicial = await http.GetAsync(
            $"/api/v1/rodadas/{rodadaId}/eventos?aposSequencia=0&limite=100");
        respostaInicial.EnsureSuccessStatusCode();
        using var jsonInicial = JsonDocument.Parse(await respostaInicial.Content.ReadAsStringAsync());
        var cursorInicial = jsonInicial.RootElement.GetProperty("ultimaSequencia").GetInt32();
        Assert.Equal(1, cursorInicial);

        await primeiraAplicacao.StopAsync();
        await primeiraAplicacao.DisposeAsync();

        // A rodada persiste transições e bolas enquanto o cliente está desconectado.
        await rodadaRepo.TransicionarAsync(rodadaId, EstadoRodada.Pronta, "Preparar",
            "e2e|operador-reconexao", false, agora.AddSeconds(1), CancellationToken.None);
        await rodadaRepo.TransicionarAsync(rodadaId, EstadoRodada.Aberta, "Abrir",
            "e2e|operador-reconexao", false, agora.AddSeconds(2), CancellationToken.None);
        await sorteio.PersistirProximaBolaAsync(rodadaId, 11, "e2e-reconexao-11",
            agora.AddSeconds(3), CancellationToken.None);
        await sorteio.PersistirProximaBolaAsync(rodadaId, 22, "e2e-reconexao-22",
            agora.AddSeconds(4), CancellationToken.None);

        var segundaAplicacao = await CriarAplicacaoAsync(porta, fonteDados);
        try
        {
            await reconectada.Task.WaitAsync(TimeSpan.FromSeconds(20));
            await AguardarEstadoConectadoAsync(conexao, TimeSpan.FromSeconds(10));
            Assert.Equal(HubConnectionState.Connected, conexao.State);

            var resposta = await http.GetAsync(
                $"/api/v1/rodadas/{rodadaId}/eventos?aposSequencia={cursorInicial}&limite=100");
            resposta.EnsureSuccessStatusCode();

            using var json = JsonDocument.Parse(await resposta.Content.ReadAsStringAsync());
            var eventos = json.RootElement.GetProperty("eventos").EnumerateArray().ToArray();
            Assert.Equal(4, eventos.Length);
            Assert.Equal(
                Enumerable.Range(cursorInicial + 1, 4).ToArray(),
                eventos.Select(item => item.GetProperty("sequencia").GetInt32()).ToArray());
            Assert.Equal(4, eventos.Select(item => item.GetProperty("eventoId").GetGuid()).Distinct().Count());
            Assert.Contains(eventos, item =>
                item.GetProperty("tipoEvento").GetString() == "BOLA_SORTEADA"
                && item.GetProperty("numeroBola").GetInt32() == 11);
            Assert.Contains(eventos, item =>
                item.GetProperty("tipoEvento").GetString() == "BOLA_SORTEADA"
                && item.GetProperty("numeroBola").GetInt32() == 22);
        }
        finally
        {
            await conexao.StopAsync();
            await segundaAplicacao.StopAsync();
            await segundaAplicacao.DisposeAsync();
        }
    }

    private static async Task AguardarEstadoConectadoAsync(
        HubConnection conexao, TimeSpan limite)
    {
        var encerraEm = DateTimeOffset.UtcNow.Add(limite);
        while (conexao.State != HubConnectionState.Connected &&
               DateTimeOffset.UtcNow < encerraEm)
            await Task.Delay(50);

        Assert.Equal(HubConnectionState.Connected, conexao.State);
    }

    private static async Task<WebApplication> CriarAplicacaoAsync(
        int porta, NpgsqlDataSource fonteDados)
    {
        var construtor = WebApplication.CreateBuilder();
        construtor.WebHost.UseUrls($"http://127.0.0.1:{porta}");
        construtor.Services
            .AddAuthentication("Teste")
            .AddScheme<AuthenticationSchemeOptions, AutenticacaoTesteHandler>(
                "Teste", _ => { });
        construtor.Services.AddAuthorization();
        construtor.Services.AddSignalR();
        construtor.Services.AddSingleton<IUserIdProvider, IdentificadorSignalRPorSub>();
        construtor.Services.AddSingleton(fonteDados);
        construtor.Services.AddSingleton<RepositorioParticipacaoRodadaPostgreSQL>();
        construtor.Services.AddSingleton<RepositorioEventosRodadaPostgreSQL>();

        var aplicacao = construtor.Build();
        aplicacao.UseAuthentication();
        aplicacao.UseAuthorization();
        aplicacao.MapHub<HubBingo>("/hubs/bingo").RequireAuthorization();
        aplicacao.MapGet("/api/v1/rodadas/{rodadaId:guid}/eventos", async (
            Guid rodadaId,
            int? aposSequencia,
            int? limite,
            ClaimsPrincipal usuario,
            RepositorioParticipacaoRodadaPostgreSQL participacoes,
            RepositorioEventosRodadaPostgreSQL eventos,
            CancellationToken cancellationToken) =>
        {
            var sub = usuario.FindFirst("sub")?.Value;
            if (string.IsNullOrWhiteSpace(sub))
                return Results.Unauthorized();

            if (!await participacoes.UsuarioParticipaAsync(rodadaId, sub, cancellationToken))
                return Results.Forbid();

            var pagina = await eventos.ObterAposAsync(
                rodadaId, aposSequencia ?? 0, limite ?? 100, cancellationToken);
            return Results.Ok(new
            {
                rodadaId,
                aposSequencia = aposSequencia ?? 0,
                quantidade = pagina.Count,
                ultimaSequencia = pagina.Count == 0
                    ? aposSequencia ?? 0
                    : pagina[^1].Sequencia,
                eventos = pagina
            });
        }).RequireAuthorization();

        await aplicacao.StartAsync();
        return aplicacao;
    }

    private sealed class AutenticacaoTesteHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> opcoes,
        ILoggerFactory logger,
        UrlEncoder codificador)
        : AuthenticationHandler<AuthenticationSchemeOptions>(
            opcoes, logger, codificador)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Request.Headers.TryGetValue("X-Test-Auth", out var valor) ||
                valor != "valid")
                return Task.FromResult(AuthenticateResult.NoResult());

            var identidade = new ClaimsIdentity(
                new[] { new Claim("sub", "auth0|jogador-e2e") },
                Scheme.Name);
            var principal = new ClaimsPrincipal(identidade);
            var ticket = new AuthenticationTicket(principal, Scheme.Name);
            return Task.FromResult(AuthenticateResult.Success(ticket));
        }
    }
}
