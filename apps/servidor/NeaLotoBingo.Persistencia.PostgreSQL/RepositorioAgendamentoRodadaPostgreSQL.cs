using NeaLotoBingo.Dominio.Rodadas;
using Npgsql;
using NpgsqlTypes;

namespace NeaLotoBingo.Persistencia.PostgreSQL;

public sealed record AgendamentoRodada(
    Guid Id,
    Guid RodadaId,
    DateTimeOffset ProgramadaParaUtc,
    string Estado,
    string CriadoPorSub,
    DateTimeOffset CriadoEmUtc,
    DateTimeOffset AtualizadoEmUtc,
    DateTimeOffset? ProcessadoEmUtc,
    int Tentativas,
    string? UltimaFalha);

public sealed record AgendamentoRodadaReservado(
    Guid Id,
    Guid RodadaId,
    DateTimeOffset ProgramadaParaUtc,
    string ProprietarioLease);

public sealed record PaginaAgendamentosRodada(
    IReadOnlyList<AgendamentoRodada> Itens,
    int Pagina,
    int Tamanho,
    long Total);

/// <summary>
/// Persistência transacional do agendamento pontual. A reserva usa SKIP LOCKED
/// para permitir múltiplas instâncias do trabalhador sem executar uma rodada duas vezes.
/// </summary>
public sealed class RepositorioAgendamentoRodadaPostgreSQL(NpgsqlDataSource fonteDados)
{
    private readonly NpgsqlDataSource _fonteDados =
        fonteDados ?? throw new ArgumentNullException(nameof(fonteDados));

    public async Task<AgendamentoRodada> CriarAsync(
        Guid rodadaId, DateTimeOffset programadaPara, string ator,
        DateTimeOffset agora, CancellationToken cancellationToken)
    {
        Validar(rodadaId, ator);
        var horarioUtc = programadaPara.ToUniversalTime();
        var agoraUtc = agora.ToUniversalTime();
        if (horarioUtc <= agoraUtc)
            throw new ArgumentException("O horário agendado deve estar no futuro.", nameof(programadaPara));

        await using var conexao = await _fonteDados.OpenConnectionAsync(cancellationToken);
        await using var transacao = await conexao.BeginTransactionAsync(cancellationToken);
        string estadoRodada;
        await using (var comando = new NpgsqlCommand(
            "SELECT estado FROM rodadas WHERE id = @id FOR UPDATE", conexao, transacao))
        {
            comando.Parameters.AddWithValue("id", rodadaId);
            estadoRodada = await comando.ExecuteScalarAsync(cancellationToken) as string
                ?? throw new KeyNotFoundException("Rodada não encontrada.");
        }

        if (estadoRodada is not ("RASCUNHO" or "PRONTA"))
            throw new InvalidOperationException("Somente rodadas em rascunho ou prontas podem ser agendadas.");

        var id = Guid.NewGuid();
        await using (var comando = new NpgsqlCommand("""
            INSERT INTO agendamentos_rodada
                (id, rodada_id, programada_para_utc, estado, criado_por_sub,
                 criado_em_utc, atualizado_em_utc)
            VALUES (@id, @rodada, @horario, 'AGENDADO', @ator, @agora, @agora)
            """, conexao, transacao))
        {
            comando.Parameters.AddWithValue("id", id);
            comando.Parameters.AddWithValue("rodada", rodadaId);
            comando.Parameters.AddWithValue("horario", horarioUtc);
            comando.Parameters.AddWithValue("ator", ator);
            comando.Parameters.AddWithValue("agora", agoraUtc);
            try { await comando.ExecuteNonQueryAsync(cancellationToken); }
            catch (PostgresException erro) when (erro.SqlState == "23505")
            { throw new InvalidOperationException("A rodada já possui um agendamento.", erro); }
        }

        await InserirEventoAsync(conexao, transacao, id, "CRIADO", ator, horarioUtc, agoraUtc, null, cancellationToken);
        await transacao.CommitAsync(cancellationToken);
        return new AgendamentoRodada(id, rodadaId, horarioUtc, "AGENDADO", ator, agoraUtc, agoraUtc, null, 0, null);
    }

