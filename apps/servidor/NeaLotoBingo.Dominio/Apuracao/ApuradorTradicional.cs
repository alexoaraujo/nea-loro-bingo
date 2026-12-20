using NeaLotoBingo.Dominio.Cartelas;

namespace NeaLotoBingo.Dominio.Apuracao;

/// <summary>
/// Identifica todos os cartões vencedores no mesmo corte de bolas.
/// Não escolhe um único vencedor quando há empate simultâneo.
/// </summary>
public static class ApuradorTradicional
{
    /// <summary>Compatibilidade com o fluxo anterior à configuração por rodada.</summary>
    public static IReadOnlyList<GanhadorEtapa> Apurar(
        IEnumerable<CartelaDistribuida> cartelas,
        IEnumerable<int> numerosSorteados,
        ISet<EtapaPremiacaoTradicional>? etapasEncerradas = null) =>
        ApurarInterno(cartelas, numerosSorteados,
            (cartela, sorteados) => AvaliadorPremiacaoTradicional.Avaliar(cartela, sorteados),
            etapasEncerradas);

    /// <summary>Apura exclusivamente as etapas normais habilitadas na rodada.</summary>
    public static IReadOnlyList<GanhadorEtapa> Apurar(
        IEnumerable<CartelaDistribuida> cartelas,
        IEnumerable<int> numerosSorteados,
        ConfiguracaoPremiacaoRodada configuracao,
        ISet<EtapaPremiacaoTradicional>? etapasEncerradas = null)
    {
        ArgumentNullException.ThrowIfNull(configuracao);
        return ApurarInterno(cartelas, numerosSorteados,
            (cartela, sorteados) => AvaliadorPremiacaoTradicional.Avaliar(
                cartela, sorteados, configuracao),
            etapasEncerradas);
    }

    private static IReadOnlyList<GanhadorEtapa> ApurarInterno(
        IEnumerable<CartelaDistribuida> cartelas,
        IEnumerable<int> numerosSorteados,
        Func<Cartela15, IEnumerable<int>, IReadOnlyList<EtapaPremiacaoTradicional>> avaliar,
        ISet<EtapaPremiacaoTradicional>? etapasEncerradas)
    {
        ArgumentNullException.ThrowIfNull(cartelas);
        ArgumentNullException.ThrowIfNull(numerosSorteados);

        var listaCartelas = cartelas.ToArray();
        if (listaCartelas.Select(x => x.Id).Distinct().Count() != listaCartelas.Length)
            throw new ArgumentException("A apuração recebeu identificadores de cartela duplicados.", nameof(cartelas));

        var sorteados = numerosSorteados.ToHashSet();
        if (sorteados.Any(numero => numero is < 1 or > 90))
            throw new ArgumentOutOfRangeException(nameof(numerosSorteados));

        var ganhadores = new List<GanhadorEtapa>();
        foreach (var cartela in listaCartelas)
        {
            var etapas = avaliar(cartela.Cartela, sorteados);
            foreach (var etapa in etapas)
            {
                if (etapasEncerradas?.Contains(etapa) == true)
                    continue;
                ganhadores.Add(new GanhadorEtapa(
                    cartela.Id, cartela.RodadaId, cartela.UsuarioSub, etapa));
            }
        }

        return ganhadores
            .OrderBy(x => x.Etapa)
            .ThenBy(x => x.CartelaId)
            .ToArray();
    }
}
