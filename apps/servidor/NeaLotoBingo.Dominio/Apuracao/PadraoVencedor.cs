namespace NeaLotoBingo.Dominio.Apuracao;

/// <summary>Máscara de vitória configurada pelo produto; não embute regras presumidas de Linha ou Bingo.</summary>
public sealed class PadraoVencedor
{
    private readonly int[] _posicoes;

    public PadraoVencedor(string codigo, IEnumerable<int> posicoes)
    {
        if (string.IsNullOrWhiteSpace(codigo))
            throw new ArgumentException("O código do padrão é obrigatório.", nameof(codigo));
        ArgumentNullException.ThrowIfNull(posicoes);
        _posicoes = posicoes.Distinct().Order().ToArray();

        if (_posicoes.Length == 0 || _posicoes.Any(p => p is < 0 or >= 15))
            throw new ArgumentException("O padrão deve referenciar posições distintas entre 0 e 14.", nameof(posicoes));

        Codigo = codigo;
    }

    public string Codigo { get; }
    public IReadOnlyList<int> Posicoes => Array.AsReadOnly(_posicoes);
}
