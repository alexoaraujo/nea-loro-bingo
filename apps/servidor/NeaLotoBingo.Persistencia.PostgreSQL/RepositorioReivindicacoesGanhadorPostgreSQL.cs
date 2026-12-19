using Npgsql;
using NpgsqlTypes;

namespace NeaLotoBingo.Persistencia.PostgreSQL;

public sealed record ReivindicacaoGanhador(
    Guid Id,
    Guid RodadaId,
    Guid CartelaId,
    string EtapaCodigo,
    string Resultado,
    string Motivo,
    short? SequenciaBola,
    string ChaveIdempotencia,
    DateTimeOffset CriadaEmUtc);

public sealed record ReivindicacaoGanhadorAuditoria(
    Guid Id, Guid CartelaId, string UsuarioSub, string EtapaCodigo, string Resultado,
    string Motivo, short? SequenciaBola, DateTimeOffset CriadaEmUtc);

public sealed class RepositorioReivindicacoesGanhadorPostgreSQL(NpgsqlDataSource fonteDados)
{
    private static readonly HashSet<string> EtapasValidas =
        ["UMA_LINHA", "DUAS_LINHAS", "CARTELA_CHEIA"];

    public async Task<ReivindicacaoGanhador> SolicitarAsync(
        Guid rodadaId,
        Guid cartelaId,
        string usuarioSub,
        string etapaCodigo,
        string chaveIdempotencia,
        DateTimeOffset agoraUtc,
        CancellationToken cancelamento = default)
    {
        if (rodadaId == Guid.Empty || cartelaId == Guid.Empty)
            throw new ArgumentException("Identificador da rodada ou cartela inválido.");
        if (string.IsNullOrWhiteSpace(usuarioSub) || usuarioSub.Length > 160)
            throw new ArgumentException("Identificador de jogador inválido.", nameof(usuarioSub));
        if (!EtapasValidas.Contains(etapaCodigo))
            throw new ArgumentException("Etapa de premiação inválida.", nameof(etapaCodigo));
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

        short? sequenciaBola = null;
        await using (var localizarGanhador = new NpgsqlCommand(
            """
            SELECT sequencia_bola
              FROM ganhadores
             WHERE rodada_id = @rodada
               AND cartela_id = @cartela
               AND usuario_sub = @usuario
               AND etapa_codigo = @etapa
            """, conexao, transacao))
        {
            localizarGanhador.Parameters.AddWithValue("rodada", rodadaId);
            localizarGanhador.Parameters.AddWithValue("cartela", cartelaId);
            localizarGanhador.Parameters.AddWithValue("usuario", usuarioSub);
            localizarGanhador.Parameters.AddWithValue("etapa", etapaCodigo);
            var valor = await localizarGanhador.ExecuteScalarAsync(cancelamento);
            if (valor is not null && valor is not DBNull)
                sequenciaBola = Convert.ToInt16(valor);
        }

        var resultado = sequenciaBola.HasValue ? "CONFIRMADA" : "REJEITADA";
        var motivo = sequenciaBola.HasValue
            ? "GANHADOR_VALIDADO_AUTOMATICAMENTE"
            : await ObterMotivoRejeicaoAsync(
                conexao, transacao, rodadaId, etapaCodigo, cancelamento);

        var reivindicacao = new ReivindicacaoGanhador(
            Guid.NewGuid(), rodadaId, cartelaId, etapaCodigo, resultado,
            motivo, sequenciaBola, chaveIdempotencia, agoraUtc);

        await using (var inserir = new NpgsqlCommand(
            """
            INSERT INTO reivindicacoes_ganhador
                (id, rodada_id, cartela_id, usuario_sub, etapa_codigo, resultado,
                 motivo, sequencia_bola, chave_idempotencia, criada_em_utc)
            VALUES
                (@id, @rodada, @cartela, @usuario, @etapa, @resultado,
                 @motivo, @sequencia, @chave, @criada)
            """, conexao, transacao))
        {
            inserir.Parameters.AddWithValue("id", reivindicacao.Id);
            inserir.Parameters.AddWithValue("rodada", rodadaId);
            inserir.Parameters.AddWithValue("cartela", cartelaId);
            inserir.Parameters.AddWithValue("usuario", usuarioSub);
            inserir.Parameters.AddWithValue("etapa", etapaCodigo);
            inserir.Parameters.AddWithValue("resultado", resultado);
            inserir.Parameters.AddWithValue("motivo", motivo);
            inserir.Parameters.Add("sequencia", NpgsqlDbType.Smallint).Value =
                (object?)sequenciaBola ?? DBNull.Value;
            inserir.Parameters.AddWithValue("chave", chaveIdempotencia);
            inserir.Parameters.AddWithValue("criada", agoraUtc);
            await inserir.ExecuteNonQueryAsync(cancelamento);
        }

        await transacao.CommitAsync(cancelamento);
        return reivindicacao;
    }


