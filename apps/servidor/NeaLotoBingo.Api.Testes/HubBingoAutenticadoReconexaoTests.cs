using System.Net;
using System.Net.Sockets;
using System.Security.Claims;
using System.Text.Json;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NeaLotoBingo.Api.TempoReal;
using Xunit;

namespace NeaLotoBingo.Api.Testes;

public sealed class HubBingoAutenticadoReconexaoTests
{
    [Fact]
    public async Task UsuarioAutenticadoReconectaERecebeEventoDirecionadoPeloSub()
    {
        const string usuarioSub = "auth0|jogador-e2e";
        var rodadaId = Guid.NewGuid();

        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var porta = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        var url = $"http://127.0.0.1:{porta}";

        var primeiraAplicacao = await CriarAplicacaoAsync(porta);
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
        var eventoRecebido = new TaskCompletionSource<JsonElement>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        conexao.On<JsonElement>("EventoRodada", payload =>
            eventoRecebido.TrySetResult(payload.Clone()));
        conexao.Reconnected += _ =>
        {
            reconectada.TrySetResult(true);
            return Task.CompletedTask;
        };

        await conexao.StartAsync();
        Assert.Equal(HubConnectionState.Connected, conexao.State);

        await primeiraAplicacao.StopAsync();
        await primeiraAplicacao.DisposeAsync();

        var segundaAplicacao = await CriarAplicacaoAsync(porta);
        try
        {
            await reconectada.Task.WaitAsync(TimeSpan.FromSeconds(20));

            var hub = segundaAplicacao.Services.GetRequiredService<IHubContext<HubBingo>>();
            var eventoId = Guid.NewGuid();
            await hub.Clients.User(usuarioSub).SendAsync("EventoRodada", new
            {
                eventoId,
                rodadaId,
                sequencia = 2,
                tipoEvento = "BOLA_SORTEADA"
            });

            var payload = await eventoRecebido.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.Equal(eventoId, payload.GetProperty("eventoId").GetGuid());
            Assert.Equal(rodadaId, payload.GetProperty("rodadaId").GetGuid());
            Assert.Equal(2, payload.GetProperty("sequencia").GetInt32());
            Assert.Equal("BOLA_SORTEADA", payload.GetProperty("tipoEvento").GetString());
            Assert.Equal(HubConnectionState.Connected, conexao.State);
        }
        finally
        {
            await conexao.StopAsync();
            await segundaAplicacao.StopAsync();
            await segundaAplicacao.DisposeAsync();
        }
    }

    private static async Task<WebApplication> CriarAplicacaoAsync(int porta)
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

        var aplicacao = construtor.Build();
        aplicacao.UseAuthentication();
        aplicacao.UseAuthorization();
        aplicacao.MapHub<HubBingo>("/hubs/bingo").RequireAuthorization();
        await aplicacao.StartAsync();
        return aplicacao;
    }

    private sealed class AutenticacaoTesteHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> opcoes,
        ILoggerFactory logger,
        UrlEncoder codificador,
        ISystemClock relogio)
        : AuthenticationHandler<AuthenticationSchemeOptions>(
            opcoes, logger, codificador, relogio)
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
