using Npgsql;
using NpgsqlTypes;

namespace NeaLotoBingo.Persistencia.PostgreSQL;

public sealed record SolicitacaoMarcacaoManual(
    Guid Id,
    Guid RodadaId,
    Guid CartelaId,
    int Numero,
    string Resultado,
    string Motivo,
    Guid? BolaId,
    short? SequenciaBola,
    string ChaveIdempotencia,
    DateTimeOffset CriadaEmUtc);

public sealed record MarcacaoManualAuditoria(
    Guid Id, Guid CartelaId, string UsuarioSub, short Numero, string Resultado,
    string Motivo, Guid? BolaId, short? SequenciaBola, DateTimeOffset CriadaEmUtc);

public sealed class RepositorioMarcacoesManuaisPostgreSQL(NpgsqlDataSource fonteDados)
{
    public async Task<SolicitacaoMarcacaoManual> SolicitarAsync(
        Guid rodadaId,
        Guid cartelaId,
        string usuarioSub,
        int numero,
        string chaveIdempotencia,
        DateTimeOffset agoraUtc,
        CancellationToken cancelamento = default)
    {
        if (rodadaId == Guid.Empty || cartelaId == Guid.Empty)
            throw new ArgumentException("Identificador da rodada ou cartela inválido.");
        if (string.IsNullOrWhiteSpace(usuarioSub) || usuarioSub.Length > 160)
            throw new ArgumentException("Identificador de jogador inválido.", nameof(usuarioSub));
        if (numero is < 1 or > 90)
            throw new ArgumentOutOfRangeException(nameof(numero));
        if (string.IsNullOrWhiteSpace(chaveIdempotencia) || chaveIdempotencia.Length > 80)
            throw new ArgumentException("Chave de idempotência inválida.", nameof(chaveIdempotencia));

        await using var conexao = await fonteDados.OpenConnectionAsync(cancelamento);
        await using var transacao = await conexao.BeginTransactionAsync(cancelamento);

        await using (var bloquearRodada = new NpgsqlCommand(
            "SELECT id FROM rodadas WHERE id = @rodada FOR UPDATE", conexao, transacao))
        {
            bloquearRodada.Parameters.AddWithValue("rodada", rodadaId);
            if (await bloquearRodada.ExecuteScalarAsync(cancelamento) is null)
                throw new KeyNotFoundException("Rodada não encontrada.");
        }

        var existente = await ObterPorChaveAsync(
            conexao, transacao, rodadaId, usuarioSub, chaveIdempotencia, cancelamento);
        if (existente is not null)
        {
            await transacao.CommitAsync(cancelamento);
            return existente;
        }

        await using (var verificarPropriedade = new NpgsqlCommand(
            """
            SELECT EXISTS (
                SELECT 1
                  FROM cartelas c
                  JOIN participantes_rodada p
                    ON p.rodada_id = c.rodada_id
                   AND p.usuario_sub = c.usuario_sub
                   AND p.revogado_em_utc IS NULL
                 WHERE c.rodada_id = @rodada
                   AND c.id = @cartela
                   AND c.usuario_sub = @usuario
                   AND c.estado = 'ATIVA'
            )
            """, conexao, transacao))
        {
            verificarPropriedade.Parameters.AddWithValue("rodada", rodadaId);
            verificarPropriedade.Parameters.AddWithValue("cartela", cartelaId);
            verificarPropriedade.Parameters.AddWithValue("usuario", usuarioSub);
            if (!(bool)(await verificarPropriedade.ExecuteScalarAsync(cancelamento) ?? false))
                throw new UnauthorizedAccessException("A cartela não pertence ao jogador ativo nesta rodada.");
        }

        var pertenceCartela = await ExisteNumeroNaCartelaAsync(
            conexao, transacao, cartelaId, numero, cancelamento);
        Guid? bolaId = null;
        short? sequenciaBola = null;
        if (pertenceCartela)
        {
            await using var localizarBola = new NpgsqlCommand(
                """
                SELECT id, sequencia
                  FROM bolas_sorteadas
                 WHERE rodada_id = @rodada
                   AND numero = @numero
                """, conexao, transacao);
            localizarBola.Parameters.AddWithValue("rodada", rodadaId);
            localizarBola.Parameters.AddWithValue("numero", checked((short)numero));
            await using var leitor = await localizarBola.ExecuteReaderAsync(cancelamento);
            if (await leitor.ReadAsync(cancelamento))
            {
                bolaId = leitor.GetGuid(0);
                sequenciaBola = leitor.GetInt16(1);
            }
        }

        var resultado = !pertenceCartela
            ? "REJEITADA"
            : bolaId.HasValue ? "ACEITA" : "REJEITADA";
        var motivo = !pertenceCartela
            ? "NUMERO_FORA_CARTELA"
            : bolaId.HasValue ? "NUMERO_JA_SORTEADO" : "NUMERO_AINDA_NAO_SORTEADO";

        var solicitacao = new SolicitacaoMarcacaoManual(
            Guid.NewGuid(), rodadaId, cartelaId, numero, resultado, motivo,
            bolaId, sequenciaBola, chaveIdempotencia, agoraUtc);

        await using (var inserir = new NpgsqlCommand(
            """
            INSERT INTO solicitacoes_marcacao_manual
                (id, rodada_id, cartela_id, usuario_sub, numero, resultado,
                 motivo, bola_id, sequencia_bola, chave_idempotencia, criada_em_utc)
            VALUES
                (@id, @rodada, @cartela, @usuario, @numero, @resultado,
                 @motivo, @bola, @sequencia_bola, @chave, @criada)
            """, conexao, transacao))
        {
            inserir.Parameters.AddWithValue("id", solicitacao.Id);
            inserir.Parameters.AddWithValue("rodada", rodadaId);
            inserir.Parameters.AddWithValue("cartela", cartelaId);
            inserir.Parameters.AddWithValue("usuario", usuarioSub);
            inserir.Parameters.AddWithValue("numero", checked((short)numero));
            inserir.Parameters.AddWithValue("resultado", resultado);
            inserir.Parameters.AddWithValue("motivo", motivo);
            inserir.Parameters.Add("bola", NpgsqlDbType.Uuid).Value = (object?)bolaId ?? DBNull.Value;
            inserir.Parameters.Add("sequencia_bola", NpgsqlDbType.Smallint).Value =
                (object?)sequenciaBola ?? DBNull.Value;
            inserir.Parameters.AddWithValue("chave", chaveIdempotencia);
            inserir.Parameters.AddWithValue("criada", agoraUtc);
            await inserir.ExecuteNonQueryAsync(cancelamento);
        }

        await transacao.CommitAsync(cancelamento);
        return solicitacao;
    }


