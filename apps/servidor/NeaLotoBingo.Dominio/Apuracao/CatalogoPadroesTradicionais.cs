namespace NeaLotoBingo.Dominio.Apuracao;

/// <summary>
/// Catálogo tradicional do bingo de 90 bolas. As linhas são os três grupos
/// de cinco posições da visão compacta 3x5 da mesma cartela 3x9.
/// </summary>
public static class CatalogoPadroesTradicionais
{
    private static readonly PadraoVencedor[] UmaLinha =
    [
        new("LINHA_1", [0, 1, 2, 3, 4]),
        new("LINHA_2", [5, 6, 7, 8, 9]),
        new("LINHA_3", [10, 11, 12, 13, 14])
    ];

    private static readonly PadraoVencedor[] DuasLinhas =
    [
        new("DUAS_LINHAS_1_2", [0, 1, 2, 3, 4, 5, 6, 7, 8, 9]),
        new("DUAS_LINHAS_1_3", [0, 1, 2, 3, 4, 10, 11, 12, 13, 14]),
        new("DUAS_LINHAS_2_3", [5, 6, 7, 8, 9, 10, 11, 12, 13, 14])
    ];

    private static readonly PadraoVencedor[] CartelaCheia =
    [
        new("CARTELA_CHEIA", Enumerable.Range(0, 15))
    ];

    public static IReadOnlyList<PadraoVencedor> Obter(EtapaPremiacaoTradicional etapa) =>
        etapa switch
        {
            EtapaPremiacaoTradicional.UmaLinha => Array.AsReadOnly(UmaLinha),
            EtapaPremiacaoTradicional.DuasLinhas => Array.AsReadOnly(DuasLinhas),
            EtapaPremiacaoTradicional.CartelaCheia => Array.AsReadOnly(CartelaCheia),
            _ => throw new ArgumentOutOfRangeException(nameof(etapa))
        };
}