    public async Task<IReadOnlyList<ReivindicacaoGanhadorAuditoria>> ListarAuditoriaAsync(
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
            SELECT id, cartela_id, usuario_sub, etapa_codigo, resultado,
                   motivo, sequencia_bola, criada_em_utc
              FROM reivindicacoes_ganhador
             WHERE rodada_id = @rodada
             ORDER BY criada_em_utc DESC, id
             LIMIT @limite
            """, conexao);
        comando.Parameters.AddWithValue("rodada", rodadaId);
        comando.Parameters.AddWithValue("limite", limite);

        var registros = new List<ReivindicacaoGanhadorAuditoria>();
        await using var leitor = await comando.ExecuteReaderAsync(cancelamento);
        while (await leitor.ReadAsync(cancelamento))
        {
            registros.Add(new ReivindicacaoGanhadorAuditoria(
                leitor.GetGuid(0), leitor.GetGuid(1), leitor.GetString(2),
                leitor.GetString(3), leitor.GetString(4), leitor.GetString(5),
                leitor.IsDBNull(6) ? null : leitor.GetInt16(6),
                leitor.GetFieldValue<DateTimeOffset>(7)));
        }
        return registros;
    }

    private static async Task<string> ObterMotivoRejeicaoAsync(
        NpgsqlConnection conexao,
        NpgsqlTransaction transacao,
        Guid rodadaId,
        string etapaCodigo,
        CancellationToken cancelamento)
    {
        await using var comando = new NpgsqlCommand(
            """
            SELECT r.estado, e.estado
              FROM rodadas r
              LEFT JOIN etapas_premiacao_rodada e
                ON e.rodada_id = r.id
               AND e.etapa_codigo = @etapa
             WHERE r.id = @rodada
            """, conexao, transacao);
        comando.Parameters.AddWithValue("rodada", rodadaId);
        comando.Parameters.AddWithValue("etapa", etapaCodigo);
        await using var leitor = await comando.ExecuteReaderAsync(cancelamento);
        if (!await leitor.ReadAsync(cancelamento))
            return "RODADA_NAO_ENCONTRADA";

        var estadoRodada = leitor.GetString(0);
        var estadoEtapa = leitor.IsDBNull(1) ? null : leitor.GetString(1);
        if (estadoRodada == "CANCELADA")
            return "RODADA_CANCELADA";
        if (estadoRodada == "CONCLUIDA" && estadoEtapa != "ENCERRADA")
            return "RODADA_ENCERRADA_SEM_GANHADOR";

        return estadoEtapa switch
        {
            null => "ETAPA_AINDA_NAO_INICIADA",
            "ABERTA" => "ETAPA_AINDA_ABERTA",
            _ => "CARTELA_NAO_VALIDADA_COMO_GANHADORA"
        };
    }

    private static async Task<ReivindicacaoGanhador?> ObterPorChaveAsync(
        NpgsqlConnection conexao,
        NpgsqlTransaction transacao,
        Guid rodadaId,
        string usuarioSub,
        string chave,
        CancellationToken cancelamento)
    {
        await using var comando = new NpgsqlCommand(
            """
            SELECT id, cartela_id, etapa_codigo, resultado, motivo,
                   sequencia_bola, criada_em_utc
              FROM reivindicacoes_ganhador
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

        return new ReivindicacaoGanhador(
            leitor.GetGuid(0), rodadaId, leitor.GetGuid(1), leitor.GetString(2),
            leitor.GetString(3), leitor.GetString(4),
            leitor.IsDBNull(5) ? null : leitor.GetInt16(5),
            chave, leitor.GetFieldValue<DateTimeOffset>(6));
    }
}
