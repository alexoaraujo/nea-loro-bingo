namespace NeaLotoBingo.Dominio.Sorteio;

/// <summary>
/// Porta de persistência. A implementação PostgreSQL deve executar leitura do estado,
/// validação de unicidade e inserção do evento na mesma transação/lock da rodada.
/// </summary>
public interface IRepositorioSorteio
{
    Task<int> ObterQuantidadeBolasAsync(Guid rodadaId, CancellationToken cancellationToken);
    Task<bool> NumeroJaSorteadoAsync(Guid rodadaId, int numero, CancellationToken cancellationToken);
    Task PersistirBolaAsync(EventoBolaSorteada evento, string chaveIdempotencia, CancellationToken cancellationToken);
}
