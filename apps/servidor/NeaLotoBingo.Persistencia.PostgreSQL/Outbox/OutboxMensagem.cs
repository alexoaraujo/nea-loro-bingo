namespace NeaLotoBingo.Persistencia.PostgreSQL.Outbox;

public sealed record OutboxMensagem(
    Guid Id,
    Guid AgregadoId,
    string TipoEvento,
    string ConteudoJson,
    DateTimeOffset CriadaEmUtc,
    int Tentativas);
