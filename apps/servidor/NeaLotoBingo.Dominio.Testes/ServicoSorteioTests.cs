using NeaLotoBingo.Dominio.Sorteio;

namespace NeaLotoBingo.Dominio.Testes;

public sealed class ServicoSorteioTests
{
    [Fact]
    public async Task PersisteAntesDeRetornarEventoParaPublicacao()
    {
        var repositorio = new RepositorioMemoria();
        var servico = new ServicoSorteio(repositorio);
        var rodadaId = Guid.NewGuid();

        var evento = await servico.SortearProximaAsync(rodadaId, "requisicao-001");

        Assert.True(repositorio.Persistido);
        Assert.Equal(rodadaId, evento.RodadaId);
        Assert.Equal(1, evento.Sequencia);
        Assert.InRange(evento.Numero, 1, 90);
    }

    [Fact]
    public async Task RejeitaRodadaVazia()
    {
        var servico = new ServicoSorteio(new RepositorioMemoria());
        await Assert.ThrowsAsync<ArgumentException>(() =>
            servico.SortearProximaAsync(Guid.Empty, "requisicao-002"));
    }

    [Fact]
    public async Task NaoRetornaEventoQuandoPersistenciaFalha()
    {
        var servico = new ServicoSorteio(new RepositorioMemoria(falhar: true));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            servico.SortearProximaAsync(Guid.NewGuid(), "requisicao-003"));
    }

    private sealed class RepositorioMemoria(bool falhar = false) : IRepositorioSorteio
    {
        public bool Persistido { get; private set; }

        public Task<EventoBolaSorteada> PersistirProximaBolaAsync(
            Guid rodadaId,
            int numeroCandidato,
            string chaveIdempotencia,
            DateTimeOffset ocorridoEmUtc,
            CancellationToken cancellationToken)
        {
            if (falhar)
                throw new InvalidOperationException("Falha sintética de persistência.");

            Persistido = true;
            return Task.FromResult(new EventoBolaSorteada(
                Guid.NewGuid(), rodadaId, 1, numeroCandidato, ocorridoEmUtc));
        }
    }
}
