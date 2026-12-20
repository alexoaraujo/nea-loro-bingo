using Npgsql;

namespace NeaLotoBingo.Persistencia.PostgreSQL;

public sealed class RepositorioParticipacaoRodadaPostgreSQL(NpgsqlDataSource fonteDados)
{
    private readonly NpgsqlDataSource _fonteDados =
        fonteDados ?? throw new ArgumentNullException(nameof(fonteDados));

    public async Task<bool> UsuarioParticipaAsync(
        Guid rodadaId, string usuarioSub, CancellationToken cancellationToken)
    {
        if (rodadaId == Guid.Empty || string.IsNullOrWhiteSpace(usuarioSub))
            return false;

        await using var conexao = await _fonteDados.OpenConnectionAsync(cancellationToken);
        await using var comando = new NpgsqlCommand("""
            SELECT EXISTS (
                SELECT 1
                FROM participantes_rodada
                WHERE rodada_id = @rodada
                  AND usuario_sub = @usuario
                  AND revogado_em_utc IS NULL
            )
            """, conexao);
        comando.Parameters.AddWithValue("rodada", rodadaId);
        comando.Parameters.AddWithValue("usuario", usuarioSub);
        return (bool)(await comando.ExecuteScalarAsync(cancellationToken) ?? false);
    }

    public async Task<IReadOnlyList<string>> ObterUsuariosAtivosAsync(
        Guid rodadaId, CancellationToken cancellationToken)
    {
        if (rodadaId == Guid.Empty)
            return Array.Empty<string>();

        await using var conexao = await _fonteDados.OpenConnectionAsync(cancellationToken);
        await using var comando = new NpgsqlCommand("""
            SELECT usuario_sub
            FROM participantes_rodada
            WHERE rodada_id = @rodada
              AND revogado_em_utc IS NULL
            ORDER BY usuario_sub
            """, conexao);
        comando.Parameters.AddWithValue("rodada", rodadaId);

        var usuarios = new List<string>();
        await using var leitor = await comando.ExecuteReaderAsync(cancellationToken);
        while (await leitor.ReadAsync(cancellationToken))
            usuarios.Add(leitor.GetString(0));

        return usuarios;
    }

