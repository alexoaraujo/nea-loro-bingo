using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using NeaLotoBingo.Persistencia.PostgreSQL;

namespace NeaLotoBingo.Api.TempoReal;

/// <summary>
/// Canal somente de notificações para painéis públicos. A conexão é anônima,
/// mas cada inscrição é validada no servidor contra uma sala PUBLICA.
/// Nenhum payload de jogador ou dado privado é enviado por este Hub.
/// </summary>
[AllowAnonymous]
public sealed class HubPainelPublico(
    IServiceProvider servicos) : Hub
{
    public static string Grupo(Guid rodadaId) => $"painel-publico:{rodadaId:N}";

    public async Task InscreverRodada(Guid rodadaId)
    {
        var validador = servicos.GetService<IValidadorRodadaPublica>();
        if (rodadaId == Guid.Empty ||
            validador is null ||
            !await validador.EhRodadaPublicaAsync(rodadaId, Context.ConnectionAborted))
        {
            throw new HubException("Rodada pública não encontrada ou persistência indisponível.");
        }

        await Groups.AddToGroupAsync(
            Context.ConnectionId, Grupo(rodadaId), Context.ConnectionAborted);
    }

    public Task SairDaRodada(Guid rodadaId) =>
        Groups.RemoveFromGroupAsync(
            Context.ConnectionId, Grupo(rodadaId), Context.ConnectionAborted);
}
