using NeaLotoBingo.Dominio.Cartelas;

namespace NeaLotoBingo.Dominio.Apuracao;

/// <summary>
/// Identifica todos os cartões vencedores no mesmo corte de bolas.
/// Não escolhe um único vencedor quando há empate simultâneo.
/// </summary>
public static class ApuradorTradicional
{
    public static IReadOnlyList<GanhadorEtapa> Apurar(
        IEnumerable<CartelaDistribuida> cartelas,
        IEnumerable<int> numerosSorteados,
        ISet<EtapaPremiacaoTradicional>? etapasEncerradas = null)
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
            var etapas = AvaliadorPremiacaoTradicional.Avaliar(cartela.Cartela, sorteados);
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