    public async Task<AgendamentoRodada?> ObterPorRodadaAsync(
        Guid rodadaId, CancellationToken cancellationToken)
    {
        if (rodadaId == Guid.Empty) throw new ArgumentException("Identificador da rodada inválido.", nameof(rodadaId));
        await using var conexao = await _fonteDados.OpenConnectionAsync(cancellationToken);
        await using var comando = new NpgsqlCommand("""
            SELECT id, rodada_id, programada_para_utc, estado, criado_por_sub,
                   criado_em_utc, atualizado_em_utc, processado_em_utc, tentativas, ultima_falha
              FROM agendamentos_rodada WHERE rodada_id = @rodada
            """, conexao);
        comando.Parameters.AddWithValue("rodada", rodadaId);
        await using var leitor = await comando.ExecuteReaderAsync(cancellationToken);
        return await leitor.ReadAsync(cancellationToken) ? Ler(leitor) : null;
    }

    public async Task<PaginaAgendamentosRodada> ListarAsync(
        string? estado,
        DateTimeOffset? deUtc,
        DateTimeOffset? ateUtc,
        int pagina,
        int tamanho,
        CancellationToken cancellationToken)
    {
        if (pagina is < 1 or > 1_000_000)
            throw new ArgumentOutOfRangeException(nameof(pagina), "A página deve estar entre 1 e 1.000.000.");
        if (tamanho is < 1 or > 100)
            throw new ArgumentOutOfRangeException(nameof(tamanho), "O tamanho da página deve estar entre 1 e 100.");
        if (estado is not null && estado is not (
            "AGENDADO" or "PROCESSANDO" or "EXECUTADO" or "CANCELADO" or "OBSOLETO" or "FALHA_REPROCESSAVEL"))
            throw new ArgumentException("Estado de agendamento inválido.", nameof(estado));
        if (deUtc.HasValue && ateUtc.HasValue && deUtc.Value > ateUtc.Value)
            throw new ArgumentException("A data inicial não pode ser posterior à data final.");

        var deslocamento = checked((pagina - 1) * tamanho);
        await using var conexao = await _fonteDados.OpenConnectionAsync(cancellationToken);
        await using var transacao = await conexao.BeginTransactionAsync(
            System.Data.IsolationLevel.RepeatableRead, cancellationToken);

        long total;
        await using (var comando = new NpgsqlCommand(
            """
            SELECT COUNT(*)
              FROM agendamentos_rodada
             WHERE (@estado IS NULL OR estado = @estado)
               AND (@de IS NULL OR programada_para_utc >= @de)
               AND (@ate IS NULL OR programada_para_utc <= @ate)
            """, conexao, transacao))
        {
            comando.Parameters.Add("estado", NpgsqlDbType.Varchar).Value =
                (object?)estado ?? DBNull.Value;
            comando.Parameters.Add("de", NpgsqlDbType.TimestampTz).Value =
                (object?)deUtc?.ToUniversalTime() ?? DBNull.Value;
            comando.Parameters.Add("ate", NpgsqlDbType.TimestampTz).Value =
                (object?)ateUtc?.ToUniversalTime() ?? DBNull.Value;
            total = Convert.ToInt64(await comando.ExecuteScalarAsync(cancellationToken));
        }

        var itens = new List<AgendamentoRodada>();
        await using (var comando = new NpgsqlCommand(
            """
            SELECT id, rodada_id, programada_para_utc, estado, criado_por_sub,
                   criado_em_utc, atualizado_em_utc, processado_em_utc, tentativas, ultima_falha
              FROM agendamentos_rodada
             WHERE (@estado IS NULL OR estado = @estado)
               AND (@de IS NULL OR programada_para_utc >= @de)
               AND (@ate IS NULL OR programada_para_utc <= @ate)
             ORDER BY programada_para_utc, criado_em_utc, id
             LIMIT @limite OFFSET @deslocamento
            """, conexao, transacao))
        {
            comando.Parameters.Add("estado", NpgsqlDbType.Varchar).Value =
                (object?)estado ?? DBNull.Value;
            comando.Parameters.Add("de", NpgsqlDbType.TimestampTz).Value =
                (object?)deUtc?.ToUniversalTime() ?? DBNull.Value;
            comando.Parameters.Add("ate", NpgsqlDbType.TimestampTz).Value =
                (object?)ateUtc?.ToUniversalTime() ?? DBNull.Value;
            comando.Parameters.AddWithValue("limite", tamanho);
            comando.Parameters.AddWithValue("deslocamento", deslocamento);
            await using var leitor = await comando.ExecuteReaderAsync(cancellationToken);
            while (await leitor.ReadAsync(cancellationToken))
                itens.Add(Ler(leitor));
        }

        await transacao.CommitAsync(cancellationToken);
        return new PaginaAgendamentosRodada(itens, pagina, tamanho, total);
    }

