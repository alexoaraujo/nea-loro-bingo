using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace NeaLotoBingo.Api.Servicos;

/// <summary>
/// Instrumentação de baixa cardinalidade do publicador Outbox.
/// Os instrumentos podem ser coletados por OpenTelemetry/MeterListener.
/// </summary>
public static class MetricasOutbox
{
    public const string NomeMeter = "NeaLotoBingo.Outbox";
    private static readonly Meter Meter = new(NomeMeter, "1.0.0");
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
}
