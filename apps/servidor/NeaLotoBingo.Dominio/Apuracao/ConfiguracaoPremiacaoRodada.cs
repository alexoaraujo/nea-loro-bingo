namespace NeaLotoBingo.Dominio.Apuracao;

/// <summary>
/// Fotografia imutável das modalidades de premiação definida antes do início
/// de uma rodada. Linha, Bingo principal e Acumulado são sempre padrão.
/// </summary>
public sealed class ConfiguracaoPremiacaoRodada
{
    private readonly EtapaPremiacaoTradicional[] _etapasNormaisHabilitadas;

    public ConfiguracaoPremiacaoRodada(
        bool quadraHabilitada = false,
        bool duplaLinhaHabilitada = false,
        bool bingoConsolacaoHabilitado = false,
        int limiteAcumuladoEmBolas = 40)
    {
        if (limiteAcumuladoEmBolas is < 1 or > 90)
            throw new ArgumentOutOfRangeException(nameof(limiteAcumuladoEmBolas),
                "O limite do Acumulado deve estar entre 1 e 90 bolas.");

        QuadraHabilitada = quadraHabilitada;
        DuplaLinhaHabilitada = duplaLinhaHabilitada;
        BingoConsolacaoHabilitado = bingoConsolacaoHabilitado;
        LimiteAcumuladoEmBolas = limiteAcumuladoEmBolas;

        var etapas = new List<EtapaPremiacaoTradicional>
        {
            EtapaPremiacaoTradicional.UmaLinha,
            EtapaPremiacaoTradicional.CartelaCheia
        };

        if (quadraHabilitada)
            etapas.Add(EtapaPremiacaoTradicional.Quadra);
        if (duplaLinhaHabilitada)
            etapas.Add(EtapaPremiacaoTradicional.DuasLinhas);

        _etapasNormaisHabilitadas = etapas.ToArray();
    }

    public static ConfiguracaoPremiacaoRodada Padrao { get; } = new();

    public bool QuadraHabilitada { get; }
    public bool DuplaLinhaHabilitada { get; }
    public bool BingoConsolacaoHabilitado { get; }

    /// <summary>O acumulado integra toda rodada; a elegibilidade depende do Bingo principal.</summary>
    public bool AcumuladoHabilitado => true;

    /// <summary>Limite configurado por rodada, com referência padrão de 40 bolas.</summary>
    public int LimiteAcumuladoEmBolas { get; }

    /// <summary>
    /// Etapas apuradas no fluxo normal. Consolação é temporalmente posterior
    /// ao Bingo principal e deve ser conduzida pelo fluxo próprio.
    /// </summary>
    public IReadOnlyList<EtapaPremiacaoTradicional> EtapasNormaisHabilitadas =>
        Array.AsReadOnly(_etapasNormaisHabilitadas);
}
