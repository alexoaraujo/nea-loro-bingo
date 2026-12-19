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

        var quantidade = await _repositorio.ObterQuantidadeBolasAsync(rodadaId, cancellationToken);
        if (quantidade is < 0 or >= Loto90.QuantidadeBolas)
            throw new InvalidOperationException("A rodada já atingiu o limite de 90 bolas ou possui estado inválido.");

        // Tentativas limitadas: a constraint UNIQUE(rodada_id, numero) é a última defesa
        // contra concorrência entre instâncias diferentes do servidor.
        for (var tentativa = 0; tentativa < Loto90.QuantidadeBolas; tentativa++)
        {
            var sequencia = Loto90.CriarSequencia();
            var numero = sequencia[0];

            if (await _repositorio.NumeroJaSorteadoAsync(rodadaId, numero, cancellationToken))
                continue;

            var evento = new EventoBolaSorteada(
                Guid.NewGuid(),
                rodadaId,
                quantidade + 1,
                numero,
                DateTimeOffset.UtcNow);

            // A implementação concreta deve tratar colisões/idempotência e serializar
            // por rodada. Falha de persistência impede o retorno/publicação do evento.
            await _repositorio.PersistirBolaAsync(evento, chaveIdempotencia, cancellationToken);
            return evento;
        }

        throw new InvalidOperationException("Não foi possível reservar uma bola ainda não sorteada.");
    }
}
