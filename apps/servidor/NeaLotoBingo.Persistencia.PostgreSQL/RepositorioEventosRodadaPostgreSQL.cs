using Npgsql;

namespace NeaLotoBingo.Persistencia.PostgreSQL;

public sealed record EventoRodadaConsulta(
    Guid EventoId,
    Guid RodadaId,
    int Sequencia,
    string TipoEvento,
    string? EstadoAnterior,
    string EstadoNovo,
    string Motivo,
    string AtorReferencia,
    DateTimeOffset OcorridoEmUtc,
    int? NumeroBola,
    int? SequenciaBola);

public sealed class RepositorioEventosRodadaPostgreSQL(NpgsqlDataSource fonteDados)
{
    private readonly NpgsqlDataSource _fonteDados =
        fonteDados ?? throw new ArgumentNullException(nameof(fonteDados));

    public async Task<IReadOnlyList<EventoRodadaConsulta>> ObterAposAsync(
        Guid rodadaId, int aposSequencia, int limite,
        CancellationToken cancellationToken)
    {
        if (rodadaId == Guid.Empty)
            throw new ArgumentException("Identificador da rodada inválido.", nameof(rodadaId));
        if (aposSequencia < 0)
            throw new ArgumentOutOfRangeException(nameof(aposSequencia));
        if (limite is < 1 or > 200)
            throw new ArgumentOutOfRangeException(nameof(limite), "O limite deve ficar entre 1 e 200.");

        await using var conexao = await _fonteDados.OpenConnectionAsync(cancellationToken);
        await using var comando = new NpgsqlCommand("""
            SELECT e.id, e.rodada_id, e.sequencia, e.tipo_evento,
                   e.estado_anterior, e.estado_novo, e.motivo,
                   e.ator_referencia, e.ocorrido_em_utc,
                   b.numero, b.sequencia
            FROM eventos_rodada e
            LEFT JOIN bolas_sorteadas b ON b.id = e.id
            WHERE e.rodada_id = @rodada
              AND e.sequencia > @apos
            ORDER BY e.sequencia
            LIMIT @limite
            """, conexao);
        comando.Parameters.AddWithValue("rodada", rodadaId);
        comando.Parameters.AddWithValue("apos", aposSequencia);
        comando.Parameters.AddWithValue("limite", limite);

        var eventos = new List<EventoRodadaConsulta>();
        await using var leitor = await comando.ExecuteReaderAsync(cancellationToken);
        while (await leitor.ReadAsync(cancellationToken))
        {
            eventos.Add(new EventoRodadaConsulta(
                leitor.GetGuid(0),
                leitor.GetGuid(1),
                leitor.GetInt32(2),
                leitor.GetString(3),
                leitor.IsDBNull(4) ? null : leitor.GetString(4),
                leitor.GetString(5),
                leitor.GetString(6),
                leitor.GetString(7),
                leitor.GetFieldValue<DateTimeOffset>(8),
                leitor.IsDBNull(9) ? null : leitor.GetInt32(9),
                leitor.IsDBNull(10) ? null : leitor.GetInt32(10)));
        }

        return eventos;
    }
}
