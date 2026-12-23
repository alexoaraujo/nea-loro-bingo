using Npgsql;

namespace NeaLotoBingo.Persistencia.PostgreSQL.Outbox;

public sealed record ResumoOutboxOperacional(
    long Pendentes,
    long ReservadasAtivas,
    long DisponiveisParaPublicacao,
    long FalhasPermanentes,
    DateTimeOffset? MensagemPendenteMaisAntigaUtc,
    double? IdadeMensagemPendenteMaisAntigaSegundos,
    double? P95LatenciaPublicacaoMs24h,
    double? MediaTentativas24h,
    long ReservasExpiradas,
    long FalhasComErro24h);

public sealed record FalhaPermanenteOutbox(
    Guid Id,
    Guid AgregadoId,
    string TipoEvento,
    DateTimeOffset CriadaEmUtc,
    int Tentativas,
    string? UltimoErro,
    DateTimeOffset FalhaPermanenteEmUtc);

public sealed record ReprocessamentoOutboxAuditoria(
    Guid Id,
    Guid MensagemId,
    string AtorSub,
    string Motivo,
    int TentativasAnteriores,
    DateTimeOffset ReativadaEmUtc);

/// <summary>
/// Reserva mensagens com SKIP LOCKED para permitir múltiplos publicadores.
/// A entrega é pelo menos uma vez: consumidores devem deduplicar pelo Id.
/// </summary>
public sealed class RepositorioOutboxPostgreSQL(NpgsqlDataSource fonteDados)
{
    private readonly NpgsqlDataSource _fonteDados =
        fonteDados ?? throw new ArgumentNullException(nameof(fonteDados));

    public async Task<IReadOnlyList<OutboxMensagem>> ReservarLoteAsync(
        string identificadorPublicador,
        int limite,
        TimeSpan duracaoReserva,
        DateTimeOffset agoraUtc,
        CancellationToken cancellationToken)
    {
        ValidarPublicador(identificadorPublicador);
        if (limite is < 1 or > 200)
            throw new ArgumentOutOfRangeException(nameof(limite), "O lote deve conter de 1 a 200 mensagens.");
        if (duracaoReserva <= TimeSpan.Zero || duracaoReserva > TimeSpan.FromMinutes(10))
            throw new ArgumentOutOfRangeException(nameof(duracaoReserva), "A reserva deve durar até 10 minutos.");

        await using var conexao = await _fonteDados.OpenConnectionAsync(cancellationToken);
        await using var transacao = await conexao.BeginTransactionAsync(cancellationToken);
        var mensagens = new List<OutboxMensagem>();

        await using (var comando = new NpgsqlCommand("""
            WITH candidatas AS (
                SELECT id
                FROM outbox_mensagens
                WHERE publicada_em_utc IS NULL
                  AND (reservada_ate_utc IS NULL OR reservada_ate_utc <= @agora)
                  AND disponivel_em_utc <= @agora
                  AND falha_permanente_em_utc IS NULL
                ORDER BY criada_em_utc, id
                FOR UPDATE SKIP LOCKED
                LIMIT @limite
            )
            UPDATE outbox_mensagens AS mensagem
            SET reservada_por = @publicador,
                reservada_ate_utc = @ate,
                tentativas = mensagem.tentativas + 1,
                tentativas_ciclo = mensagem.tentativas_ciclo + 1
            FROM candidatas
            WHERE mensagem.id = candidatas.id
            RETURNING mensagem.id, mensagem.agregado_id, mensagem.tipo_evento,
                      mensagem.conteudo_json::text, mensagem.criada_em_utc,
                      mensagem.tentativas
            """, conexao, transacao))
        {
            comando.Parameters.AddWithValue("agora", agoraUtc);
            comando.Parameters.AddWithValue("limite", limite);
            comando.Parameters.AddWithValue("publicador", identificadorPublicador);
            comando.Parameters.AddWithValue("ate", agoraUtc.Add(duracaoReserva));
            await using var leitor = await comando.ExecuteReaderAsync(cancellationToken);
            while (await leitor.ReadAsync(cancellationToken))
            {
                mensagens.Add(new OutboxMensagem(
                    leitor.GetGuid(0),
                    leitor.GetGuid(1),
                    leitor.GetString(2),
                    leitor.GetString(3),
                    leitor.GetFieldValue<DateTimeOffset>(4),
                    leitor.GetInt32(5)));
            }
        }

        await transacao.CommitAsync(cancellationToken);
        return mensagens;
    }

