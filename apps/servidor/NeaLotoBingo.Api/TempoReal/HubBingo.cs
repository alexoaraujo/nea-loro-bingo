using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace NeaLotoBingo.Api.TempoReal;

[Authorize]
public sealed class HubBingo : Hub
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
}
