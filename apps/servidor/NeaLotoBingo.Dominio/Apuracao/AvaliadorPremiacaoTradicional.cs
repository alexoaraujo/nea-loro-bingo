using NeaLotoBingo.Dominio.Cartelas;

namespace NeaLotoBingo.Dominio.Apuracao;

/// <summary>Apura padrões a partir das bolas persistidas, sem confiar no cliente.</summary>
public static class AvaliadorPremiacaoTradicional
{
    /// <summary>
    /// Compatibilidade com o fluxo persistido legado: mantém a avaliação das
    /// três etapas atualmente materializadas no banco até a migration/configuração
    /// versionada por rodada ser integrada.
    /// </summary>
    public static IReadOnlyList<EtapaPremiacaoTradicional> Avaliar(
        Cartela15 cartela,
        IEnumerable<int> numerosSorteados)
    {
        ArgumentNullException.ThrowIfNull(cartela);
        ArgumentNullException.ThrowIfNull(numerosSorteados);

        var sorteados = ValidarNumerosSorteados(numerosSorteados);
        var etapas = new List<EtapaPremiacaoTradicional>();
        foreach (var etapa in new[]
                 {
                     EtapaPremiacaoTradicional.UmaLinha,
                     EtapaPremiacaoTradicional.DuasLinhas,
                     EtapaPremiacaoTradicional.CartelaCheia
                 })
        {
            if (EstaEtapaCompleta(cartela, sorteados, etapa))
                etapas.Add(etapa);
        }

        return etapas.AsReadOnly();
    }

    /// <summary>
    /// Avalia somente as modalidades normais habilitadas na configuração
    /// imutável da rodada. Bingo Consolação possui fluxo temporal separado.
    /// </summary>
    public static IReadOnlyList<EtapaPremiacaoTradicional> Avaliar(
        Cartela15 cartela,
        IEnumerable<int> numerosSorteados,
        ConfiguracaoPremiacaoRodada configuracao)
    {
        ArgumentNullException.ThrowIfNull(cartela);
        ArgumentNullException.ThrowIfNull(configuracao);

        var sorteados = ValidarNumerosSorteados(numerosSorteados);
        var etapas = new List<EtapaPremiacaoTradicional>();
        foreach (var etapa in configuracao.EtapasNormaisHabilitadas)
        {
            if (EstaEtapaCompleta(cartela, sorteados, etapa))
                etapas.Add(etapa);
        }

        return etapas.AsReadOnly();
    }

    private static HashSet<int> ValidarNumerosSorteados(IEnumerable<int> numerosSorteados)
    {
        ArgumentNullException.ThrowIfNull(numerosSorteados);
        var sorteados = numerosSorteados.ToHashSet();
        if (sorteados.Any(numero => numero is < 1 or > 90))
            throw new ArgumentOutOfRangeException(nameof(numerosSorteados));
        return sorteados;
    }

    private static bool EstaEtapaCompleta(
        Cartela15 cartela,
        ISet<int> sorteados,
        EtapaPremiacaoTradicional etapa) =>
        CatalogoPadroesTradicionais.Obter(etapa)
            .Any(padrao => AvaliadorDePadrao.EstaCompleto(cartela, sorteados, padrao));
}