    public async Task AssociarAsync(
        Guid rodadaId, string usuarioSub, string associadoPor,
        DateTimeOffset agoraUtc, CancellationToken cancellationToken,
        bool exigirSalaPublica = false)
    {
        if (rodadaId == Guid.Empty)
            throw new ArgumentException("Identificador da rodada inválido.", nameof(rodadaId));
        ValidarSub(usuarioSub, nameof(usuarioSub));
        ValidarSub(associadoPor, nameof(associadoPor));

        await using var conexao = await _fonteDados.OpenConnectionAsync(cancellationToken);
        await using var transacao = await conexao.BeginTransactionAsync(cancellationToken);

        Guid? salaId;
        string estadoRodada;
        await using (var verificar = new NpgsqlCommand(
            "SELECT sala_id, estado FROM rodadas WHERE id = @id FOR UPDATE", conexao, transacao))
        {
            verificar.Parameters.AddWithValue("id", rodadaId);
            await using var leitor = await verificar.ExecuteReaderAsync(cancellationToken);
            if (!await leitor.ReadAsync(cancellationToken))
                throw new KeyNotFoundException("Rodada não encontrada.");
            salaId = leitor.IsDBNull(0) ? null : leitor.GetGuid(0);
            estadoRodada = leitor.GetString(1);
        }

        if (exigirSalaPublica && (!salaId.HasValue || estadoRodada is not ("RASCUNHO" or "PRONTA")))
            throw new InvalidOperationException("A entrada pública só é permitida em rodada vinculada a sala pública antes da abertura.");

        if (salaId.HasValue)
        {
            short capacidade;
            await using (var verificarSala = new NpgsqlCommand(
                "SELECT estado, tipo_acesso, capacidade_jogadores FROM salas WHERE id = @id FOR UPDATE",
                conexao, transacao))
            {
                verificarSala.Parameters.AddWithValue("id", salaId.Value);
                await using var leitorSala = await verificarSala.ExecuteReaderAsync(cancellationToken);
                if (!await leitorSala.ReadAsync(cancellationToken))
                    throw new KeyNotFoundException("Sala vinculada à rodada não encontrada.");
                if (leitorSala.GetString(0) != "ATIVA")
                    throw new InvalidOperationException("A sala está inativa e não aceita novas participações.");
                if (exigirSalaPublica && leitorSala.GetString(1) != "PUBLICA")
                    throw new InvalidOperationException("A entrada voluntária só é permitida em sala pública.");
                capacidade = leitorSala.GetInt16(2);
            }

            await using var contar = new NpgsqlCommand(
                """
                SELECT COUNT(DISTINCT p.usuario_sub)
                  FROM participantes_rodada p
                  JOIN rodadas r ON r.id = p.rodada_id
                 WHERE r.sala_id = @sala
                   AND r.estado NOT IN ('CONCLUIDA', 'CANCELADA')
                   AND p.revogado_em_utc IS NULL
                   AND p.usuario_sub <> @usuario
                """, conexao, transacao);
            contar.Parameters.AddWithValue("sala", salaId.Value);
            contar.Parameters.AddWithValue("usuario", usuarioSub);
            var participantesAtivos = Convert.ToInt32(await contar.ExecuteScalarAsync(cancellationToken));
            if (participantesAtivos >= capacidade)
                throw new InvalidOperationException("A sala atingiu a capacidade máxima de jogadores.");
        }

        await using (var comando = new NpgsqlCommand("""
            INSERT INTO participantes_rodada
                (rodada_id, usuario_sub, associado_por, associado_em_utc)
            VALUES (@rodada, @usuario, @ator, @agora)
            ON CONFLICT (rodada_id, usuario_sub)
            DO UPDATE SET associado_por = EXCLUDED.associado_por,
                          associado_em_utc = EXCLUDED.associado_em_utc,
                          revogado_por = NULL,
                          revogado_em_utc = NULL
            """, conexao, transacao))
        {
            comando.Parameters.AddWithValue("rodada", rodadaId);
            comando.Parameters.AddWithValue("usuario", usuarioSub);
            comando.Parameters.AddWithValue("ator", associadoPor);
            comando.Parameters.AddWithValue("agora", agoraUtc);
            await comando.ExecuteNonQueryAsync(cancellationToken);
        }

        await transacao.CommitAsync(cancellationToken);
    }

    public async Task<bool> RevogarAsync(
        Guid rodadaId, string usuarioSub, string revogadoPor,
        DateTimeOffset agoraUtc, CancellationToken cancellationToken)
    {
        ValidarSub(usuarioSub, nameof(usuarioSub));
        ValidarSub(revogadoPor, nameof(revogadoPor));

        await using var conexao = await _fonteDados.OpenConnectionAsync(cancellationToken);
        await using var transacao = await conexao.BeginTransactionAsync(cancellationToken);

        await using (var bloquearRodada = new NpgsqlCommand(
            "SELECT id FROM rodadas WHERE id = @rodada FOR UPDATE", conexao, transacao))
        {
            bloquearRodada.Parameters.AddWithValue("rodada", rodadaId);
            if (await bloquearRodada.ExecuteScalarAsync(cancellationToken) is null)
                throw new KeyNotFoundException("Rodada não encontrada.");
        }

        await using var comando = new NpgsqlCommand("""
            UPDATE participantes_rodada
            SET revogado_por = @ator, revogado_em_utc = @agora
            WHERE rodada_id = @rodada
              AND usuario_sub = @usuario
              AND revogado_em_utc IS NULL
            """, conexao, transacao);
        comando.Parameters.AddWithValue("ator", revogadoPor);
        comando.Parameters.AddWithValue("agora", agoraUtc);
        comando.Parameters.AddWithValue("rodada", rodadaId);
        comando.Parameters.AddWithValue("usuario", usuarioSub);
        var alterados = await comando.ExecuteNonQueryAsync(cancellationToken);
        await transacao.CommitAsync(cancellationToken);
        return alterados == 1;
    }

    private static void ValidarSub(string valor, string parametro)
    {
        if (string.IsNullOrWhiteSpace(valor) || valor.Length > 160)
            throw new ArgumentException("Identificador de usuário inválido.", parametro);
    }
}
