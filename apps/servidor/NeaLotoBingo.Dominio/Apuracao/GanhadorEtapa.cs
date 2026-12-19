namespace NeaLotoBingo.Dominio.Apuracao;

/// <summary>Resultado de validação de uma cartela em uma etapa de premiação.</summary>
public sealed record GanhadorEtapa(
    Guid CartelaId,
    Guid RodadaId,
    string UsuarioSub,
    EtapaPremiacaoTradicional Etapa);