    public async Task<AgendamentoRodada> ReagendarAsync(
        Guid rodadaId, DateTimeOffset novoHorario, string ator,
        DateTimeOffset agora, CancellationToken cancellationToken)
    {
        Validar(rodadaId, ator);
        var horarioUtc = novoHorario.ToUniversalTime();
        var agoraUtc = agora.ToUniversalTime();
        if (horarioUtc <= agoraUtc)
            throw new ArgumentException("O novo horário deve estar no futuro.", nameof(novoHorario));

        await using var conexao = await _fonteDados.OpenConnectionAsync(cancellationToken);
        await using var transacao = await conexao.BeginTransactionAsync(cancellationToken);
        Guid id;
        string estado;
        await using (var comando = new NpgsqlCommand(
            "SELECT id, estado FROM agendamentos_rodada WHERE rodada_id = @rodada FOR UPDATE",
            conexao, transacao))
        {
            comando.Parameters.AddWithValue("rodada", rodadaId);
            await using var leitor = await comando.ExecuteReaderAsync(cancellationToken);
            if (!await leitor.ReadAsync(cancellationToken)) throw new KeyNotFoundException("Agendamento não encontrado.");
            id = leitor.GetGuid(0);
            estado = leitor.GetString(1);
        }
        if (estado != "AGENDADO")
            throw new InvalidOperationException("Somente agendamentos ainda não processados podem ser reagendados.");

        await using (var comando = new NpgsqlCommand("""
            UPDATE agendamentos_rodada
               SET programada_para_utc = @horario, atualizado_em_utc = @agora
             WHERE id = @id
            """, conexao, transacao))
        {
            comando.Parameters.AddWithValue("horario", horarioUtc);
            comando.Parameters.AddWithValue("agora", agoraUtc);
            comando.Parameters.AddWithValue("id", id);
            await comando.ExecuteNonQueryAsync(cancellationToken);
        }
        await InserirEventoAsync(conexao, transacao, id, "REAGENDADO", ator, horarioUtc, agoraUtc, null, cancellationToken);
        await transacao.CommitAsync(cancellationToken);
        return (await ObterPorRodadaAsync(rodadaId, cancellationToken))!;
    }

    public async Task<bool> CancelarAsync(
        Guid rodadaId, string ator, DateTimeOffset agora, CancellationToken cancellationToken)
    {
        Validar(rodadaId, ator);
        await using var conexao = await _fonteDados.OpenConnectionAsync(cancellationToken);
        await using var transacao = await conexao.BeginTransactionAsync(cancellationToken);
        Guid id;
        DateTimeOffset horario;
        string estado;
        await using (var comando = new NpgsqlCommand("""
            SELECT id, programada_para_utc, estado
              FROM agendamentos_rodada WHERE rodada_id = @rodada FOR UPDATE
            """, conexao, transacao))
        {
            comando.Parameters.AddWithValue("rodada", rodadaId);
            await using var leitor = await comando.ExecuteReaderAsync(cancellationToken);
            if (!await leitor.ReadAsync(cancellationToken)) return false;
            id = leitor.GetGuid(0);
            horario = leitor.GetFieldValue<DateTimeOffset>(1);
            estado = leitor.GetString(2);
        }
        if (estado != "AGENDADO")
            throw new InvalidOperationException("Somente agendamentos ainda não processados podem ser cancelados.");

        await using (var comando = new NpgsqlCommand("""
            UPDATE agendamentos_rodada
               SET estado = 'CANCELADO', atualizado_em_utc = @agora
             WHERE id = @id
            """, conexao, transacao))
        {
            comando.Parameters.AddWithValue("agora", agora.ToUniversalTime());
            comando.Parameters.AddWithValue("id", id);
            await comando.ExecuteNonQueryAsync(cancellationToken);
        }
        await InserirEventoAsync(conexao, transacao, id, "CANCELADO", ator, horario, agora.ToUniversalTime(), null, cancellationToken);
        await transacao.CommitAsync(cancellationToken);
        return true;
    }

    public async Task<IReadOnlyList<AgendamentoRodadaReservado>> ReservarVencidosAsync(
        string trabalhador, int limite, DateTimeOffset agora, TimeSpan duracaoLease,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(trabalhador) || trabalhador.Length > 160)
            throw new ArgumentException("Identificador do trabalhador inválido.", nameof(trabalhador));
        if (limite is < 1 or > 100) throw new ArgumentOutOfRangeException(nameof(limite));
        if (duracaoLease <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(duracaoLease));

