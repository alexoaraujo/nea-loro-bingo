using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NeaLotoBingo.Dominio.Sorteio;
using NeaLotoBingo.Api.TempoReal;
using NeaLotoBingo.Persistencia.PostgreSQL;
using NeaLotoBingo.Persistencia.PostgreSQL.Outbox;
using Npgsql;
using Xunit;

namespace NeaLotoBingo.Api.Testes;

public sealed class FabricaApiTeste : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureTestServices(servicos =>
        {
            // Registra dependências de persistência para que o roteamento mínimo
            // consiga inferir os serviços. Os testes de autorização não abrem conexão.
            var fonteDados = NpgsqlDataSource.Create(
                "Host=127.0.0.1;Port=5432;Database=nea_http_nao_utilizado;Username=teste;Password=teste;Timeout=1");
            servicos.AddSingleton(fonteDados);
            servicos.AddSingleton<FakeValidadorRodadaPublica>();
            servicos.AddSingleton<IValidadorRodadaPublica>(provedor =>
                provedor.GetRequiredService<FakeValidadorRodadaPublica>());
            servicos.AddSingleton<RepositorioParticipacaoRodadaPostgreSQL>();
            servicos.AddSingleton<RepositorioCartelasPostgreSQL>();
            servicos.AddSingleton<RepositorioJogadoresPostgreSQL>();
            servicos.AddSingleton<RepositorioApuracaoPostgreSQL>();
            servicos.AddSingleton<RepositorioSalasPostgreSQL>();
            servicos.AddSingleton<RepositorioMarcacoesManuaisPostgreSQL>();
            servicos.AddSingleton<RepositorioPainelPublicoPostgreSQL>();
            servicos.AddSingleton<RepositorioReivindicacoesGanhadorPostgreSQL>();
            servicos.AddSingleton<RepositorioRodadaPostgreSQL>();
            servicos.AddSingleton<RepositorioSorteioPostgreSQL>();
            servicos.AddSingleton<IRepositorioSorteio>(provedor =>
                provedor.GetRequiredService<RepositorioSorteioPostgreSQL>());
            servicos.AddSingleton<ServicoSorteio>();
            servicos.AddSingleton<RepositorioEventosRodadaPostgreSQL>();
            servicos.AddSingleton<RepositorioOutboxPostgreSQL>();

            servicos.AddAuthentication(opcoes =>
            {
                opcoes.DefaultAuthenticateScheme = "Teste";
                opcoes.DefaultChallengeScheme = "Teste";
                opcoes.DefaultForbidScheme = "Teste";
            })
            .AddScheme<AuthenticationSchemeOptions, AutenticacaoTesteHandler>(
                "Teste", _ => { });
        });
    }
}

public sealed class FabricaApiSemBanco : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureTestServices(servicos =>
        {
            servicos.AddAuthentication(opcoes =>
            {
                opcoes.DefaultAuthenticateScheme = "Teste";
                opcoes.DefaultChallengeScheme = "Teste";
                opcoes.DefaultForbidScheme = "Teste";
            })
            .AddScheme<AuthenticationSchemeOptions, AutenticacaoTesteHandler>(
                "Teste", _ => { });
        });
    }
}

public sealed class AutenticacaoTesteHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> opcoes,
    ILoggerFactory logger,
    UrlEncoder codificador)
    : AuthenticationHandler<AuthenticationSchemeOptions>(opcoes, logger, codificador)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("X-Test-Role", out var papel))
            return Task.FromResult(AuthenticateResult.NoResult());

        var sub = Request.Headers["X-Test-Sub"].FirstOrDefault() ?? "oidc|usuario-teste";
        var identidade = new ClaimsIdentity(
        [
            new Claim("sub", sub),
            new Claim(ClaimTypes.NameIdentifier, sub),
            new Claim(ClaimTypes.Name, "Usuário de teste"),
            new Claim(ClaimTypes.Role, papel.ToString())
        ], Scheme.Name);

        var principal = new ClaimsPrincipal(identidade);
        var ticket = new AuthenticationTicket(principal, Scheme.Name);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}

public sealed class AutorizacaoHttpTests : IClassFixture<FabricaApiTeste>
{
    private readonly HttpClient _cliente;

    public AutorizacaoHttpTests(FabricaApiTeste fabrica)
    {
        _cliente = fabrica.CreateClient();
    }

    [Fact]
    public async Task SaudePermanecePublica()
    {
        var resposta = await _cliente.GetAsync("/api/v1/saude");
        Assert.Equal(System.Net.HttpStatusCode.OK, resposta.StatusCode);
    }