    public async Task<bool> AdiarSemDestinatariosAsync(
        Guid mensagemId,
        string identificadorPublicador,
        DateTimeOffset agoraUtc,
        TimeSpan atraso,
        CancellationToken cancellationToken)
    {
        ValidarPublicador(identificadorPublicador);
        if (mensagemId == Guid.Empty)
            throw new ArgumentException("Identificador da mensagem inválido.", nameof(mensagemId));
        if (atraso <= TimeSpan.Zero || atraso > TimeSpan.FromMinutes(10))
            throw new ArgumentOutOfRangeException(nameof(atraso), "O adiamento deve ser positivo e limitado a 10 minutos.");

        await using var conexao = await _fonteDados.OpenConnectionAsync(cancellationToken);
        await using var comando = new NpgsqlCommand("""
            UPDATE outbox_mensagens
               SET reservada_por = NULL,
                   reservada_ate_utc = NULL,
                   tentativas = GREATEST(tentativas - 1, 0),
                   tentativas_ciclo = GREATEST(tentativas_ciclo - 1, 0),
                   disponivel_em_utc = @disponivel
             WHERE id = @id
               AND reservada_por = @publicador
               AND publicada_em_utc IS NULL
               AND falha_permanente_em_utc IS NULL
            """, conexao);
        comando.Parameters.AddWithValue("id", mensagemId);
        comando.Parameters.AddWithValue("publicador", identificadorPublicador);
        comando.Parameters.AddWithValue("disponivel", agoraUtc.Add(atraso));
        return await comando.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    public async Task<bool> MarcarPublicadaAsync(
        Guid mensagemId,
        string identificadorPublicador,
        DateTimeOffset publicadaEmUtc,
        CancellationToken cancellationToken)
    {
        ValidarPublicador(identificadorPublicador);
        await using var conexao = await _fonteDados.OpenConnectionAsync(cancellationToken);
        await using var comando = new NpgsqlCommand("""
            UPDATE outbox_mensagens
            SET publicada_em_utc = @publicada,
                reservada_por = NULL,
                reservada_ate_utc = NULL,
                ultimo_erro = NULL
            WHERE id = @id
              AND reservada_por = @publicador
              AND publicada_em_utc IS NULL
              AND falha_permanente_em_utc IS NULL
            """, conexao);
        comando.Parameters.AddWithValue("publicada", publicadaEmUtc);
        comando.Parameters.AddWithValue("id", mensagemId);
        comando.Parameters.AddWithValue("publicador", identificadorPublicador);
        return await comando.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    public async Task<bool> RegistrarFalhaAsync(
        Guid mensagemId,
        string identificadorPublicador,
        string erro,
        CancellationToken cancellationToken,
        DateTimeOffset? agoraUtc = null,
        int maxTentativas = 10,
        TimeSpan? atrasoBase = null,
        TimeSpan? atrasoMaximo = null)
    {
        ValidarPublicador(identificadorPublicador);
        if (string.IsNullOrWhiteSpace(erro))
            erro = "Falha de publicação sem detalhes.";
        if (maxTentativas is < 1 or > 100)
            throw new ArgumentOutOfRangeException(nameof(maxTentativas));
        var baseSegundos = (atrasoBase ?? TimeSpan.FromSeconds(5)).TotalSeconds;
        var maximoSegundos = (atrasoMaximo ?? TimeSpan.FromHours(1)).TotalSeconds;
        if (baseSegundos <= 0 || maximoSegundos < baseSegundos || maximoSegundos > TimeSpan.FromDays(1).TotalSeconds)
            throw new ArgumentOutOfRangeException(nameof(atrasoBase), "A política de espera deve ser positiva e limitada a 24 horas.");

        await using var conexao = await _fonteDados.OpenConnectionAsync(cancellationToken);
        await using var comando = new NpgsqlCommand("""
            UPDATE outbox_mensagens
            SET reservada_por = NULL,
                reservada_ate_utc = NULL,
                ultimo_erro = @erro,
                disponivel_em_utc = CASE
                    WHEN tentativas_ciclo >= @max_tentativas THEN disponivel_em_utc
                    ELSE @agora + make_interval(secs =>
                        LEAST(@atraso_base * power(2, LEAST(GREATEST(tentativas - 1, 0), 10)),
                              @atraso_maximo))
                END,
                falha_permanente_em_utc = CASE
                    WHEN tentativas_ciclo >= @max_tentativas THEN @agora
                    ELSE NULL
                END
            WHERE id = @id
              AND reservada_por = @publicador
              AND publicada_em_utc IS NULL
              AND falha_permanente_em_utc IS NULL
            """, conexao);
        comando.Parameters.AddWithValue("erro", erro.Length <= 2000 ? erro : erro[..2000]);
        comando.Parameters.AddWithValue("id", mensagemId);
        comando.Parameters.AddWithValue("publicador", identificadorPublicador);
        comando.Parameters.AddWithValue("agora", agoraUtc ?? DateTimeOffset.UtcNow);
        comando.Parameters.AddWithValue("max_tentativas", maxTentativas);
        comando.Parameters.AddWithValue("atraso_base", baseSegundos);
        comando.Parameters.AddWithValue("atraso_maximo", maximoSegundos);
        return await comando.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    public async Task<ResumoOutboxOperacional> ObterResumoOperacionalAsync(
        DateTimeOffset agoraUtc,
        CancellationToken cancellationToken)
    {
        await using var conexao = await _fonteDados.OpenConnectionAsync(cancellationToken);
        await using var comando = new NpgsqlCommand("""
            SELECT
                COUNT(*) FILTER (
                    WHERE publicada_em_utc IS NULL
                      AND falha_permanente_em_utc IS NULL),
                COUNT(*) FILTER (
                    WHERE publicada_em_utc IS NULL
                      AND falha_permanente_em_utc IS NULL
                      AND reservada_por IS NOT NULL
                      AND reservada_ate_utc > @agora),
                COUNT(*) FILTER (
                    WHERE publicada_em_utc IS NULL
                      AND falha_permanente_em_utc IS NULL
                      AND disponivel_em_utc <= @agora
                      AND (reservada_ate_utc IS NULL OR reservada_ate_utc <= @agora)),
                COUNT(*) FILTER (WHERE falha_permanente_em_utc IS NOT NULL),
                MIN(criada_em_utc) FILTER (
                    WHERE publicada_em_utc IS NULL
                      AND falha_permanente_em_utc IS NULL),
                EXTRACT(EPOCH FROM (
                    @agora - MIN(criada_em_utc) FILTER (
                        WHERE publicada_em_utc IS NULL
                          AND falha_permanente_em_utc IS NULL)))::double precision,
                PERCENTILE_CONT(0.95) WITHIN GROUP (
                    ORDER BY (EXTRACT(EPOCH FROM (publicada_em_utc - criada_em_utc)) * 1000)::double precision)
                    FILTER (WHERE publicada_em_utc >= @agora - INTERVAL '24 hours'),
                (AVG(tentativas)
                    FILTER (WHERE criada_em_utc >= @agora - INTERVAL '24 hours'))::double precision,
                COUNT(*) FILTER (
                    WHERE publicada_em_utc IS NULL
                      AND reservada_por IS NOT NULL
                      AND reservada_ate_utc <= @agora),
                COUNT(*) FILTER (
                    WHERE ultimo_erro IS NOT NULL
                      AND criada_em_utc >= @agora - INTERVAL '24 hours')
            FROM outbox_mensagens
            """, conexao);
        comando.Parameters.AddWithValue("agora", agoraUtc);
        await using var leitor = await comando.ExecuteReaderAsync(cancellationToken);
        if (!await leitor.ReadAsync(cancellationToken))
            throw new InvalidOperationException("Não foi possível obter o resumo da Outbox.");

        return new ResumoOutboxOperacional(
            leitor.GetInt64(0),
            leitor.GetInt64(1),
            leitor.GetInt64(2),
            leitor.GetInt64(3),
            leitor.IsDBNull(4) ? null : leitor.GetFieldValue<DateTimeOffset>(4),
            leitor.IsDBNull(5) ? null : leitor.GetDouble(5),
            leitor.IsDBNull(6) ? null : leitor.GetDouble(6),
            leitor.IsDBNull(7) ? null : leitor.GetDouble(7),
            leitor.GetInt64(8),
            leitor.GetInt64(9));
    }

    public async Task<IReadOnlyList<FalhaPermanenteOutbox>> ListarFalhasPermanentesAsync(
        int limite = 100,
        CancellationToken cancellationToken = default)
    {
        if (limite is < 1 or > 500)
            throw new ArgumentOutOfRangeException(nameof(limite));

        await using var conexao = await _fonteDados.OpenConnectionAsync(cancellationToken);
        await using var comando = new NpgsqlCommand("""
            SELECT id, agregado_id, tipo_evento, criada_em_utc,
                   tentativas, ultimo_erro, falha_permanente_em_utc
              FROM outbox_mensagens
             WHERE falha_permanente_em_utc IS NOT NULL
             ORDER BY falha_permanente_em_utc DESC, id
             LIMIT @limite
            """, conexao);
        comando.Parameters.AddWithValue("limite", limite);

        var falhas = new List<FalhaPermanenteOutbox>();
        await using var leitor = await comando.ExecuteReaderAsync(cancellationToken);
        while (await leitor.ReadAsync(cancellationToken))
        {
            falhas.Add(new FalhaPermanenteOutbox(
                leitor.GetGuid(0),
                leitor.GetGuid(1),
                leitor.GetString(2),
                leitor.GetFieldValue<DateTimeOffset>(3),
                leitor.GetInt32(4),
                leitor.IsDBNull(5) ? null : leitor.GetString(5),
                leitor.GetFieldValue<DateTimeOffset>(6)));
        }
        return falhas;
    }

    public async Task<bool> ReativarFalhaPermanenteAsync(
        Guid mensagemId,
        string atorSub,
        string motivo,
        DateTimeOffset agoraUtc,
        CancellationToken cancellationToken)
    {
        if (mensagemId == Guid.Empty)
            throw new ArgumentException("Identificador da mensagem inválido.", nameof(mensagemId));
        if (string.IsNullOrWhiteSpace(atorSub) || atorSub.Length > 160)
            throw new ArgumentException("Identificador do administrador inválido.", nameof(atorSub));
        if (string.IsNullOrWhiteSpace(motivo) || motivo.Trim().Length < 10 || motivo.Length > 500)
            throw new ArgumentException("Informe um motivo entre 10 e 500 caracteres.", nameof(motivo));

        await using var conexao = await _fonteDados.OpenConnectionAsync(cancellationToken);
        await using var transacao = await conexao.BeginTransactionAsync(cancellationToken);

        int tentativasAnteriores;
        await using (var bloquear = new NpgsqlCommand("""
            SELECT tentativas
              FROM outbox_mensagens
             WHERE id = @id
               AND publicada_em_utc IS NULL
               AND falha_permanente_em_utc IS NOT NULL
             FOR UPDATE
            """, conexao, transacao))
        {
            bloquear.Parameters.AddWithValue("id", mensagemId);
            var valor = await bloquear.ExecuteScalarAsync(cancellationToken);
            if (valor is null)
            {
                await transacao.CommitAsync(cancellationToken);
                return false;
            }
            tentativasAnteriores = Convert.ToInt32(valor);
        }

        await using (var contar = new NpgsqlCommand(
            "SELECT COUNT(*) FROM outbox_reprocessamentos WHERE mensagem_id = @id",
            conexao, transacao))
        {
            contar.Parameters.AddWithValue("id", mensagemId);
            var reativacoes = Convert.ToInt32(await contar.ExecuteScalarAsync(cancellationToken));
            if (reativacoes >= 3)
                throw new InvalidOperationException("A mensagem atingiu o limite de três reativações administrativas.");
        }

        await using (var atualizar = new NpgsqlCommand("""
            UPDATE outbox_mensagens
               SET falha_permanente_em_utc = NULL,
                   disponivel_em_utc = @agora,
                   reservada_por = NULL,
                   reservada_ate_utc = NULL,
                   tentativas_ciclo = 0
             WHERE id = @id
               AND publicada_em_utc IS NULL
               AND falha_permanente_em_utc IS NOT NULL
            """, conexao, transacao))
        {
            atualizar.Parameters.AddWithValue("id", mensagemId);
            atualizar.Parameters.AddWithValue("agora", agoraUtc);
            if (await atualizar.ExecuteNonQueryAsync(cancellationToken) != 1)
                throw new InvalidOperationException("A mensagem deixou de estar em falha permanente durante a reativação.");
        }

        await using (var registrar = new NpgsqlCommand("""
            INSERT INTO outbox_reprocessamentos
                (id, mensagem_id, ator_sub, motivo, tentativas_anteriores, reativada_em_utc)
            VALUES (@id, @mensagem, @ator, @motivo, @tentativas, @reativada)
            """, conexao, transacao))
        {
            registrar.Parameters.AddWithValue("id", Guid.NewGuid());
            registrar.Parameters.AddWithValue("mensagem", mensagemId);
            registrar.Parameters.AddWithValue("ator", atorSub);
            registrar.Parameters.AddWithValue("motivo", motivo.Trim());
            registrar.Parameters.AddWithValue("tentativas", tentativasAnteriores);
            registrar.Parameters.AddWithValue("reativada", agoraUtc);
            await registrar.ExecuteNonQueryAsync(cancellationToken);
        }

        await transacao.CommitAsync(cancellationToken);
        return true;
    }

    public async Task<IReadOnlyList<ReprocessamentoOutboxAuditoria>> ListarReprocessamentosAsync(
        Guid mensagemId,
        CancellationToken cancellationToken = default)
    {
        if (mensagemId == Guid.Empty)
            throw new ArgumentException("Identificador da mensagem inválido.", nameof(mensagemId));

        await using var conexao = await _fonteDados.OpenConnectionAsync(cancellationToken);
        await using var comando = new NpgsqlCommand("""
            SELECT id, mensagem_id, ator_sub, motivo,
                   tentativas_anteriores, reativada_em_utc
              FROM outbox_reprocessamentos
             WHERE mensagem_id = @mensagem
             ORDER BY reativada_em_utc, id
            """, conexao);
        comando.Parameters.AddWithValue("mensagem", mensagemId);

        var registros = new List<ReprocessamentoOutboxAuditoria>();
        await using var leitor = await comando.ExecuteReaderAsync(cancellationToken);
        while (await leitor.ReadAsync(cancellationToken))
        {
            registros.Add(new ReprocessamentoOutboxAuditoria(
                leitor.GetGuid(0),
                leitor.GetGuid(1),
                leitor.GetString(2),
                leitor.GetString(3),
                leitor.GetInt32(4),
                leitor.GetFieldValue<DateTimeOffset>(5)));
        }
        return registros;
    }

    private static void ValidarPublicador(string identificador)
    {
        if (string.IsNullOrWhiteSpace(identificador) || identificador.Length > 120)
            throw new ArgumentException("Identificador do publicador inválido.", nameof(identificador));
    }
}
