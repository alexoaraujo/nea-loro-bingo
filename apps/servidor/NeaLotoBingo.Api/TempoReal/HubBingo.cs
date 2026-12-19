using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using NeaLotoBingo.Persistencia.PostgreSQL;

namespace NeaLotoBingo.Api.TempoReal;

[Authorize]
public sealed class HubBingo(RepositorioParticipacaoRodadaPostgreSQL participacoes) : Hub
{
    public override async Task OnConnectedAsync()
    {
        var identificador = Context.User?.FindFirst("sub")?.Value;
        if (string.IsNullOrWhiteSpace(identificador))
        {
            Context.Abort();
            return;
        }

        await Groups.AddToGroupAsync(
            Context.ConnectionId,
            $"usuario:{identificador}",
            Context.ConnectionAborted);

        await base.OnConnectedAsync();
    }

    [Authorize(Policy = "Jogador")]
    public async Task EntrarNaRodada(Guid rodadaId)
    {
        if (rodadaId == Guid.Empty)
            throw new HubException("Identificador da rodada inválido.");

        var usuarioSub = Context.User?.FindFirst("sub")?.Value;
        if (string.IsNullOrWhiteSpace(usuarioSub))
            throw new HubException("Identidade do usuário não encontrada.");

        var podeAcessar = Context.User!.IsInRole("administrador")
            || Context.User.IsInRole("operador")
            || await participacoes.UsuarioParticipaAsync(
                rodadaId, usuarioSub, Context.ConnectionAborted);

        if (!podeAcessar)
            throw new HubException("Usuário não autorizado a participar desta rodada.");

        await Groups.AddToGroupAsync(
            Context.ConnectionId, $"rodada:{rodadaId:D}", Context.ConnectionAborted);
    }

    [Authorize(Policy = "Jogador")]
    public async Task SairDaRodada(Guid rodadaId)
    {
        if (rodadaId == Guid.Empty)
            throw new HubException("Identificador da rodada inválido.");

        await Groups.RemoveFromGroupAsync(
            Context.ConnectionId, $"rodada:{rodadaId:D}", Context.ConnectionAborted);
    }
}
