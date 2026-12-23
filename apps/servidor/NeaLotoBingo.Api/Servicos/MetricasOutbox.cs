using System.Diagnostics;
using System.Diagnostics.Metrics;
using NeaLotoBingo.Persistencia.PostgreSQL.Outbox;

namespace NeaLotoBingo.Api.Servicos;

/// <summary>
/// Instrumentação de baixa cardinalidade do publicador e do backlog Outbox.
/// Os instrumentos são exportados via OpenTelemetry/OTLP quando habilitados.
/// </summary>
public static class MetricasOutbox
{
    public const string NomeMeter = "NeaLotoBingo.Outbox";

    private static readonly Meter Meter = new(NomeMeter, "1.1.0");
    private static ResumoOutboxOperacional? _resumoAtual;
    private static long _atualizadoEmUtcTicks;

    private static readonly Counter<long> Tentativas = Meter.CreateCounter<long>(
        "nea.outbox.publish.attempts", description: "Tentativas de publicação da Outbox.");
    private static readonly Counter<long> Confirmadas = Meter.CreateCounter<long>(
        "nea.outbox.publish.confirmed", description: "Publicações confirmadas no ledger Outbox.");
    private static readonly Counter<long> Falhas = Meter.CreateCounter<long>(
        "nea.outbox.publish.failures", description: "Falhas ao publicar mensagens Outbox.");
    private static readonly Counter<long> SemDestinatarios = Meter.CreateCounter<long>(
        "nea.outbox.publish.deferred", description: "Mensagens adiadas por ausência de destinatários.");
    private static readonly Counter<long> AckPerdido = Meter.CreateCounter<long>(
        "nea.outbox.publish.ack_lost", description: "Mensagens enviadas sem confirmação de ACK.");
    private static readonly Histogram<double> Duracao = Meter.CreateHistogram<double>(
        "nea.outbox.publish.duration", "ms", "Duração da publicação até confirmação.");

    private static readonly ObservableGauge<long> Pendentes = Meter.CreateObservableGauge(
        "nea.outbox.messages.pending",
        () => LerResumo()?.Pendentes ?? 0,
        description: "Mensagens ainda não publicadas e sem falha permanente.");
    private static readonly ObservableGauge<long> ReservadasAtivas = Meter.CreateObservableGauge(
        "nea.outbox.messages.reserved",
        () => LerResumo()?.ReservadasAtivas ?? 0,
        description: "Mensagens Outbox com lease ativo.");
    private static readonly ObservableGauge<long> Disponiveis = Meter.CreateObservableGauge(
        "nea.outbox.messages.available",
        () => LerResumo()?.DisponiveisParaPublicacao ?? 0,
        description: "Mensagens prontas para reserva e publicação.");
    private static readonly ObservableGauge<long> FalhasPermanentes = Meter.CreateObservableGauge(
        "nea.outbox.messages.permanent_failure",
        () => LerResumo()?.FalhasPermanentes ?? 0,
        description: "Mensagens que atingiram falha permanente.");
    private static readonly ObservableGauge<double> IdadeMaisAntiga = Meter.CreateObservableGauge(
        "nea.outbox.messages.oldest_pending_age_seconds",
        () => LerResumo()?.IdadeMensagemPendenteMaisAntigaSegundos ?? 0d,
        description: "Idade em segundos da mensagem pendente mais antiga.");
    private static readonly ObservableGauge<double> P95Latencia = Meter.CreateObservableGauge(
        "nea.outbox.publish.latency.p95_milliseconds",
        () => LerResumo()?.P95LatenciaPublicacaoMs24h ?? 0d,
        description: "Latência P95 de publicação nas últimas 24 horas, em milissegundos.");
    private static readonly ObservableGauge<double> MediaTentativas = Meter.CreateObservableGauge(
        "nea.outbox.publish.attempts.average",
        () => LerResumo()?.MediaTentativas24h ?? 0d,
        description: "Média de tentativas por mensagem criada nas últimas 24 horas.");
    private static readonly ObservableGauge<long> LeasesExpirados = Meter.CreateObservableGauge(
        "nea.outbox.leases.expired",
        () => LerResumo()?.ReservasExpiradas ?? 0,
        description: "Reservas Outbox expiradas ainda não publicadas.");
    private static readonly ObservableGauge<long> FalhasComErro = Meter.CreateObservableGauge(
        "nea.outbox.messages.errors_24h",
        () => LerResumo()?.FalhasComErro24h ?? 0,
        description: "Mensagens com erro registrado nas últimas 24 horas.");
    private static readonly ObservableGauge<long> SnapshotDisponivel = Meter.CreateObservableGauge(
        "nea.outbox.metrics.snapshot.available",
        () => LerResumo() is null ? 0L : 1L,
        description: "Indica se existe snapshot operacional da Outbox.");
    private static readonly ObservableGauge<double> IdadeSnapshot = Meter.CreateObservableGauge(
        "nea.outbox.metrics.snapshot.age_seconds",
        ObterIdadeSnapshotSegundos,
        description: "Idade em segundos do último snapshot operacional da Outbox.");

    public static long IniciarTentativa(string tipoEvento)
    {
        Tentativas.Add(1, new KeyValuePair<string, object?>("event.type", tipoEvento));
        return Stopwatch.GetTimestamp();
    }

    public static void Confirmar(string tipoEvento, long inicioTimestamp)
    {
        Confirmadas.Add(1, new KeyValuePair<string, object?>("event.type", tipoEvento));
        Duracao.Record(Stopwatch.GetElapsedTime(inicioTimestamp).TotalMilliseconds,
            new KeyValuePair<string, object?>("event.type", tipoEvento));
    }

    public static void RegistrarFalha(string tipoEvento) =>
        Falhas.Add(1, new KeyValuePair<string, object?>("event.type", tipoEvento));

    public static void AdiarSemDestinatarios(string tipoEvento) =>
        SemDestinatarios.Add(1, new KeyValuePair<string, object?>("event.type", tipoEvento));

    public static void RegistrarAckPerdido(string tipoEvento) =>
        AckPerdido.Add(1, new KeyValuePair<string, object?>("event.type", tipoEvento));

    public static void Inicializar() => _ = Meter;

    public static void AtualizarResumo(ResumoOutboxOperacional resumo, DateTimeOffset atualizadoEmUtc)
    {
        ArgumentNullException.ThrowIfNull(resumo);
        Volatile.Write(ref _resumoAtual, resumo);
        Interlocked.Exchange(ref _atualizadoEmUtcTicks, atualizadoEmUtc.UtcDateTime.Ticks);
    }

    private static ResumoOutboxOperacional? LerResumo() => Volatile.Read(ref _resumoAtual);

    private static double ObterIdadeSnapshotSegundos()
    {
        var ticks = Interlocked.Read(ref _atualizadoEmUtcTicks);
        if (ticks == 0)
            return 0d;

        return Math.Max(0d, (DateTime.UtcNow.Ticks - ticks) / (double)TimeSpan.TicksPerSecond);
    }
}
