using Npgsql;

namespace NeaLotoBingo.Persistencia.PostgreSQL.Outbox;

public sealed record ResumoOutboxOperacional(
    long Pendentes,
    long ReservadasAtivas,
    long DisponiveisParaPublicacao,
    long FalhasPermanentes,
    DateTimeOffset? MensagemPendenteMaisAntigaUtc);

public sealed record FalhaPermanenteOutbox(
    Guid Id,
    Guid AgregadoId,
    string TipoEvento,
    DateTimeOffset CriadaEmUtc,
    int Tentativas,
    string? UltimoErro,
    DateTimeOffset FalhaPermanenteEmUtc);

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
                tentativas = mensagem.tentativas + 1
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
                    WHEN tentativas >= @max_tentativas THEN disponivel_em_utc
                    ELSE @agora + make_interval(secs =>
                        LEAST(@atraso_base * power(2, LEAST(GREATEST(tentativas - 1, 0), 10)),
                              @atraso_maximo))
                END,
                falha_permanente_em_utc = CASE
                    WHEN tentativas >= @max_tentativas THEN @agora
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
                      AND falha_permanente_em_utc IS NULL)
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
            leitor.IsDBNull(4) ? null : leitor.GetFieldValue<DateTimeOffset>(4));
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

    private static void ValidarPublicador(string identificador)
    {
        if (string.IsNullOrWhiteSpace(identificador) || identificador.Length > 120)
            throw new ArgumentException("Identificador do publicador inválido.", nameof(identificador));
    }
}
