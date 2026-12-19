namespace NeaLotoBingo.Dominio.Sorteio;

/// <summary>
/// Orquestra a persistência antes da publicação. O transporte SignalR deve publicar
/// o evento retornado somente após este método concluir com sucesso.
/// </summary>
public sealed class ServicoSorteio(IRepositorioSorteio repositorio)
{
    private readonly IRepositorioSorteio _repositorio =
        repositorio ?? throw new ArgumentNullException(nameof(repositorio));

    public async Task<EventoBolaSorteada> SortearProximaAsync(
        Guid rodadaId,
        string chaveIdempotencia,
        CancellationToken cancellationToken = default)
    {
        if (rodadaId == Guid.Empty)
            throw new ArgumentException("A rodada é obrigatória.", nameof(rodadaId));
        if (string.IsNullOrWhiteSpace(chaveIdempotencia))
            throw new ArgumentException("A chave de idempotência é obrigatória.", nameof(chaveIdempotencia));

        // A escolha é criptograficamente segura. A reserva/persistência é uma única
        // operação atômica no repositório, que serializa concorrência entre instâncias.
        // Em caso de colisão com número já usado, o repositório deve tentar novamente
        // internamente ou rejeitar com conflito recuperável, sem gravar evento parcial.
        var sequencia = Loto90.CriarSequencia();
        var numero = sequencia[0];

        return await _repositorio.PersistirProximaBolaAsync(
            rodadaId,
            numero,
            chaveIdempotencia,
            DateTimeOffset.UtcNow,
            cancellationToken);
    }
}
