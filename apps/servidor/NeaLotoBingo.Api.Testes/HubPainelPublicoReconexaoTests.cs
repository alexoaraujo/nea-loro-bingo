using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;
using NeaLotoBingo.Api.TempoReal;
using Xunit;

namespace NeaLotoBingo.Api.Testes;

public sealed class HubPainelPublicoReconexaoTests
{
    [Fact]
    public async Task ClienteReconectaReinscreveGrupoERecebeEstadoAtualizado()
    {
        var rodadaId = Guid.NewGuid();
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var porta = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        var url = $"http://127.0.0.1:{porta}";

        var primeiraAplicacao = await CriarAplicacaoAsync(porta, rodadaId);
        await using var conexao = new HubConnectionBuilder()
            .WithUrl($"{url}/hubs/painel-publico", opcoes =>
            {
                opcoes.Transports = HttpTransportType.WebSockets;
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
        var notificacaoRecebida = new TaskCompletionSource<JsonElement>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        conexao.On<JsonElement>("PainelAtualizado", payload =>
        {
            notificacaoRecebida.TrySetResult(payload.Clone());
        });

        conexao.Reconnected += async _ =>
        {
            await conexao.InvokeAsync("InscreverRodada", rodadaId);
            reconectada.TrySetResult(true);
        };

        await conexao.StartAsync();
        await conexao.InvokeAsync("InscreverRodada", rodadaId);

        await primeiraAplicacao.StopAsync();
        await primeiraAplicacao.DisposeAsync();

        var segundaAplicacao = await CriarAplicacaoAsync(porta, rodadaId);
        try
        {
            await reconectada.Task.WaitAsync(TimeSpan.FromSeconds(15));

            // Reafirma a inscrição no novo transporte. O método é idempotente e
            // elimina a janela entre o callback Reconnected e a primeira publicação.
            await conexao.InvokeAsync("InscreverRodada", rodadaId);

            var hub = segundaAplicacao.Services.GetRequiredService<IHubContext<HubPainelPublico>>();
            await hub.Clients.Group(HubPainelPublico.Grupo(rodadaId))
                .SendAsync("PainelAtualizado", new
                {
                    rodadaId,
                    tipoEvento = "RODADA_CONCLUIDA"
                });

            var notificacao = await notificacaoRecebida.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.Equal(rodadaId, notificacao.GetProperty("rodadaId").GetGuid());
            Assert.Equal("RODADA_CONCLUIDA", notificacao.GetProperty("tipoEvento").GetString());
            Assert.Equal(HubConnectionState.Connected, conexao.State);
        }
        finally
        {
            await conexao.StopAsync();
            await segundaAplicacao.StopAsync();
            await segundaAplicacao.DisposeAsync();
        }
    }

    private static async Task<WebApplication> CriarAplicacaoAsync(int porta, Guid rodadaPermitida)
    {
        var construtor = WebApplication.CreateBuilder();
        construtor.WebHost.UseUrls($"http://127.0.0.1:{porta}");
        construtor.Services.AddSignalR();
        construtor.Services.AddSingleton<IValidadorRodadaPublica>(
            new ValidadorRodadaPublicaEmMemoria(rodadaPermitida));

        var aplicacao = construtor.Build();
        aplicacao.MapHub<HubPainelPublico>("/hubs/painel-publico").AllowAnonymous();
        await aplicacao.StartAsync();
        return aplicacao;
    }

    private sealed class ValidadorRodadaPublicaEmMemoria(Guid rodadaPermitida)
        : IValidadorRodadaPublica
    {
        public Task<bool> EhRodadaPublicaAsync(
            Guid rodadaId,
            CancellationToken cancelamento = default) =>
            Task.FromResult(rodadaId == rodadaPermitida);
    }
}
