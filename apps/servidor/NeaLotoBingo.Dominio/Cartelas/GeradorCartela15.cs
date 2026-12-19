using System.Security.Cryptography;

namespace NeaLotoBingo.Dominio.Cartelas;

/// <summary>
/// Gera uma cartela tradicional LOTO 90 (3x9), com 15 números,
/// cinco por linha e um a três por coluna. A visualização 3x5 é
/// uma projeção compacta das mesmas posições, não outra cartela.
/// </summary>
public static class GeradorCartela15
{
    public static Cartela15 Gerar() => GerarCartela90().Compacta3x5;

    public static Cartela90 GerarCartela90()
    {
        while (true)
        {
            var quantidades = Enumerable.Repeat(1, Cartela90.QuantidadeColunas).ToArray();
            var extras = Cartela90.QuantidadeNumeros - Cartela90.QuantidadeColunas;
            while (extras > 0)
            {
                var coluna = RandomNumberGenerator.GetInt32(Cartela90.QuantidadeColunas);
                if (quantidades[coluna] == 3) continue;
                quantidades[coluna]++;
                extras--;
            }

            var linhasPorColuna = new int[Cartela90.QuantidadeColunas][];
            var capacidadeLinhas = new int[Cartela90.QuantidadeLinhas];
            if (!DistribuirLinhas(0, quantidades, linhasPorColuna, capacidadeLinhas))
                continue;

            var posicoes = new List<PosicaoCartela90>(Cartela90.QuantidadeNumeros);
            for (var coluna = 0; coluna < Cartela90.QuantidadeColunas; coluna++)
            {
                var faixa = Cartela90.ObterFaixaColuna(coluna);
                var numeros = SelecionarNumeros(faixa.Inicio, faixa.Fim, quantidades[coluna]);
                var linhas = linhasPorColuna[coluna];

                for (var indice = 0; indice < linhas.Length; indice++)
                    posicoes.Add(new PosicaoCartela90(linhas[indice], coluna, numeros[indice]));
            }

            return new Cartela90(posicoes);
        }
    }

    private static bool DistribuirLinhas(
        int colunaAtual,
        IReadOnlyList<int> quantidades,
        int[][] linhasPorColuna,
        int[] capacidadeLinhas)
    {
        if (colunaAtual == Cartela90.QuantidadeColunas)
            return capacidadeLinhas.All(x => x == 5);

        var combinacoes = ObterCombinacoes(quantidades[colunaAtual]);
        Embaralhar(combinacoes);

        foreach (var combinacao in combinacoes)
        {
            if (combinacao.Any(linha => capacidadeLinhas[linha] >= 5))
                continue;

            foreach (var linha in combinacao)
                capacidadeLinhas[linha]++;

            var colunasRestantes = Cartela90.QuantidadeColunas - colunaAtual - 1;
            var viavel = Enumerable.Range(0, Cartela90.QuantidadeLinhas)
                .All(linha => capacidadeLinhas[linha] <= 5
                    && capacidadeLinhas[linha] + colunasRestantes >= 5);

            if (viavel)
            {
                linhasPorColuna[colunaAtual] = combinacao;
                if (DistribuirLinhas(colunaAtual + 1, quantidades, linhasPorColuna, capacidadeLinhas))
                    return true;
            }

            foreach (var linha in combinacao)
                capacidadeLinhas[linha]--;
        }

        return false;
    }

    private static List<int[]> ObterCombinacoes(int quantidade) => quantidade switch
    {
        1 => [[0], [1], [2]],
        2 => [[0, 1], [0, 2], [1, 2]],
        3 => [[0, 1, 2]],
        _ => throw new ArgumentOutOfRangeException(nameof(quantidade))
    };

    private static int[] SelecionarNumeros(int inicio, int fim, int quantidade)
    {
        var disponiveis = Enumerable.Range(inicio, fim - inicio + 1).ToArray();
        for (var indice = 0; indice < quantidade; indice++)
        {
            var escolhido = RandomNumberGenerator.GetInt32(indice, disponiveis.Length);
            (disponiveis[indice], disponiveis[escolhido]) =
                (disponiveis[escolhido], disponiveis[indice]);
        }

        return disponiveis.Take(quantidade).Order().ToArray();
    }

    private static void Embaralhar(IList<int[]> combinacoes)
    {
        for (var indice = combinacoes.Count - 1; indice > 0; indice--)
        {
            var escolhido = RandomNumberGenerator.GetInt32(indice + 1);
            (combinacoes[indice], combinacoes[escolhido]) =
                (combinacoes[escolhido], combinacoes[indice]);
        }
    }
}
