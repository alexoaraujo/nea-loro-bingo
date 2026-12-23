using NeaLotoBingo.Persistencia.PostgreSQL.Outbox;

namespace NeaLotoBingo.Api.Servicos;

/// <summary>
/// Atualiza periodicamente o snapshot de métricas Outbox a partir do PostgreSQL.
/// Cada réplica publica seu próprio snapshot; PostgreSQL continua sendo a fonte de verdade.
/// </summary>
public sealed class ColetorMetricasOutbox : BackgroundService
{
    private readonly RepositorioOutboxPostgreSQL _repositorio;
    private readonly ILogger<ColetorMetricasOutbox> _logger;
    private readonly TimeSpan _intervalo;

    public ColetorMetricasOutbox(
        RepositorioOutboxPostgreSQL repositorio,
        IConfiguration configuracao,
        ILogger<ColetorMetricasOutbox> logger)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        var valorIntervalo = configuracao["NEA_OUTBOX_METRICS_INTERVAL_SECONDS"];
        var segundos = string.IsNullOrWhiteSpace(valorIntervalo)
            ? 15
            : int.TryParse(valorIntervalo, out var interpretado)
                ? interpretado
                : throw new InvalidOperationException(
                    "NEA_OUTBOX_METRICS_INTERVAL_SECONDS deve ser um inteiro entre 5 e 300.");

        if (segundos is < 5 or > 300)
            throw new InvalidOperationException(
                "NEA_OUTBOX_METRICS_INTERVAL_SECONDS deve estar entre 5 e 300.");

        _intervalo = TimeSpan.FromSeconds(segundos);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await AtualizarSnapshotAsync(stoppingToken);

        using var temporizador = new PeriodicTimer(_intervalo);
        while (await temporizador.WaitForNextTickAsync(stoppingToken))
            await AtualizarSnapshotAsync(stoppingToken);
    }

    private async Task AtualizarSnapshotAsync(CancellationToken cancellationToken)
    {
        try
        {
            var agoraUtc = DateTimeOffset.UtcNow;
            var resumo = await _repositorio.ObterResumoOperacionalAsync(agoraUtc, cancellationToken);
            MetricasOutbox.AtualizarResumo(resumo, agoraUtc);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception erro)
        {
            // Não registra mensagem/connection string: o snapshot anterior permanece visível
            // e sua idade cresce até que a coleta volte a funcionar.
            _logger.LogWarning(
                "Falha ao atualizar snapshot operacional da Outbox. Tipo={TipoErro}.",
                erro.GetType().Name);
        }
    }
}
