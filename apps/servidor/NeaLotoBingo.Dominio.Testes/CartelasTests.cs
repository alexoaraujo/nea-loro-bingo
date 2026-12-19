using NeaLotoBingo.Dominio.Cartelas;

namespace NeaLotoBingo.Dominio.Testes;

public sealed class CartelasTests
{
    [Fact]
    public void GeradorMantemInvariantesEmMilCartelas()
    {
        for (var tentativa = 0; tentativa < 1_000; tentativa++)
        {
            var cartela = GeradorCartela15.GerarCartela90();

            Assert.Equal(15, cartela.Posicoes.Count);
            Assert.Equal(15, cartela.Posicoes.Select(x => x.Numero).Distinct().Count());

            for (var linha = 0; linha < Cartela90.QuantidadeLinhas; linha++)
            {
                Assert.Equal(5, cartela.Posicoes.Count(x => x.Linha == linha));
                Assert.Equal(5, cartela.Compacta3x5.ObterGrupo(linha).Count);
            }

            for (var coluna = 0; coluna < Cartela90.QuantidadeColunas; coluna++)
            {
                var faixa = Cartela90.ObterFaixaColuna(coluna);
                var posicoes = cartela.Posicoes
                    .Where(x => x.Coluna == coluna)
                    .OrderBy(x => x.Linha)
                    .ToArray();

                Assert.InRange(posicoes.Length, 1, 3);
                Assert.All(posicoes, x => Assert.InRange(x.Numero, faixa.Inicio, faixa.Fim));
                Assert.Equal(posicoes.Select(x => x.Numero).Order(), posicoes.Select(x => x.Numero));
            }

            var numerosMatriz = cartela.Matriz3x9
                .SelectMany(linha => linha)
                .Where(numero => numero.HasValue)
                .Select(numero => numero!.Value)
                .Order()
                .ToArray();

            Assert.Equal(cartela.Compacta3x5.Numeros.Order(), numerosMatriz);
        }
    }

    [Fact]
    public void Cartela90RejeitaQuantidadeDiferenteDeQuinze()
    {
        Assert.Throws<ArgumentException>(() =>
            new Cartela90(CriarCartelaValida().Take(14)));
    }

    [Fact]
    public void Cartela90RejeitaPosicaoDuplicada()
    {
        var posicoes = CriarCartelaValida();
        posicoes[14] = posicoes[0];

        Assert.Throws<ArgumentException>(() => new Cartela90(posicoes));
    }

    [Fact]
    public void Cartela90RejeitaNumeroDuplicado()
    {
        var posicoes = CriarCartelaValida();
        posicoes[14] = posicoes[14] with { Numero = posicoes[0].Numero };

        Assert.Throws<ArgumentException>(() => new Cartela90(posicoes));
    }

    [Fact]
    public void Cartela90RejeitaLinhaComQuantidadeIncorreta()
    {
        var posicoes = CriarCartelaValida();
        posicoes[0] = posicoes[0] with { Linha = 1 };

        Assert.Throws<ArgumentException>(() => new Cartela90(posicoes));
    }

    [Fact]
    public void Cartela90RejeitaNumeroForaDaFaixaDaColuna()
    {
        var posicoes = CriarCartelaValida();
        posicoes[0] = posicoes[0] with { Numero = 12 };

        Assert.Throws<ArgumentException>(() => new Cartela90(posicoes));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(91)]
    public void Cartela90RejeitaNumeroForaDoUniverso(int numero)
    {
        var posicoes = CriarCartelaValida();
        posicoes[0] = posicoes[0] with { Numero = numero };

        Assert.Throws<ArgumentOutOfRangeException>(() => new Cartela90(posicoes));
    }

    [Fact]
    public void Cartela90RejeitaNumerosForaDeOrdemNaColuna()
    {
        var posicoes = CriarCartelaValida();
        posicoes[0] = posicoes[0] with { Numero = 2 };
        posicoes[10] = posicoes[10] with { Numero = 1 };

        Assert.Throws<ArgumentException>(() => new Cartela90(posicoes));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(9)]
    public void ObterFaixaRejeitaColunaInexistente(int coluna)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Cartela90.ObterFaixaColuna(coluna));
    }

    private static List<PosicaoCartela90> CriarCartelaValida() =>
    [
        new(0, 0, 1), new(0, 1, 10), new(0, 2, 20), new(0, 3, 30), new(0, 4, 40),
        new(1, 4, 41), new(1, 5, 50), new(1, 6, 60), new(1, 7, 70), new(1, 8, 80),
        new(2, 0, 2), new(2, 1, 11), new(2, 2, 21), new(2, 3, 31), new(2, 8, 81)
    ];
}