    [Fact]
    public async Task IdentidadeExigeAutenticacao()
    {
        var resposta = await _cliente.GetAsync("/api/v1/identidade");
        Assert.Equal(System.Net.HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    [Fact]
    public async Task IdentidadeAceitaUsuarioAutenticado()
    {
        using var requisicao = new HttpRequestMessage(HttpMethod.Get, "/api/v1/identidade");
        requisicao.Headers.Add("X-Test-Role", "jogador");
        requisicao.Headers.Add("X-Test-Sub", "oidc|jogador-http");
        var resposta = await _cliente.SendAsync(requisicao);
        Assert.Equal(System.Net.HttpStatusCode.OK, resposta.StatusCode);
    }

    [Fact]
    public async Task HubSignalRExigeAutenticacaoNaNegociacao()
    {
        var resposta = await _cliente.GetAsync("/hubs/bingo/negotiate?negotiateVersion=1");
        Assert.Equal(System.Net.HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    [Fact]
    public async Task HubSignalRAceitaNegociacaoDeUsuarioAutenticado()
    {
        using var requisicao = new HttpRequestMessage(
            HttpMethod.Post, "/hubs/bingo/negotiate?negotiateVersion=1");
        requisicao.Headers.Add("X-Test-Role", "jogador");
        requisicao.Headers.Add("X-Test-Sub", "oidc|jogador-signalr");
        var resposta = await _cliente.SendAsync(requisicao);
        Assert.Equal(System.Net.HttpStatusCode.OK, resposta.StatusCode);
    }

    [Fact]
    public async Task JogadorNaoPodeCriarSala()
    {
        using var requisicao = new HttpRequestMessage(HttpMethod.Post, "/api/v1/salas");
        requisicao.Headers.Add("X-Test-Role", "jogador");
        requisicao.Content = new StringContent(
            """{"nome":"Sala proibida","tipoAcesso":"PUBLICA","capacidadeJogadores":10}""",
            System.Text.Encoding.UTF8, "application/json");
        var resposta = await _cliente.SendAsync(requisicao);
        Assert.Equal(System.Net.HttpStatusCode.Forbidden, resposta.StatusCode);
    }

    [Fact]
    public async Task JogadorNaoPodeConsultarAuditoria()
    {
        var rodadaId = Guid.NewGuid();
        using var requisicao = new HttpRequestMessage(
            HttpMethod.Get, $"/api/v1/auditoria/rodadas/{rodadaId}/marcacoes-manuais");
        requisicao.Headers.Add("X-Test-Role", "jogador");
        var resposta = await _cliente.SendAsync(requisicao);
        Assert.Equal(System.Net.HttpStatusCode.Forbidden, resposta.StatusCode);
    }

    [Fact]
    public async Task JogadorNaoPodeConsultarAuditoriaDeSalas()
    {
        using var requisicao = new HttpRequestMessage(
            HttpMethod.Get, $"/api/v1/auditoria/salas/{Guid.NewGuid()}/eventos");
        requisicao.Headers.Add("X-Test-Role", "jogador");
        var resposta = await _cliente.SendAsync(requisicao);
        Assert.Equal(System.Net.HttpStatusCode.Forbidden, resposta.StatusCode);
    }

    [Fact]
    public async Task JogadorNaoPodeConsultarOperacaoDaOutbox()
    {
        using var requisicao = new HttpRequestMessage(
            HttpMethod.Get, "/api/v1/operacao/outbox/resumo");
        requisicao.Headers.Add("X-Test-Role", "jogador");
        var resposta = await _cliente.SendAsync(requisicao);
        Assert.Equal(System.Net.HttpStatusCode.Forbidden, resposta.StatusCode);
    }

    [Fact]
    public async Task AuditorNaoPodeConsultarDetalhesOperacionaisDaOutbox()
    {
        using var requisicao = new HttpRequestMessage(
            HttpMethod.Get, "/api/v1/operacao/outbox/falhas-permanentes");
        requisicao.Headers.Add("X-Test-Role", "auditor");
        var resposta = await _cliente.SendAsync(requisicao);
        Assert.Equal(System.Net.HttpStatusCode.Forbidden, resposta.StatusCode);
    }

    [Fact]
    public async Task JogadorNaoPodeReativarFalhaPermanenteOutbox()
    {
        using var requisicao = new HttpRequestMessage(
            HttpMethod.Post, $"/api/v1/operacao/outbox/{Guid.NewGuid()}/reativacoes");
        requisicao.Headers.Add("X-Test-Role", "jogador");
        requisicao.Content = new StringContent(
            """{"motivo":"reprocessamento autorizado pelo teste"}""",
            System.Text.Encoding.UTF8, "application/json");
        var resposta = await _cliente.SendAsync(requisicao);
        Assert.Equal(System.Net.HttpStatusCode.Forbidden, resposta.StatusCode);
    }

    [Fact]
    public async Task AuditorNaoPodeReativarFalhaPermanenteOutbox()
    {
        using var requisicao = new HttpRequestMessage(
            HttpMethod.Post, $"/api/v1/operacao/outbox/{Guid.NewGuid()}/reativacoes");
        requisicao.Headers.Add("X-Test-Role", "auditor");
        requisicao.Content = new StringContent(
            """{"motivo":"reprocessamento autorizado pelo teste"}""",
            System.Text.Encoding.UTF8, "application/json");
        var resposta = await _cliente.SendAsync(requisicao);
        Assert.Equal(System.Net.HttpStatusCode.Forbidden, resposta.StatusCode);
    }

    [Fact]
    public async Task AuditorNaoPodeSolicitarMarcacaoDeCartela()
    {
        using var requisicao = new HttpRequestMessage(
            HttpMethod.Post,
            $"/api/v1/rodadas/{Guid.NewGuid()}/cartelas/{Guid.NewGuid()}/marcacoes");
        requisicao.Headers.Add("X-Test-Role", "auditor");
        requisicao.Content = new StringContent(
            """{"numero":15,"chaveIdempotencia":"teste-http"}""",
            System.Text.Encoding.UTF8, "application/json");
        var resposta = await _cliente.SendAsync(requisicao);
        Assert.Equal(System.Net.HttpStatusCode.Forbidden, resposta.StatusCode);
    }
    [Fact]
    public async Task HubDoPainelPublicoPermiteNegociacaoAnonima()
    {
        using var resposta = await _cliente.PostAsync(
            "/hubs/painel-publico/negotiate?negotiateVersion=1",
            content: null);

        Assert.Equal(System.Net.HttpStatusCode.OK, resposta.StatusCode);
    }

    [Fact]
    public async Task JogadorNaoPodeConsultarConfiguracaoDePremiacoesEspeciais()
    {
        using var requisicao = new HttpRequestMessage(
            HttpMethod.Get, $"/api/v1/rodadas/{Guid.NewGuid()}/premiacao");
        requisicao.Headers.Add("X-Test-Role", "jogador");

        var resposta = await _cliente.SendAsync(requisicao);

        Assert.Equal(System.Net.HttpStatusCode.Forbidden, resposta.StatusCode);
    }

    [Fact]
    public async Task JogadorNaoPodeConfigurarPremiacoesEspeciaisDaRodada()
    {
        using var requisicao = new HttpRequestMessage(
            HttpMethod.Put, $"/api/v1/rodadas/{Guid.NewGuid()}/premiacao");
        requisicao.Headers.Add("X-Test-Role", "jogador");
        requisicao.Content = new StringContent(
            """{"quadraHabilitada":true,"duplaLinhaHabilitada":false,"bingoConsolacaoHabilitado":true}""",
            System.Text.Encoding.UTF8, "application/json");

        var resposta = await _cliente.SendAsync(requisicao);

        Assert.Equal(System.Net.HttpStatusCode.Forbidden, resposta.StatusCode);
    }

    [Fact]
    public async Task BancoIndisponivelRetorna503EmRotaDeNegocio()
    {
        using var requisicao = new HttpRequestMessage(
            HttpMethod.Get, $"/api/v1/rodadas/{Guid.NewGuid()}/minhas-cartelas");
        requisicao.Headers.Add("X-Test-Role", "jogador");
        requisicao.Headers.Add("X-Test-Sub", "oidc|jogador-banco-indisponivel");

        var resposta = await _cliente.SendAsync(requisicao);

        Assert.Equal(System.Net.HttpStatusCode.ServiceUnavailable, resposta.StatusCode);
    }

}


public sealed class FakeValidadorRodadaPublica : IValidadorRodadaPublica
{
    private readonly ConcurrentDictionary<Guid, byte> _rodadasPublicas = new();

    public void Permitir(Guid rodadaId) => _rodadasPublicas.TryAdd(rodadaId, 0);

    public Task<bool> EhRodadaPublicaAsync(
        Guid rodadaId,
        CancellationToken cancelamento = default) =>
        Task.FromResult(_rodadasPublicas.ContainsKey(rodadaId));
}

public sealed class HubPainelPublicoSignalRTests : IClassFixture<FabricaApiTeste>
{
    private readonly FabricaApiTeste _fabrica;
    private readonly FakeValidadorRodadaPublica _validador;

    public HubPainelPublicoSignalRTests(FabricaApiTeste fabrica)
    {
        _fabrica = fabrica;
        _validador = fabrica.Services.GetRequiredService<FakeValidadorRodadaPublica>();
    }

    [Fact]
    public async Task HubEntregaNotificacaoSomenteAoGrupoDaRodadaPublica()
    {
        var rodadaId = Guid.NewGuid();
        _validador.Permitir(rodadaId);

        await using var conexao = CriarConexao();
        var recebido = new TaskCompletionSource<JsonElement>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        conexao.On<JsonElement>("PainelAtualizado", payload =>
        {
            recebido.TrySetResult(payload);
        });

        await conexao.StartAsync();
        await conexao.InvokeAsync("InscreverRodada", rodadaId);

        var hub = _fabrica.Services.GetRequiredService<IHubContext<HubPainelPublico>>();
        await hub.Clients.Group(HubPainelPublico.Grupo(rodadaId))
            .SendAsync("PainelAtualizado", new
            {
                rodadaId,
                tipoEvento = "BOLA_SORTEADA"
            });

        var notificacao = await recebido.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(rodadaId, notificacao.GetProperty("rodadaId").GetGuid());
        Assert.Equal("BOLA_SORTEADA", notificacao.GetProperty("tipoEvento").GetString());
        Assert.False(notificacao.TryGetProperty("usuarioSub", out _));
    }

    [Fact]
    public async Task HubRejeitaInscricaoDeRodadaNaoPublica()
    {
        var rodadaPrivada = Guid.NewGuid();
        await using var conexao = CriarConexao();
        await conexao.StartAsync();

        await Assert.ThrowsAsync<HubException>(() =>
            conexao.InvokeAsync("InscreverRodada", rodadaPrivada));
    }

    private HubConnection CriarConexao() =>
        new HubConnectionBuilder()
            .WithUrl(
                new Uri(_fabrica.Server.BaseAddress, "/hubs/painel-publico"),
                opcoes =>
                {
                    opcoes.HttpMessageHandlerFactory =
                        _ => _fabrica.Server.CreateHandler();
                    opcoes.Transports = HttpTransportType.LongPolling;
                })
            .Build();
}

public sealed class BancoSemConfiguracaoHttpTests : IClassFixture<FabricaApiSemBanco>
{
    private readonly HttpClient _cliente;

    public BancoSemConfiguracaoHttpTests(FabricaApiSemBanco fabrica)
    {
        _cliente = fabrica.CreateClient();
    }

    [Fact]
    public async Task RotaDeNegocioRetorna503QuandoConfiguracaoDoBancoEstaAusente()
    {
        using var requisicao = new HttpRequestMessage(
            HttpMethod.Get, $"/api/v1/rodadas/{Guid.NewGuid()}/minhas-cartelas");
        requisicao.Headers.Add("X-Test-Role", "jogador");
        requisicao.Headers.Add("X-Test-Sub", "oidc|jogador-sem-banco");

        var resposta = await _cliente.SendAsync(requisicao);

        Assert.Equal(System.Net.HttpStatusCode.ServiceUnavailable, resposta.StatusCode);
    }

    [Fact]
    public async Task IdentidadeContinuaDisponivelSemBanco()
    {
        using var requisicao = new HttpRequestMessage(HttpMethod.Get, "/api/v1/identidade");
        requisicao.Headers.Add("X-Test-Role", "jogador");
        requisicao.Headers.Add("X-Test-Sub", "oidc|identidade-sem-banco");

        var resposta = await _cliente.SendAsync(requisicao);

        Assert.Equal(System.Net.HttpStatusCode.OK, resposta.StatusCode);
    }

    [Fact]
    public async Task SaudeContinuaPublicaSemBanco()
    {
        var resposta = await _cliente.GetAsync("/api/v1/saude");

        Assert.Equal(System.Net.HttpStatusCode.OK, resposta.StatusCode);
    }

    [Fact]
    public async Task ProntidaoRetorna503SemBanco()
    {
        var resposta = await _cliente.GetAsync("/api/v1/prontidao");

        Assert.Equal(System.Net.HttpStatusCode.ServiceUnavailable, resposta.StatusCode);
    }
}