    public async Task<IReadOnlyList<MarcacaoManualAuditoria>> ListarAuditoriaAsync(
        Guid rodadaId,
        int limite = 200,
        CancellationToken cancelamento = default)
    {
        if (rodadaId == Guid.Empty)
            throw new ArgumentException("Identificador da rodada inválido.", nameof(rodadaId));
        if (limite is < 1 or > 500)
            throw new ArgumentOutOfRangeException(nameof(limite));

        await using var conexao = await fonteDados.OpenConnectionAsync(cancelamento);
        await using var comando = new NpgsqlCommand(
            """
            SELECT id, cartela_id, usuario_sub, numero, resultado, motivo,
                   bola_id, sequencia_bola, criada_em_utc
              FROM solicitacoes_marcacao_manual
             WHERE rodada_id = @rodada
             ORDER BY criada_em_utc DESC, id
             LIMIT @limite
            """, conexao);
        comando.Parameters.AddWithValue("rodada", rodadaId);
        comando.Parameters.AddWithValue("limite", limite);

        var registros = new List<MarcacaoManualAuditoria>();
        await using var leitor = await comando.ExecuteReaderAsync(cancelamento);
        while (await leitor.ReadAsync(cancelamento))
        {
            registros.Add(new MarcacaoManualAuditoria(
                leitor.GetGuid(0), leitor.GetGuid(1), leitor.GetString(2),
                leitor.GetInt16(3), leitor.GetString(4), leitor.GetString(5),
                leitor.IsDBNull(6) ? null : leitor.GetGuid(6),
                leitor.IsDBNull(7) ? null : leitor.GetInt16(7),
                leitor.GetFieldValue<DateTimeOffset>(8)));
        }
        return registros;
    }

    private static async Task<SolicitacaoMarcacaoManual?> ObterPorChaveAsync(
        NpgsqlConnection conexao,
        NpgsqlTransaction transacao,
        Guid rodadaId,
        string usuarioSub,
        string chave,
        CancellationToken cancelamento)
    {
        await using var comando = new NpgsqlCommand(
            """
            SELECT id, cartela_id, numero, resultado, motivo, bola_id,
                   sequencia_bola, criada_em_utc
              FROM solicitacoes_marcacao_manual
             WHERE rodada_id = @rodada
               AND usuario_sub = @usuario
               AND chave_idempotencia = @chave
            """, conexao, transacao);
        comando.Parameters.AddWithValue("rodada", rodadaId);
        comando.Parameters.AddWithValue("usuario", usuarioSub);
        comando.Parameters.AddWithValue("chave", chave);
        await using var leitor = await comando.ExecuteReaderAsync(cancelamento);
        if (!await leitor.ReadAsync(cancelamento))
            return null;

        return new SolicitacaoMarcacaoManual(
            leitor.GetGuid(0), rodadaId, leitor.GetGuid(1), leitor.GetInt16(2),
            leitor.GetString(3), leitor.GetString(4),
            leitor.IsDBNull(5) ? null : leitor.GetGuid(5),
            leitor.IsDBNull(6) ? null : leitor.GetInt16(6),
            chave, leitor.GetFieldValue<DateTimeOffset>(7));
    }

    private static async Task<bool> ExisteNumeroNaCartelaAsync(
        NpgsqlConnection conexao,
        NpgsqlTransaction transacao,
        Guid cartelaId,
        int numero,
        CancellationToken cancelamento)
    {
        await using var comando = new NpgsqlCommand(
            """
            SELECT EXISTS (
                SELECT 1 FROM cartela_numeros
                 WHERE cartela_id = @cartela AND numero = @numero
            )
            """, conexao, transacao);
        comando.Parameters.AddWithValue("cartela", cartelaId);
        comando.Parameters.AddWithValue("numero", checked((short)numero));
        return (bool)(await comando.ExecuteScalarAsync(cancelamento) ?? false);
    }
}