        await using var conexao = await _fonteDados.OpenConnectionAsync(cancellationToken);
        await using var transacao = await conexao.BeginTransactionAsync(cancellationToken);
        var itens = new List<AgendamentoRodadaReservado>();
        await using (var comando = new NpgsqlCommand("""
            WITH candidatas AS (
                SELECT id
                  FROM agendamentos_rodada
                 WHERE programada_para_utc <= @agora
                   AND (
                       estado = 'AGENDADO'
                       OR (estado = 'PROCESSANDO' AND lease_ate_utc < @agora)
                       OR (estado = 'FALHA_REPROCESSAVEL' AND atualizado_em_utc <= @retentar_apos)
                   )
                 ORDER BY programada_para_utc, criado_em_utc
                 FOR UPDATE SKIP LOCKED
                 LIMIT @limite
            )
            UPDATE agendamentos_rodada AS a
               SET estado = 'PROCESSANDO',
                   lease_por = @trabalhador,
                   lease_ate_utc = @lease_ate,
                   tentativas = a.tentativas + 1,
                   atualizado_em_utc = @agora
              FROM candidatas c
             WHERE a.id = c.id
            RETURNING a.id, a.rodada_id, a.programada_para_utc
            """, conexao, transacao))
        {
            comando.Parameters.AddWithValue("agora", agora.ToUniversalTime());
            comando.Parameters.AddWithValue("retentar_apos", agora.ToUniversalTime().AddSeconds(-5));
            comando.Parameters.AddWithValue("limite", limite);
            comando.Parameters.AddWithValue("trabalhador", trabalhador);
            comando.Parameters.AddWithValue("lease_ate", agora.ToUniversalTime().Add(duracaoLease));
            await using var leitor = await comando.ExecuteReaderAsync(cancellationToken);
            while (await leitor.ReadAsync(cancellationToken))
                itens.Add(new AgendamentoRodadaReservado(
                    leitor.GetGuid(0), leitor.GetGuid(1),
                    leitor.GetFieldValue<DateTimeOffset>(2), trabalhador));
        }

        foreach (var item in itens)
            await InserirEventoAsync(conexao, transacao, item.Id,
                "PROCESSAMENTO_INICIADO", trabalhador, item.ProgramadaParaUtc,
                agora.ToUniversalTime(), $"Tentativa {item.Id} reservada por lease.", cancellationToken);

