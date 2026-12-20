using NeaLotoBingo.Dominio.Rodadas;
using NeaLotoBingo.Persistencia.PostgreSQL;

namespace NeaLotoBingo.Api.Servicos;

/// <summary>
/// Abre rodadas no horário programado. Não inicia sorteios nem publica bolas.
/// Agendamentos vencidos são recuperados após reinício e reservados com lease PostgreSQL.
/// </summary>
public sealed class TrabalhadorAgendamentoRodadas(
    RepositorioAgendamentoRodadaPostgreSQL agendamentos,
    RepositorioRodadaPostgreSQL rodadas,
    ILogger<TrabalhadorAgendamentoRodadas> logger) : BackgroundService
{
    private readonly string _identificador =
        $"nea-agendador-{Environment.MachineName}-{Guid.NewGuid():N}";

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var lote = await agendamentos.ReservarVencidosAsync(
                    _identificador, 10, DateTimeOffset.UtcNow,
                    TimeSpan.FromMinutes(2), stoppingToken);

                if (lote.Count == 0)
                {
                    await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
                    continue;
                }

                foreach (var item in lote)
                {
                    stoppingToken.ThrowIfCancellationRequested();
                    await ProcessarAsync(item, stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception erro)
            {
                logger.LogError(erro, "Falha no ciclo do trabalhador de agendamento.");
                await Task.Delay(TimeSpan.FromSeconds(3), stoppingToken);
            }
        }
    }

    private async Task ProcessarAsync(
        AgendamentoRodadaReservado item, CancellationToken cancellationToken)
    {
        try
        {
            var estado = await agendamentos.ObterEstadoRodadaAsync(item.RodadaId, cancellationToken);
            switch (estado)
            {
                case "RASCUNHO":
                    await rodadas.TransicionarAsync(
                        item.RodadaId, EstadoRodada.Pronta,
                        "Preparação automática pelo agendamento.", "sistema:agendador",
                        false, DateTimeOffset.UtcNow, cancellationToken);
                    goto case "PRONTA";

                case "PRONTA":
                    await rodadas.TransicionarAsync(
                        item.RodadaId, EstadoRodada.Aberta,
                        "Abertura automática no horário programado.", "sistema:agendador",
                        false, DateTimeOffset.UtcNow, cancellationToken);
                    await agendamentos.MarcarExecutadoAsync(
                        item, DateTimeOffset.UtcNow, cancellationToken);
                    logger.LogInformation("Rodada {RodadaId} aberta pelo agendamento {AgendamentoId}.",
                        item.RodadaId, item.Id);
                    return;

                case "ABERTA":
                    // Recuperação idempotente: o processo pode ter caído após abrir a rodada
                    // e antes de marcar o agendamento como executado.
                    await agendamentos.MarcarExecutadoAsync(
                        item, DateTimeOffset.UtcNow, cancellationToken);
                    return;

                default:
                    await agendamentos.MarcarObsoletoAsync(
                        item, DateTimeOffset.UtcNow,
                        $"Rodada não pode ser aberta a partir do estado {estado}.",
                        cancellationToken);
                    return;
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception erro)
        {
            logger.LogError(erro, "Falha ao processar agendamento {AgendamentoId} da rodada {RodadaId}.",
                item.Id, item.RodadaId);
            await agendamentos.MarcarFalhaAsync(
                item, DateTimeOffset.UtcNow, erro.Message, cancellationToken);
        }
    }
}
