namespace NeaLotoBingo.Dominio.Cartelas;

/// <summary>
/// Cartela provisória de 15 números distintos, organizados em três grupos de cinco.
/// A distribuição numérica é uma política inicial configurável, ainda sujeita à homologação.
/// </summary>
public sealed class Cartela15
{
    public const int QuantidadePosicoes = 15;
    public const int QuantidadeGrupos = 3;
    public const int PosicoesPorGrupo = 5;

    private readonly int[] _numeros;

    public Cartela15(IEnumerable<int> numeros)
    {
        ArgumentNullException.ThrowIfNull(numeros);
        _numeros = numeros.ToArray();

        if (_numeros.Length != QuantidadePosicoes)
            throw new ArgumentException("A cartela deve possuir exatamente 15 números.", nameof(numeros));
        if (_numeros.Any(n => n is < 1 or > 90))
            throw new ArgumentOutOfRangeException(nameof(numeros), "Todos os números devem estar entre 1 e 90.");
        if (_numeros.Distinct().Count() != QuantidadePosicoes)
            throw new ArgumentException("A cartela não pode repetir números.", nameof(numeros));
    }

    public IReadOnlyList<int> Numeros => Array.AsReadOnly(_numeros);

    public IReadOnlyList<int> ObterGrupo(int indiceGrupo)
    {
        if (indiceGrupo is < 0 or >= QuantidadeGrupos)
            throw new ArgumentOutOfRangeException(nameof(indiceGrupo));
        return Array.AsReadOnly(_numeros.Skip(indiceGrupo * PosicoesPorGrupo).Take(PosicoesPorGrupo).ToArray());
    }
}
