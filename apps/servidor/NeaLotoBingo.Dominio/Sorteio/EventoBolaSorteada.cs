namespace NeaLotoBingo.Dominio.Sorteio;

/// <summary>Evento imutável retornado somente depois da persistência durável.</summary>
public sealed record EventoBolaSorteada(
    Guid EventoId,
    Guid RodadaId,
    int Sequencia,
    int Numero,
    DateTimeOffset OcorridoEmUtc);
