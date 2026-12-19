using NeaLotoBingo.Dominio.Cartelas;

namespace NeaLotoBingo.Dominio.Apuracao;

/// <summary>Apura as etapas tradicionais sem confiar em marcações informadas pelo cliente.</summary>
public static class AvaliadorPremiacaoTradicional
{
    public static IReadOnlyList<EtapaPremiacaoTradicional> Avaliar(
        Cartela15 cartela,
        IEnumerable<int> numerosSorteados)
    {
        ArgumentNullException.ThrowIfNull(cartela);
        ArgumentNullException.ThrowIfNull(numerosSorteados);

        var sorteados = numerosSorteados.ToHashSet();
        if (sorteados.Any(numero => numero is < 1 or > 90))
            throw new ArgumentOutOfRangeException(nameof(numerosSorteados));

        var etapas = new List<EtapaPremiacaoTradicional>();
        foreach (var etapa in Enum.GetValues<EtapaPremiacaoTradicional>())
        {
            var completa = CatalogoPadroesTradicionais.Obter(etapa)
                .Any(padrao => AvaliadorDePadrao.EstaCompleto(cartela, sorteados, padrao));
            if (completa)
                etapas.Add(etapa);
        }

        return etapas.AsReadOnly();
    }
}
