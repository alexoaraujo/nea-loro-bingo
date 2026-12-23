using Microsoft.AspNetCore.SignalR;

namespace NeaLotoBingo.Api.Testes;

/// <summary>
/// Sinaliza que o servidor concluiu o callback OnDisconnectedAsync.
/// Evita encerrar o host enquanto o transporte ainda finaliza a conexão.
/// </summary>
public sealed class SinalizadorDesconexaoHub : IHubFilter
{
    private readonly TaskCompletionSource _desconectado =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    public async Task OnDisconnectedAsync(
        HubLifetimeContext context,
        Exception? exception,
        Func<HubLifetimeContext, Exception?, Task> next)
    {
        await next(context, exception);
        _desconectado.TrySetResult();
    }

    public Task AguardarAsync(TimeSpan? limite = null) =>
        _desconectado.Task.WaitAsync(limite ?? TimeSpan.FromSeconds(5));
}
