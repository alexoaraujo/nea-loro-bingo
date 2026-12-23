using System.Diagnostics.Metrics;
using NeaLotoBingo.Api.Servicos;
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
}
