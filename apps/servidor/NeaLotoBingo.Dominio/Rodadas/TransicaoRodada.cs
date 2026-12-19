namespace NeaLotoBingo.Dominio.Rodadas;

/// <summary>Resultado imutável de uma transição válida da rodada.</summary>
public sealed record TransicaoRodada(
    Guid RodadaId,
    EstadoRodada EstadoAnterior,
    EstadoRodada EstadoAtual,
    DateTimeOffset OcorridaEmUtc,
    string Motivo);
