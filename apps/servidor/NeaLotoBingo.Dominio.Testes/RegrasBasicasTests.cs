using NeaLotoBingo.Dominio.Apuracao;
using NeaLotoBingo.Dominio.Cartelas;
using NeaLotoBingo.Dominio.Sorteio;

namespace NeaLotoBingo.Dominio.Testes;

public sealed class RegrasBasicasTests
{
    [Fact]
    public void SequenciaPossuiNoventaNumerosSemRepeticao()
    {
        var sequencia = Loto90.CriarSequencia();

        Assert.Equal(90, sequencia.Count);
        Assert.Equal(90, sequencia.Distinct().Count());
        Assert.Equal(Enumerable.Range(1, 90), sequencia.Order());
    }

    [Fact]
    public void CartelaGeradaTemQuinzeNumerosDistintosEmTresGruposDeCinco()
    {
        var cartela = GeradorCartela15.Gerar();

        Assert.Equal(15, cartela.Numeros.Count);
        Assert.Equal(15, cartela.Numeros.Distinct().Count());
        Assert.All(Enumerable.Range(0, 3), grupo => Assert.Equal(5, cartela.ObterGrupo(grupo).Count));
        Assert.All(cartela.Numeros, numero => Assert.InRange(numero, 1, 90));
    }

    [Fact]
    public void CartelaRejeitaNumeroDuplicado()
    {
        var numeros = Enumerable.Range(1, 14).Append(14);
        Assert.Throws<ArgumentException>(() => new Cartela15(numeros));
    }

    [Fact]
    public void PadraoConfiguradoSoECompletoQuandoTodasAsPosicoesForamSorteadas()
    {
        var cartela = new Cartela15(Enumerable.Range(1, 15));
        var padrao = new PadraoVencedor("PADRAO_TESTE", [0, 1, 2, 3, 4]);

        Assert.False(AvaliadorDePadrao.EstaCompleto(cartela, [1, 2, 3, 4], padrao));
        Assert.True(AvaliadorDePadrao.EstaCompleto(cartela, [1, 2, 3, 4, 5], padrao));
    }

    [Fact]
    public void PadraoRejeitaPosicaoForaDaCartela()
    {
        Assert.Throws<ArgumentException>(() => new PadraoVencedor("INVALIDO", [0, 15]));
    }
}
