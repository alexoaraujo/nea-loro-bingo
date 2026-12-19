using NeaLotoBingo.Dominio.Rodadas;

namespace NeaLotoBingo.Dominio.Testes;

public sealed class MaquinaEstadosRodadaTests
{
    private static readonly Guid RodadaId = Guid.Parse("d9a0e5d4-8d44-4f62-a0b2-51a8c2c3d4e5");

    [Theory]
    [InlineData(EstadoRodada.Rascunho, EstadoRodada.Pronta)]
    [InlineData(EstadoRodada.Pronta, EstadoRodada.Aberta)]
    [InlineData(EstadoRodada.Aberta, EstadoRodada.Pausada)]
    [InlineData(EstadoRodada.Pausada, EstadoRodada.Aberta)]
    [InlineData(EstadoRodada.Aberta, EstadoRodada.Sorteando)]
    [InlineData(EstadoRodada.Sorteando, EstadoRodada.Finalizando)]
    [InlineData(EstadoRodada.Finalizando, EstadoRodada.Concluida)]
    public void AceitaTransicoesPrevistas(EstadoRodada atual, EstadoRodada proximo)
    {
        var transicao = MaquinaEstadosRodada.Transitar(RodadaId, atual, proximo, "teste");

        Assert.Equal(atual, transicao.EstadoAnterior);
        Assert.Equal(proximo, transicao.EstadoAtual);
        Assert.Equal(RodadaId, transicao.RodadaId);
    }

    [Fact]
    public void RejeitaPularEtapasDoCiclo()
    {
        Assert.Throws<InvalidOperationException>(() =>
            MaquinaEstadosRodada.Transitar(RodadaId, EstadoRodada.Rascunho, EstadoRodada.Aberta, "atalho"));
    }

    [Fact]
    public void CancelamentoExigeAutorizacao()
    {
        Assert.Throws<UnauthorizedAccessException>(() =>
            MaquinaEstadosRodada.Transitar(RodadaId, EstadoRodada.Aberta, EstadoRodada.Cancelada, "cancelar"));

        var resultado = MaquinaEstadosRodada.Transitar(
            RodadaId, EstadoRodada.Aberta, EstadoRodada.Cancelada, "cancelamento autorizado",
            cancelamentoAutorizado: true);

        Assert.Equal(EstadoRodada.Cancelada, resultado.EstadoAtual);
    }

    [Fact]
    public void EstadosTerminaisNaoPodemSerReabertos()
    {
        Assert.Throws<InvalidOperationException>(() =>
            MaquinaEstadosRodada.Transitar(RodadaId, EstadoRodada.Concluida, EstadoRodada.Aberta, "reabrir"));
        Assert.Throws<InvalidOperationException>(() =>
            MaquinaEstadosRodada.Transitar(RodadaId, EstadoRodada.Cancelada, EstadoRodada.Aberta, "reabrir"));
    }

    [Fact]
    public void ExigeIdentificadorEMotivo()
    {
        Assert.Throws<ArgumentException>(() =>
            MaquinaEstadosRodada.Transitar(Guid.Empty, EstadoRodada.Rascunho, EstadoRodada.Pronta, "teste"));
        Assert.Throws<ArgumentException>(() =>
            MaquinaEstadosRodada.Transitar(RodadaId, EstadoRodada.Rascunho, EstadoRodada.Pronta, " "));
    }
}
