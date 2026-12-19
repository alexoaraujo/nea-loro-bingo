using System.Security.Cryptography;
using Npgsql;
using NpgsqlTypes;

namespace NeaLotoBingo.Persistencia.PostgreSQL;

public sealed record RodadaSalaResumo(Guid Id, string Estado, DateTimeOffset CriadaEmUtc);

public sealed record SalaResumo(
    Guid Id,
    string Codigo,
    string Nome,
    string? Descricao,
    string TipoAcesso,
    string Estado,
    short CapacidadeJogadores,
    DateTimeOffset CriadaEmUtc);

public sealed class RepositorioSalasPostgreSQL(NpgsqlDataSource fonteDados)
{
    public async Task<SalaResumo> CriarAsync(
        string nome,
        string? descricao,
        string tipoAcesso,
        short capacidadeJogadores,
        string criadaPorSub,
        DateTimeOffset agoraUtc,
        CancellationToken cancelamento = default)
    {
        if (string.IsNullOrWhiteSpace(nome) || nome.Trim().Length > 100)
            throw new ArgumentException("O nome da sala deve conter de 1 a 100 caracteres.", nameof(nome));
        if (descricao is { Length: > 500 })
            throw new ArgumentOutOfRangeException(nameof(descricao), "A descrição deve ter até 500 caracteres.");
        if (tipoAcesso is not ("PUBLICA" or "PRIVADA"))
            throw new ArgumentException("Tipo de acesso inválido.", nameof(tipoAcesso));
        if (capacidadeJogadores is < 1 or > 500)
            throw new ArgumentOutOfRangeException(nameof(capacidadeJogadores));
        if (string.IsNullOrWhiteSpace(criadaPorSub))
            throw new ArgumentException("Identificador do criador obrigatório.", nameof(criadaPorSub));

        var id = Guid.NewGuid();
        var codigo = GerarCodigo();
        var sala = new SalaResumo(
            id, codigo, nome.Trim(), string.IsNullOrWhiteSpace(descricao) ? null : descricao.Trim(),
            tipoAcesso, "ATIVA", capacidadeJogadores, agoraUtc);

        await using var conexao = await fonteDados.OpenConnectionAsync(cancelamento);
        await using var comando = new NpgsqlCommand(
            """
            INSERT INTO salas
                (id, codigo, nome, descricao, tipo_acesso, estado,
                 capacidade_jogadores, criada_por_sub, criada_em_utc, atualizada_em_utc)
            VALUES
                (@id, @codigo, @nome, @descricao, @tipo_acesso, 'ATIVA',
                 @capacidade, @criador, @agora, @agora)
            """, conexao);
        comando.Parameters.AddWithValue("id", NpgsqlDbType.Uuid, sala.Id);
        comando.Parameters.AddWithValue("codigo", NpgsqlDbType.Varchar, sala.Codigo);
        comando.Parameters.AddWithValue("nome", NpgsqlDbType.Varchar, sala.Nome);
        comando.Parameters.AddWithValue("descricao", NpgsqlDbType.Varchar, (object?)sala.Descricao ?? DBNull.Value);
        comando.Parameters.AddWithValue("tipo_acesso", NpgsqlDbType.Varchar, sala.TipoAcesso);
        comando.Parameters.AddWithValue("capacidade", NpgsqlDbType.Smallint, sala.CapacidadeJogadores);
        comando.Parameters.AddWithValue("criador", NpgsqlDbType.Varchar, criadaPorSub.Trim());
        comando.Parameters.AddWithValue("agora", NpgsqlDbType.TimestampTz, agoraUtc);
        await comando.ExecuteNonQueryAsync(cancelamento);
        return sala;
    }

    public async Task<IReadOnlyList<SalaResumo>> ListarAsync(
        bool incluirPrivadas,
        bool incluirInativas,
        CancellationToken cancelamento = default)
    {
        await using var conexao = await fonteDados.OpenConnectionAsync(cancelamento);
        await using var comando = new NpgsqlCommand(
            """
            SELECT id, codigo, nome, descricao, tipo_acesso, estado,
                   capacidade_jogadores, criada_em_utc
              FROM salas
             WHERE (@incluir_inativas OR estado = 'ATIVA')
               AND (@incluir_privadas OR tipo_acesso = 'PUBLICA')
             ORDER BY nome, criada_em_utc DESC
            """, conexao);
        comando.Parameters.AddWithValue("incluir_privadas", incluirPrivadas);
        comando.Parameters.AddWithValue("incluir_inativas", incluirInativas);

        var salas = new List<SalaResumo>();
        await using var leitor = await comando.ExecuteReaderAsync(cancelamento);
        while (await leitor.ReadAsync(cancelamento))
        {
            salas.Add(new SalaResumo(
                leitor.GetGuid(0),
                leitor.GetString(1),
                leitor.GetString(2),
                leitor.IsDBNull(3) ? null : leitor.GetString(3),
                leitor.GetString(4),
                leitor.GetString(5),
                leitor.GetInt16(6),
                leitor.GetFieldValue<DateTimeOffset>(7)));
        }
        return salas;
    }


    public async Task<IReadOnlyList<RodadaSalaResumo>> ListarRodadasAsync(
        Guid salaId,
        bool incluirPrivadas,
        CancellationToken cancelamento = default)
    {
        if (salaId == Guid.Empty)
            throw new ArgumentException("Identificador da sala inválido.", nameof(salaId));

        await using var conexao = await fonteDados.OpenConnectionAsync(cancelamento);
        await using var comando = new NpgsqlCommand(
            """
            SELECT r.id, r.estado, r.criada_em_utc
              FROM rodadas r
              JOIN salas s ON s.id = r.sala_id
             WHERE r.sala_id = @sala_id
               AND s.estado = 'ATIVA'
               AND (@incluir_privadas OR s.tipo_acesso = 'PUBLICA')
             ORDER BY r.criada_em_utc DESC
            """, conexao);
        comando.Parameters.AddWithValue("sala_id", salaId);
        comando.Parameters.AddWithValue("incluir_privadas", incluirPrivadas);

        var rodadas = new List<RodadaSalaResumo>();
        await using var leitor = await comando.ExecuteReaderAsync(cancelamento);
        while (await leitor.ReadAsync(cancelamento))
        {
            rodadas.Add(new RodadaSalaResumo(
                leitor.GetGuid(0), leitor.GetString(1),
                leitor.GetFieldValue<DateTimeOffset>(2)));
        }
        return rodadas;
    }

    private static string GerarCodigo()
    {
        const string caracteres = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        return string.Concat(Enumerable.Range(0, 8)
            .Select(_ => caracteres[RandomNumberGenerator.GetInt32(caracteres.Length)]));
    }
}
