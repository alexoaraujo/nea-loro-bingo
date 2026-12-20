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
    public void CatalogoTradicionalPossuiPadroesEsperados()
    {
        Assert.Equal(3, CatalogoPadroesTradicionais.Obter(EtapaPremiacaoTradicional.UmaLinha).Count);
        Assert.Equal(3, CatalogoPadroesTradicionais.Obter(EtapaPremiacaoTradicional.DuasLinhas).Count);
        Assert.Single(CatalogoPadroesTradicionais.Obter(EtapaPremiacaoTradicional.CartelaCheia));
        Assert.Single(CatalogoPadroesTradicionais.Obter(EtapaPremiacaoTradicional.Quadra));
    }

    [Fact]
    public void ConfiguracaoPadraoHabilitaLinhaBingoEAcumuladoSemEspeciais()
    {
        var configuracao = ConfiguracaoPremiacaoRodada.Padrao;

        Assert.Contains(EtapaPremiacaoTradicional.UmaLinha, configuracao.EtapasNormaisHabilitadas);
        Assert.Contains(EtapaPremiacaoTradicional.CartelaCheia, configuracao.EtapasNormaisHabilitadas);
        Assert.True(configuracao.AcumuladoHabilitado);
        Assert.Equal(40, configuracao.LimiteAcumuladoEmBolas);
        Assert.DoesNotContain(EtapaPremiacaoTradicional.Quadra, configuracao.EtapasNormaisHabilitadas);
        Assert.DoesNotContain(EtapaPremiacaoTradicional.DuasLinhas, configuracao.EtapasNormaisHabilitadas);
        Assert.False(configuracao.BingoConsolacaoHabilitado);
    }


    [Fact]
    public void LimiteDoAcumuladoEhConfiguravelEValidadoPorRodada()
    {
        var configuracao = new ConfiguracaoPremiacaoRodada(limiteAcumuladoEmBolas: 45);

        Assert.True(configuracao.AcumuladoHabilitado);
        Assert.Equal(45, configuracao.LimiteAcumuladoEmBolas);
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new ConfiguracaoPremiacaoRodada(limiteAcumuladoEmBolas: 0));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new ConfiguracaoPremiacaoRodada(limiteAcumuladoEmBolas: 91));
    }

    [Fact]
    public void ConfiguracaoEspecialHabilitaSomenteModalidadesSelecionadas()
    {
        var configuracao = new ConfiguracaoPremiacaoRodada(
            quadraHabilitada: true,
            duplaLinhaHabilitada: true,
            bingoConsolacaoHabilitado: false);

        Assert.Contains(EtapaPremiacaoTradicional.Quadra, configuracao.EtapasNormaisHabilitadas);
        Assert.Contains(EtapaPremiacaoTradicional.DuasLinhas, configuracao.EtapasNormaisHabilitadas);
        Assert.Contains(EtapaPremiacaoTradicional.CartelaCheia, configuracao.EtapasNormaisHabilitadas);
        Assert.False(configuracao.BingoConsolacaoHabilitado);
    }

    [Fact]
    public void QuadraUsaPrimeiroEUltimoOcupadosDasLinhasSuperiorEInferior()
    {
        var cartela = new Cartela15(Enumerable.Range(1, 15));
        var configuracao = new ConfiguracaoPremiacaoRodada(quadraHabilitada: true);

        var semUmCanto = AvaliadorPremiacaoTradicional.Avaliar(
            cartela, [1, 5, 11], configuracao);
        var comOsQuatroCantos = AvaliadorPremiacaoTradicional.Avaliar(
            cartela, [1, 5, 11, 15], configuracao);

        Assert.DoesNotContain(EtapaPremiacaoTradicional.Quadra, semUmCanto);
        Assert.Contains(EtapaPremiacaoTradicional.Quadra, comOsQuatroCantos);
    }

    [Fact]
    public void QuadraTemOsMesmosQuatroCantosNaVisao3x9E3x5()
    {
        var cartela = GeradorCartela15.GerarCartela90();
        var compacta = cartela.Compacta3x5;
        var cantosMatriz = new[]
        {
            cartela.Matriz3x9[0].First(numero => numero.HasValue)!.Value,
            cartela.Matriz3x9[0].Last(numero => numero.HasValue)!.Value,
            cartela.Matriz3x9[2].First(numero => numero.HasValue)!.Value,
            cartela.Matriz3x9[2].Last(numero => numero.HasValue)!.Value
        };

        Assert.Equal(new[] { compacta.Numeros[0], compacta.Numeros[4],
            compacta.Numeros[10], compacta.Numeros[14] }, cantosMatriz);
    }

    [Fact]
    public void ApuracaoConfiguradaNaoHabilitaPremiacoesEspeciaisPorPadrao()
    {
        var cartela = new Cartela15(Enumerable.Range(1, 15));
        var resultado = AvaliadorPremiacaoTradicional.Avaliar(
            cartela, cartela.Numeros, ConfiguracaoPremiacaoRodada.Padrao);

        Assert.Contains(EtapaPremiacaoTradicional.CartelaCheia, resultado);
        Assert.DoesNotContain(EtapaPremiacaoTradicional.DuasLinhas, resultado);
        Assert.DoesNotContain(EtapaPremiacaoTradicional.Quadra, resultado);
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
