using System.Diagnostics.Metrics;
using NeaLotoBingo.Api.Servicos;
using NeaLotoBingo.Persistencia.PostgreSQL.Outbox;
using Xunit;

namespace NeaLotoBingo.Api.Testes;

public sealed class MetricasOutboxTests
{
    [Fact]
    public void PublicadorRegistraContadoresEDuracaoComInstrumentosDeBaixaCardinalidade()
    {
        long tentativas = 0;
        long confirmadas = 0;
        long falhas = 0;
        long adiadas = 0;
        long ackPerdido = 0;
        double duracaoMs = -1;

        using var listener = new MeterListener();
        listener.InstrumentPublished = (instrumento, observador) =>
        {
            if (instrumento.Meter.Name == MetricasOutbox.NomeMeter)
                observador.EnableMeasurementEvents(instrumento);
        };
        listener.SetMeasurementEventCallback<long>((instrumento, valor, _, _) =>
        {
            switch (instrumento.Name)
            {
                case "nea.outbox.publish.attempts": Interlocked.Add(ref tentativas, valor); break;
                case "nea.outbox.publish.confirmed": Interlocked.Add(ref confirmadas, valor); break;
                case "nea.outbox.publish.failures": Interlocked.Add(ref falhas, valor); break;
                case "nea.outbox.publish.deferred": Interlocked.Add(ref adiadas, valor); break;
                case "nea.outbox.publish.ack_lost": Interlocked.Add(ref ackPerdido, valor); break;
            }
        });
        listener.SetMeasurementEventCallback<double>((instrumento, valor, _, _) =>
        {
            if (instrumento.Name == "nea.outbox.publish.duration")
                duracaoMs = valor;
        });
        listener.Start();

        var inicio = MetricasOutbox.IniciarTentativa("BOLA_SORTEADA");
        MetricasOutbox.Confirmar("BOLA_SORTEADA", inicio);
        MetricasOutbox.RegistrarFalha("BOLA_SORTEADA");
        MetricasOutbox.AdiarSemDestinatarios("BOLA_SORTEADA");
        MetricasOutbox.RegistrarAckPerdido("BOLA_SORTEADA");

        Assert.Equal(1, tentativas);
        Assert.Equal(1, confirmadas);
        Assert.Equal(1, falhas);
        Assert.Equal(1, adiadas);
        Assert.Equal(1, ackPerdido);
        Assert.True(duracaoMs >= 0);
    }

    [Fact]
    public void SnapshotOperacionalExpoeBacklogIdadeLatenciaLeasesEFrescor()
    {
        var agora = DateTimeOffset.UtcNow;
        var resumo = new ResumoOutboxOperacional(
            Pendentes: 12,
            ReservadasAtivas: 3,
            DisponiveisParaPublicacao: 9,
            FalhasPermanentes: 2,
            MensagemPendenteMaisAntigaUtc: agora.AddSeconds(-45),
            IdadeMensagemPendenteMaisAntigaSegundos: 45,
            P95LatenciaPublicacaoMs24h: 83.5,
            MediaTentativas24h: 1.25,
            ReservasExpiradas: 1,
            FalhasComErro24h: 4);

        MetricasOutbox.AtualizarResumo(resumo, agora);

        var inteiros = new Dictionary<string, long>(StringComparer.Ordinal);
        var decimais = new Dictionary<string, double>(StringComparer.Ordinal);

        using var listener = new MeterListener();
        listener.InstrumentPublished = (instrumento, observador) =>
        {
            if (instrumento.Meter.Name == MetricasOutbox.NomeMeter)
                observador.EnableMeasurementEvents(instrumento);
        };
        listener.SetMeasurementEventCallback<long>((instrumento, valor, _, _) =>
            inteiros[instrumento.Name] = valor);
        listener.SetMeasurementEventCallback<double>((instrumento, valor, _, _) =>
            decimais[instrumento.Name] = valor);
        listener.Start();
        listener.RecordObservableInstruments();

        Assert.Equal(12, inteiros["nea.outbox.messages.pending"]);
        Assert.Equal(3, inteiros["nea.outbox.messages.reserved"]);
        Assert.Equal(9, inteiros["nea.outbox.messages.available"]);
        Assert.Equal(2, inteiros["nea.outbox.messages.permanent_failure"]);
        Assert.Equal(1, inteiros["nea.outbox.leases.expired"]);
        Assert.Equal(4, inteiros["nea.outbox.messages.errors_24h"]);
        Assert.Equal(1, inteiros["nea.outbox.metrics.snapshot.available"]);
        Assert.Equal(45, decimais["nea.outbox.messages.oldest_pending_age_seconds"]);
        Assert.Equal(83.5, decimais["nea.outbox.publish.latency.p95_milliseconds"]);
        Assert.Equal(1.25, decimais["nea.outbox.publish.attempts.average"]);
        Assert.True(decimais["nea.outbox.metrics.snapshot.age_seconds"] >= 0);
    }
}
