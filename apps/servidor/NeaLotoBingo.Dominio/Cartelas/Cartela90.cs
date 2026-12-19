namespace NeaLotoBingo.Dominio.Cartelas;

/// <summary>
/// Cartela lógica tradicional de LOTO 90: matriz 3x9 com 15 números,
/// cinco ocupados por linha e faixas numéricas por coluna.
/// </summary>
public sealed class Cartela90
{
    public const int QuantidadeLinhas = 3;
    public const int QuantidadeColunas = 9;
    public const int QuantidadeNumeros = 15;

    private readonly PosicaoCartela90[] _posicoes;
    private readonly IReadOnlyList<IReadOnlyList<int?>> _matriz;
    private readonly Cartela15 _compacta;

    public Cartela90(IEnumerable<PosicaoCartela90> posicoes)
    {
        ArgumentNullException.ThrowIfNull(posicoes);
        _posicoes = posicoes.OrderBy(x => x.Linha).ThenBy(x => x.Coluna).ToArray();

        if (_posicoes.Length != QuantidadeNumeros)
            throw new ArgumentException("A cartela 3x9 deve possuir exatamente 15 números.", nameof(posicoes));
        if (_posicoes.Any(x => x.Linha is < 0 or >= QuantidadeLinhas))
            throw new ArgumentOutOfRangeException(nameof(posicoes), "Linha fora do intervalo 0..2.");
        if (_posicoes.Any(x => x.Coluna is < 0 or >= QuantidadeColunas))
            throw new ArgumentOutOfRangeException(nameof(posicoes), "Coluna fora do intervalo 0..8.");
        if (_posicoes.Any(x => x.Numero is < 1 or > 90))
            throw new ArgumentOutOfRangeException(nameof(posicoes), "Número fora do intervalo 1..90.");
        if (_posicoes.Select(x => (x.Linha, x.Coluna)).Distinct().Count() != QuantidadeNumeros)
            throw new ArgumentException("A matriz não pode repetir posições.", nameof(posicoes));
        if (_posicoes.Select(x => x.Numero).Distinct().Count() != QuantidadeNumeros)
            throw new ArgumentException("A cartela não pode repetir números.", nameof(posicoes));

        for (var linha = 0; linha < QuantidadeLinhas; linha++)
        {
            if (_posicoes.Count(x => x.Linha == linha) != 5)
                throw new ArgumentException("Cada linha deve possuir exatamente cinco números.", nameof(posicoes));
        }

        for (var coluna = 0; coluna < QuantidadeColunas; coluna++)
        {
            var faixa = ObterFaixaColuna(coluna);
            var daColuna = _posicoes.Where(x => x.Coluna == coluna).OrderBy(x => x.Linha).ToArray();
            if (daColuna.Length is < 1 or > 3)
                throw new ArgumentException("Cada coluna deve possuir de um a três números.", nameof(posicoes));
            if (daColuna.Any(x => x.Numero < faixa.Inicio || x.Numero > faixa.Fim))
                throw new ArgumentException("Número incompatível com a faixa da coluna.", nameof(posicoes));
            if (!daColuna.Select(x => x.Numero).SequenceEqual(daColuna.Select(x => x.Numero).Order()))
                throw new ArgumentException("Os números de cada coluna devem crescer de cima para baixo.", nameof(posicoes));
        }

        var linhas = Enumerable.Range(0, QuantidadeLinhas)
            .Select(linha => (IReadOnlyList<int?>)Array.AsReadOnly(
                Enumerable.Range(0, QuantidadeColunas)
                    .Select(coluna => _posicoes.FirstOrDefault(x => x.Linha == linha && x.Coluna == coluna)?.Numero)
                    .ToArray()))
            .ToArray();
        _matriz = Array.AsReadOnly(linhas);

        _compacta = new Cartela15(
            _posicoes.OrderBy(x => x.Linha).ThenBy(x => x.Coluna).Select(x => x.Numero));
    }

    public IReadOnlyList<PosicaoCartela90> Posicoes => Array.AsReadOnly(_posicoes);
    public IReadOnlyList<IReadOnlyList<int?>> Matriz3x9 => _matriz;
    public Cartela15 Compacta3x5 => _compacta;

    public static (int Inicio, int Fim) ObterFaixaColuna(int coluna)
    {
        if (coluna is < 0 or >= QuantidadeColunas)
            throw new ArgumentOutOfRangeException(nameof(coluna));
        return coluna switch
        {
            0 => (1, 9),
            8 => (80, 90),
            _ => (coluna * 10, coluna * 10 + 9)
        };
    }
}
