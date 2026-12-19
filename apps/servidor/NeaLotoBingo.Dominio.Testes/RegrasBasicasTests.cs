using NeaLotoBingo.Dominio.Apuracao;
using NeaLotoBingo.Dominio.Cartelas;
using NeaLotoBingo.Dominio.Apuracao;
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
    public void Cartela90RespeitaMatrizTradicional3x9()
    {
        var cartela = GeradorCartela15.GerarCartela90();

        Assert.Equal(15, cartela.Posicoes.Count);
        Assert.Equal(3, cartela.Matriz3x9.Count);
        Assert.All(cartela.Matriz3x9, linha =>
        {
            Assert.Equal(9, linha.Count);
            Assert.Equal(5, linha.Count(numero => numero.HasValue));
        });

        for (var coluna = 0; coluna < 9; coluna++)
        {
            var faixa = Cartela90.ObterFaixaColuna(coluna);
            var numeros = cartela.Posicoes.Where(posicao => posicao.Coluna == coluna)
                .OrderBy(posicao => posicao.Linha).ToArray();
            Assert.InRange(numeros.Length, 1, 3);
            Assert.All(numeros, posicao => Assert.InRange(posicao.Numero, faixa.Inicio, faixa.Fim));
            Assert.Equal(numeros.Select(posicao => posicao.Numero).Order(),
                numeros.Select(posicao => posicao.Numero));
        }
    }

    [Fact]
    public void VisaoCompacta3x5PreservaAsMesmasLinhasDaMatriz3x9()
    {
        var cartela = GeradorCartela15.GerarCartela90();

        for (var linha = 0; linha < 3; linha++)
        {
            var numerosMatriz = cartela.Matriz3x9[linha].Where(numero => numero.HasValue)
                .Select(numero => numero!.Value);
            Assert.Equal(numerosMatriz, cartela.Compacta3x5.ObterGrupo(linha));
        }
    }


    [Fact]
    public void PremiacoesTradicionaisReconhecemUmaLinhaDuasLinhasECartelaCheia()
    {
        var cartela = GeradorCartela15.Gerar();
        var umaLinha = AvaliadorPremiacaoTradicional.Avaliar(
            cartela, cartela.ObterGrupo(0));
        Assert.Contains(EtapaPremiacaoTradicional.UmaLinha, umaLinha);
        Assert.DoesNotContain(EtapaPremiacaoTradicional.DuasLinhas, umaLinha);

        var duasLinhas = AvaliadorPremiacaoTradicional.Avaliar(
            cartela, cartela.ObterGrupo(0).Concat(cartela.ObterGrupo(1)));
        Assert.Contains(EtapaPremiacaoTradicional.DuasLinhas, duasLinhas);

        var cartelaCheia = AvaliadorPremiacaoTradicional.Avaliar(
            cartela, cartela.Numeros);
        Assert.Contains(EtapaPremiacaoTradicional.CartelaCheia, cartelaCheia);
    }

    [Fact]
    public void CatalogoTradicionalPossuiTresAlternativasDeLinhaEDuasLinhas()
    {
        Assert.Equal(3, CatalogoPadroesTradicionais.Obter(EtapaPremiacaoTradicional.UmaLinha).Count);
        Assert.Equal(3, CatalogoPadroesTradicionais.Obter(EtapaPremiacaoTradicional.DuasLinhas).Count);
        Assert.Single(CatalogoPadroesTradicionais.Obter(EtapaPremiacaoTradicional.CartelaCheia));
    }


    [Fact]
    public void ApuracaoReconheceTodosOsGanhadoresDoMesmoCorte()
    {
        var rodadaId = Guid.NewGuid();
        var matriz = GeradorCartela15.GerarCartela90();
        var cartelas = new[]
        {
            CartelaDistribuida.Criar(Guid.NewGuid(), rodadaId, "jogador-1", 1, matriz, DateTimeOffset.UtcNow),
            CartelaDistribuida.Criar(Guid.NewGuid(), rodadaId, "jogador-2", 1, matriz, DateTimeOffset.UtcNow)
        };

        var ganhadores = ApuradorTradicional.Apurar(
            cartelas, matriz.Compacta3x5.ObterGrupo(0));

        Assert.Equal(2, ganhadores.Count);
        Assert.All(ganhadores, ganhador =>
            Assert.Equal(EtapaPremiacaoTradicional.UmaLinha, ganhador.Etapa));
        Assert.Equal(2, ganhadores.Select(ganhador => ganhador.CartelaId).Distinct().Count());
    }

    [Fact]
    public void ApuracaoIgnoraEtapasJaEncerradas()
    {
        var rodadaId = Guid.NewGuid();
        var matriz = GeradorCartela15.GerarCartela90();
        var cartela = CartelaDistribuida.Criar(
            Guid.NewGuid(), rodadaId, "jogador-1", 1, matriz, DateTimeOffset.UtcNow);

        var ganhadores = ApuradorTradicional.Apurar(
            [cartela], matriz.Compacta3x5.ObterGrupo(0),
            new HashSet<EtapaPremiacaoTradicional> { EtapaPremiacaoTradicional.UmaLinha });

        Assert.Empty(ganhadores);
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
