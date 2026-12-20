using System.Text.Json;
using Xunit;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using NeaLotoBingo.Api.TempoReal;

namespace NeaLotoBingo.Api.Testes;

public sealed class HubPainelPublicoWebSocketTests
{
    [Theory]
    [InlineData("BOLA_SORTEADA", true)]
    [InlineData("ETAPA_PREMIACAO_CONCLUIDA", true)]
    [InlineData("ACUMULADO_RESULTADO_APURADO", true)]
    [InlineData("ESTADO_RODADA_ALTERADO", true)]
    [InlineData("RODADA_CONCLUIDA", true)]
    [InlineData("MARCACAO_MANUAL_SOLICITADA", false)]
    [InlineData("USUARIO_AUTENTICADO", false)]
    [InlineData("AUDITORIA_ADMINISTRATIVA", false)]
    public void WhitelistDaOutboxPublicaSomenteEventosPermitidos(
        string tipoEvento,
        bool esperado)
    {
        Assert.Equal(esperado, HubPainelPublico.EventoVisivelNoPainel(tipoEvento));
    }

    [Fact]
    public async Task HubEntregaNotificacaoPorTransporteWebSocketReal()
    {
        var rodadaId = Guid.NewGuid();
        var validador = new FakeValidadorRodadaPublica();
        validador.Permitir(rodadaId);

        var construtor = WebApplication.CreateBuilder();
        construtor.WebHost.UseUrls("http://127.0.0.1:0");
        construtor.Services.AddSignalR();
        construtor.Services.AddSingleton<IValidadorRodadaPublica>(validador);

        await using var aplicacao = construtor.Build();
        aplicacao.MapHub<HubPainelPublico>("/hubs/painel-publico").AllowAnonymous();
        await aplicacao.StartAsync();

        try
        {
            var servidor = aplicacao.Services.GetRequiredService<IServer>();
            var endereco = servidor.Features
                .Get<IServerAddressesFeature>()!
                .Addresses.Single();

            await using var conexao = new HubConnectionBuilder()
                .WithUrl($"{endereco}/hubs/painel-publico", opcoes =>
                {
                    // Somente WebSockets: o teste não pode cair silenciosamente para Long Polling.
                    opcoes.Transports = HttpTransportType.WebSockets;
                })
                .Build();

            var recebido = new TaskCompletionSource<JsonElement>(
                TaskCreationOptions.RunContinuationsAsynchronously);
            conexao.On<JsonElement>("PainelAtualizado", payload =>
            {
                recebido.TrySetResult(payload);
            });

            await conexao.StartAsync();
            Assert.Equal(HubConnectionState.Connected, conexao.State);
            await conexao.InvokeAsync("InscreverRodada", rodadaId);

            var hub = aplicacao.Services.GetRequiredService<IHubContext<HubPainelPublico>>();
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
        finally
        {
            await aplicacao.StopAsync();
        }
    }
}
