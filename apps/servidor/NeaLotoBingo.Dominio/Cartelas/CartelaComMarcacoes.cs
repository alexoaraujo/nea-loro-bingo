namespace NeaLotoBingo.Dominio.Cartelas;

/// <summary>
/// Visão calculada da cartela. As marcações são derivadas das bolas persistidas
/// e nunca aceitas como autoridade a partir do navegador.
/// </summary>
public sealed record CartelaComMarcacoes(
    CartelaDistribuida Distribuida,
    IReadOnlySet<int> NumerosMarcados)
{
    public IReadOnlyList<PosicaoCartela90> PosicoesMarcadas3x9 =>
        Distribuida.Matriz.Posicoes
            .Where(posicao => NumerosMarcados.Contains(posicao.Numero))
            .ToArray();

    public IReadOnlyList<int> PosicoesMarcadas =>
        Distribuida.Cartela.Numeros
            .Select((numero, indice) => (numero, indice))
            .Where(item => NumerosMarcados.Contains(item.numero))
            .Select(item => item.indice)
            .ToArray();

    public static CartelaComMarcacoes Criar(
        CartelaDistribuida distribuida,
        IEnumerable<int> numerosSorteados)
    {
        ArgumentNullException.ThrowIfNull(distribuida);
        ArgumentNullException.ThrowIfNull(numerosSorteados);
        var sorteados = numerosSorteados.ToHashSet();
        if (sorteados.Any(numero => numero is < 1 or > 90))
            throw new ArgumentOutOfRangeException(nameof(numerosSorteados));
        var marcados = distribuida.Cartela.Numeros.Where(sorteados.Contains).ToHashSet();
        return new CartelaComMarcacoes(distribuida, marcados);
    }
}