        await transacao.CommitAsync(cancellationToken);
        return itens;
    }

    public async Task<string> ObterEstadoRodadaAsync(Guid rodadaId, CancellationToken cancellationToken)
    {
        await using var conexao = await _fonteDados.OpenConnectionAsync(cancellationToken);
        await using var comando = new NpgsqlCommand("SELECT estado FROM rodadas WHERE id = @id", conexao);
        comando.Parameters.AddWithValue("id", rodadaId);
        return await comando.ExecuteScalarAsync(cancellationToken) as string
            ?? throw new KeyNotFoundException("Rodada não encontrada.");
    }

    public Task MarcarExecutadoAsync(AgendamentoRodadaReservado item, DateTimeOffset agora, CancellationToken ct) =>
        FinalizarReservaAsync(item, "EXECUTADO", "EXECUTADO", agora, null, ct);

    public Task MarcarObsoletoAsync(AgendamentoRodadaReservado item, DateTimeOffset agora, string detalhe, CancellationToken ct) =>
        FinalizarReservaAsync(item, "OBSOLETO", "OBSOLETO", agora, detalhe, ct);

    public Task MarcarFalhaAsync(AgendamentoRodadaReservado item, DateTimeOffset agora, string detalhe, CancellationToken ct) =>
        FinalizarReservaAsync(item, "FALHA_REPROCESSAVEL", "FALHA", agora, detalhe, ct);

    private async Task FinalizarReservaAsync(
        AgendamentoRodadaReservado item, string estado, string tipoEvento,
        DateTimeOffset agora, string? detalhe, CancellationToken cancellationToken)
    {
        if (detalhe is { Length: > 2000 })
            detalhe = detalhe[..2000];

        await using var conexao = await _fonteDados.OpenConnectionAsync(cancellationToken);
        await using var transacao = await conexao.BeginTransactionAsync(cancellationToken);
        DateTimeOffset horario;
        await using (var consulta = new NpgsqlCommand(
            "SELECT programada_para_utc FROM agendamentos_rodada WHERE id=@id AND estado='PROCESSANDO' AND lease_por=@trabalhador FOR UPDATE",
            conexao, transacao))
        {
            consulta.Parameters.AddWithValue("id", item.Id);
            consulta.Parameters.AddWithValue("trabalhador", item.ProprietarioLease);
            var valor = await consulta.ExecuteScalarAsync(cancellationToken);
            if (valor is null) { await transacao.CommitAsync(cancellationToken); return; }
            horario = valor switch
            {
                DateTimeOffset dataComFuso => dataComFuso,
                DateTime dataBanco => new DateTimeOffset(
                    DateTime.SpecifyKind(dataBanco, DateTimeKind.Utc)),
                _ => throw new InvalidOperationException(
                    "O banco retornou um tipo inesperado para o horário agendado.")
            };
        }

        await using (var comando = new NpgsqlCommand("""
            UPDATE agendamentos_rodada
               SET estado=@estado, atualizado_em_utc=@agora,
                   processado_em_utc=CASE WHEN @estado IN ('EXECUTADO','OBSOLETO') THEN @agora ELSE processado_em_utc END,
                   lease_ate_utc=NULL, lease_por=NULL, ultima_falha=@detalhe
             WHERE id=@id AND estado='PROCESSANDO' AND lease_por=@trabalhador
            """, conexao, transacao))
        {
            comando.Parameters.AddWithValue("estado", estado);
            comando.Parameters.AddWithValue("agora", agora.ToUniversalTime());
            comando.Parameters.AddWithValue("detalhe", (object?)detalhe ?? DBNull.Value);
            comando.Parameters.AddWithValue("id", item.Id);
            comando.Parameters.AddWithValue("trabalhador", item.ProprietarioLease);
            await comando.ExecuteNonQueryAsync(cancellationToken);
        }
        await InserirEventoAsync(conexao, transacao, item.Id, tipoEvento,
            "sistema:agendador", horario, agora.ToUniversalTime(), detalhe, cancellationToken);
        await transacao.CommitAsync(cancellationToken);
    }

    private static async Task InserirEventoAsync(
        NpgsqlConnection conexao, NpgsqlTransaction transacao, Guid id,
        string tipo, string ator, DateTimeOffset horario, DateTimeOffset ocorrido,
        string? detalhes, CancellationToken cancellationToken)
    {
        await using var comando = new NpgsqlCommand("""
            INSERT INTO eventos_agendamento_rodada
                (id, agendamento_id, tipo_evento, ator_referencia,
                 programada_para_utc, ocorrido_em_utc, detalhes)
            VALUES (@id, @agendamento, @tipo, @ator, @horario, @ocorrido, @detalhes)
            """, conexao, transacao);
        comando.Parameters.AddWithValue("id", Guid.NewGuid());
        comando.Parameters.AddWithValue("agendamento", id);
        comando.Parameters.AddWithValue("tipo", tipo);
        comando.Parameters.AddWithValue("ator", ator);
        comando.Parameters.AddWithValue("horario", horario);
        comando.Parameters.AddWithValue("ocorrido", ocorrido);
        comando.Parameters.AddWithValue("detalhes", (object?)detalhes ?? DBNull.Value);
        await comando.ExecuteNonQueryAsync(cancellationToken);
    }

    private static AgendamentoRodada Ler(NpgsqlDataReader leitor) => new(
        leitor.GetGuid(0), leitor.GetGuid(1), leitor.GetFieldValue<DateTimeOffset>(2),
        leitor.GetString(3), leitor.GetString(4), leitor.GetFieldValue<DateTimeOffset>(5),
        leitor.GetFieldValue<DateTimeOffset>(6),
        leitor.IsDBNull(7) ? null : leitor.GetFieldValue<DateTimeOffset>(7),
        leitor.GetInt32(8), leitor.IsDBNull(9) ? null : leitor.GetString(9));

    private static void Validar(Guid rodadaId, string ator)
    {
        if (rodadaId == Guid.Empty) throw new ArgumentException("Identificador da rodada inválido.", nameof(rodadaId));
        if (string.IsNullOrWhiteSpace(ator) || ator.Length > 160)
            throw new ArgumentException("Identificador do ator inválido.", nameof(ator));
    }
}
