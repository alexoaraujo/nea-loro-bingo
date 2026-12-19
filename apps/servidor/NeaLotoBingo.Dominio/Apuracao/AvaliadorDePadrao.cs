using NeaLotoBingo.Dominio.Cartelas;

namespace NeaLotoBingo.Dominio.Apuracao;

public static class AvaliadorDePadrao
{
    public static bool EstaCompleto(Cartela15 cartela, IEnumerable<int> numerosSorteados, PadraoVencedor padrao)
    {
        ArgumentNullException.ThrowIfNull(cartela);
        ArgumentNullException.ThrowIfNull(numerosSorteados);
        ArgumentNullException.ThrowIfNull(padrao);

        var sorteados = numerosSorteados.ToHashSet();
        return padrao.Posicoes.All(posicao => sorteados.Contains(cartela.Numeros[posicao]));
    }
}
