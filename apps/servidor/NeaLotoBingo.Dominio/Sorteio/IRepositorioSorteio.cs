namespace NeaLotoBingo.Dominio.Sorteio;

/// <summary>
/// Porta atômica de persistência. A implementação PostgreSQL deve serializar por rodada,
/// validar o estado e a unicidade, resolver idempotência e inserir o evento na mesma transação.
/// </summary>
public interface IRepositorioSorteio
{
    /// <summary>
    /// Reserva e persiste a próxima bola. Deve bloquear/serializar a rodada, retornar o evento
    /// previamente persistido quando a chave idempotente já tiver sido processada e rejeitar
    /// rodadas encerradas ou com 90 bolas. A constraint UNIQUE(rodada_id, numero) é obrigatória.
    /// </summary>
    Task<EventoBolaSorteada> PersistirProximaBolaAsync(
        Guid rodadaId,
        int numeroCandidato,
        string chaveIdempotencia,
        DateTimeOffset ocorridoEmUtc,
        CancellationToken cancellationToken);
}
