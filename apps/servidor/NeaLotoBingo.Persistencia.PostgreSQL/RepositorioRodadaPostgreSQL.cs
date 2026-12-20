using System.Text.Json;
using NeaLotoBingo.Dominio.Rodadas;
using NeaLotoBingo.Dominio.Apuracao;
using Npgsql;
using NpgsqlTypes;

namespace NeaLotoBingo.Persistencia.PostgreSQL;

/// <summary>
/// Persiste a máquina de estados com bloqueio por rodada e trilha append-only.
/// Todas as transições e a mensagem Outbox são confirmadas na mesma transação.
/// </summary>
public sealed record ConfiguracaoPremiacaoRodadaPersistida(
    bool QuadraHabilitada,
    bool DuplaLinhaHabilitada,
    bool BingoConsolacaoHabilitado,
    int LimiteAcumuladoEmBolas,
    bool Congelada,
    DateTimeOffset ConfiguradaEmUtc);

public sealed class RepositorioRodadaPostgreSQL(NpgsqlDataSource fonteDados)
{
    private readonly NpgsqlDataSource _fonteDados =
        fonteDados ?? throw new ArgumentNullException(nameof(fonteDados));

    public Task<Guid> CriarAsync(
        string atorReferencia,
        DateTimeOffset agoraUtc,
        CancellationToken cancellationToken) =>
        CriarInternoAsync(null, atorReferencia, agoraUtc, cancellationToken);

    public Task<Guid> CriarNaSalaAsync(
        Guid salaId,
        string atorReferencia,
        DateTimeOffset agoraUtc,
        CancellationToken cancellationToken)
    {
        if (salaId == Guid.Empty)
            throw new ArgumentException("O identificador da sala é obrigatório.", nameof(salaId));
        return CriarInternoAsync(salaId, atorReferencia, agoraUtc, cancellationToken);
    }

    private async Task<Guid> CriarInternoAsync(
        Guid? salaId,
        string atorReferencia,
        DateTimeOffset agoraUtc,
        CancellationToken cancellationToken)
    {
        ValidarAtor(atorReferencia);
        var rodadaId = Guid.NewGuid();
        var eventoId = Guid.NewGuid();
        const string estado = "RASCUNHO";
        const string motivo = "Criação da rodada.";

        await using var conexao = await _fonteDados.OpenConnectionAsync(cancellationToken);
        await using var transacao = await conexao.BeginTransactionAsync(cancellationToken);

        if (salaId.HasValue)
        {
            await using var comandoSala = new NpgsqlCommand(
                "SELECT estado FROM salas WHERE id = @sala_id FOR UPDATE", conexao, transacao);
            comandoSala.Parameters.AddWithValue("sala_id", salaId.Value);
            var estadoSala = await comandoSala.ExecuteScalarAsync(cancellationToken) as string
                ?? throw new KeyNotFoundException("Sala não encontrada.");
            if (estadoSala != "ATIVA")
                throw new InvalidOperationException("Não é possível criar rodada em sala inativa.");
        }

        await using (var comando = new NpgsqlCommand("""
            INSERT INTO rodadas (id, sala_id, estado, criada_em_utc, atualizada_em_utc)
            VALUES (@id, @sala_id, @estado, @agora, @agora)
            """, conexao, transacao))
        {
            comando.Parameters.AddWithValue("id", rodadaId);
            comando.Parameters.Add("sala_id", NpgsqlDbType.Uuid).Value = (object?)salaId ?? DBNull.Value;
            comando.Parameters.AddWithValue("estado", estado);
            comando.Parameters.AddWithValue("agora", agoraUtc);
            await comando.ExecuteNonQueryAsync(cancellationToken);
        }

        await using (var comandoConfiguracao = new NpgsqlCommand("""
            INSERT INTO configuracoes_premiacao_rodada
                (rodada_id, versao, quadra_habilitada, dupla_linha_habilitada,
                 bingo_consolacao_habilitado, limite_acumulado_bolas,
                 configurada_por, configurada_em_utc)
            VALUES
                (@rodada_id, 1, FALSE, FALSE, FALSE, 40,
                 'sistema:configuracao-padrao', @agora)
            """, conexao, transacao))
        {
            comandoConfiguracao.Parameters.AddWithValue("rodada_id", rodadaId);
            comandoConfiguracao.Parameters.AddWithValue("agora", agoraUtc);
            await comandoConfiguracao.ExecuteNonQueryAsync(cancellationToken);
        }

        await InserirEventoEAOutboxAsync(
            conexao, transacao, eventoId, rodadaId, 1, "RODADA_CRIADA",
            null, estado, motivo, atorReferencia, agoraUtc, cancellationToken);

        await transacao.CommitAsync(cancellationToken);
        return rodadaId;
    }

    public async Task ConfigurarPremiacaoAsync(
        Guid rodadaId,
        ConfiguracaoPremiacaoRodada configuracao,
        string atorReferencia,
        DateTimeOffset agoraUtc,
        CancellationToken cancellationToken)
    {
        if (rodadaId == Guid.Empty)
            throw new ArgumentException("O identificador da rodada é obrigatório.", nameof(rodadaId));
        ArgumentNullException.ThrowIfNull(configuracao);
        ValidarAtor(atorReferencia);

        await using var conexao = await _fonteDados.OpenConnectionAsync(cancellationToken);
        await using var transacao = await conexao.BeginTransactionAsync(cancellationToken);

        string estado;
        await using (var comando = new NpgsqlCommand(
            "SELECT estado FROM rodadas WHERE id = @id FOR UPDATE", conexao, transacao))
        {
            comando.Parameters.AddWithValue("id", rodadaId);
            estado = await comando.ExecuteScalarAsync(cancellationToken) as string
                ?? throw new KeyNotFoundException("Rodada não encontrada.");
        }

        if (estado is not ("RASCUNHO" or "PRONTA" or "ABERTA"))
            throw new InvalidOperationException(
                "As modalidades de premiação só podem ser configuradas antes do início do sorteio.");

        await using (var comandoBolas = new NpgsqlCommand(
            "SELECT EXISTS (SELECT 1 FROM bolas_sorteadas WHERE rodada_id = @id)",
            conexao, transacao))
        {
            comandoBolas.Parameters.AddWithValue("id", rodadaId);
            if ((bool)(await comandoBolas.ExecuteScalarAsync(cancellationToken) ?? false))
                throw new InvalidOperationException(
                    "A configuração de premiação não pode ser alterada após a primeira bola.");
        }

        await using (var comando = new NpgsqlCommand("""
            INSERT INTO configuracoes_premiacao_rodada
                (rodada_id, versao, quadra_habilitada, dupla_linha_habilitada,
                 bingo_consolacao_habilitado, limite_acumulado_bolas,
                 configurada_por, configurada_em_utc)
            VALUES
                (@rodada_id, 1, @quadra, @dupla_linha, @consolacao, 40,
                 @ator, @agora)
            ON CONFLICT (rodada_id) DO UPDATE
               SET versao = configuracoes_premiacao_rodada.versao + 1,
                   quadra_habilitada = EXCLUDED.quadra_habilitada,
                   dupla_linha_habilitada = EXCLUDED.dupla_linha_habilitada,
                   bingo_consolacao_habilitado = EXCLUDED.bingo_consolacao_habilitado,
                   limite_acumulado_bolas = EXCLUDED.limite_acumulado_bolas,
                   configurada_por = EXCLUDED.configurada_por,
                   configurada_em_utc = EXCLUDED.configurada_em_utc
             WHERE configuracoes_premiacao_rodada.congelada_em_utc IS NULL
            """, conexao, transacao))
        {
            comando.Parameters.AddWithValue("rodada_id", rodadaId);
            comando.Parameters.AddWithValue("quadra", configuracao.QuadraHabilitada);
            comando.Parameters.AddWithValue("dupla_linha", configuracao.DuplaLinhaHabilitada);
            comando.Parameters.AddWithValue("consolacao", configuracao.BingoConsolacaoHabilitado);
            comando.Parameters.AddWithValue("ator", atorReferencia);
            comando.Parameters.AddWithValue("agora", agoraUtc);
            if (await comando.ExecuteNonQueryAsync(cancellationToken) != 1)
                throw new InvalidOperationException("A configuração da rodada está congelada.");
        }

        int sequencia;
        await using (var comando = new NpgsqlCommand(
            "SELECT COALESCE(MAX(sequencia), 0) + 1 FROM eventos_rodada WHERE rodada_id = @id",
            conexao, transacao))
        {
            comando.Parameters.AddWithValue("id", rodadaId);
            sequencia = Convert.ToInt32(await comando.ExecuteScalarAsync(cancellationToken));
        }

        await InserirEventoEAOutboxAsync(
            conexao, transacao, Guid.NewGuid(), rodadaId, sequencia,
            "CONFIGURACAO_PREMIACAO_ALTERADA", estado, estado,
            "Configuração de premiações da rodada atualizada antes do sorteio.",
            atorReferencia, agoraUtc, cancellationToken);

        await transacao.CommitAsync(cancellationToken);
    }

    public async Task<ConfiguracaoPremiacaoRodadaPersistida?> ObterConfiguracaoPremiacaoAsync(
        Guid rodadaId,
        CancellationToken cancellationToken)
    {
        if (rodadaId == Guid.Empty)
            throw new ArgumentException("O identificador da rodada é obrigatório.", nameof(rodadaId));

        await using var conexao = await _fonteDados.OpenConnectionAsync(cancellationToken);
        await using var comando = new NpgsqlCommand(
            """
            SELECT quadra_habilitada, dupla_linha_habilitada,
                   bingo_consolacao_habilitado, limite_acumulado_bolas,
                   congelada_em_utc, configurada_em_utc
              FROM configuracoes_premiacao_rodada
             WHERE rodada_id = @rodada_id
            """, conexao);
        comando.Parameters.AddWithValue("rodada_id", rodadaId);
        await using var leitor = await comando.ExecuteReaderAsync(cancellationToken);
        if (!await leitor.ReadAsync(cancellationToken))
            return null;

        var limite = leitor.GetInt16(3);
        if (limite != 40)
            throw new InvalidOperationException(
                "A configuração persistida do Acumulado diverge da regra fixa de 40 bolas.");

        return new ConfiguracaoPremiacaoRodadaPersistida(
            leitor.GetBoolean(0),
            leitor.GetBoolean(1),
            leitor.GetBoolean(2),
            limite,
            !leitor.IsDBNull(4),
            leitor.GetFieldValue<DateTimeOffset>(5));
    }

    public async Task<TransicaoRodada> TransicionarAsync(
        Guid rodadaId,
        EstadoRodada proximoEstado,
        string motivo,
        string atorReferencia,
        bool cancelamentoAutorizado,
        DateTimeOffset agoraUtc,
        CancellationToken cancellationToken)
    {
        if (rodadaId == Guid.Empty)
            throw new ArgumentException("O identificador da rodada é obrigatório.", nameof(rodadaId));
        ValidarAtor(atorReferencia);

        await using var conexao = await _fonteDados.OpenConnectionAsync(cancellationToken);
        await using var transacao = await conexao.BeginTransactionAsync(cancellationToken);

        string estadoPersistido;
        await using (var comando = new NpgsqlCommand(
            "SELECT estado FROM rodadas WHERE id = @id FOR UPDATE", conexao, transacao))
        {
            comando.Parameters.AddWithValue("id", rodadaId);
            var resultado = await comando.ExecuteScalarAsync(cancellationToken);
            estadoPersistido = resultado as string
                ?? throw new KeyNotFoundException("Rodada não encontrada.");
        }

        if (!Enum.TryParse<EstadoRodada>(estadoPersistido, true, out var estadoAtual))
            throw new InvalidOperationException("A rodada contém um estado persistido desconhecido.");

        if (proximoEstado == EstadoRodada.Sorteando)
        {
            await using var comandoParticipantes = new NpgsqlCommand(
                """
                SELECT COUNT(DISTINCT usuario_sub)
                  FROM participantes_rodada
                 WHERE rodada_id = @rodada_id
                   AND revogado_em_utc IS NULL
                """, conexao, transacao);
            comandoParticipantes.Parameters.AddWithValue("rodada_id", rodadaId);
            var jogadoresAtivos = Convert.ToInt32(
                await comandoParticipantes.ExecuteScalarAsync(cancellationToken));
            if (jogadoresAtivos < 2)
                throw new InvalidOperationException(
                    "A rodada exige no mínimo dois jogadores distintos e ativos para iniciar o sorteio.");
        }

        var transicao = MaquinaEstadosRodada.Transitar(
            rodadaId, estadoAtual, proximoEstado, motivo,
            cancelamentoAutorizado, agoraUtc);

        await using (var comando = new NpgsqlCommand("""
            UPDATE rodadas
            SET estado = @novo_estado, atualizada_em_utc = @agora
            WHERE id = @id
            """, conexao, transacao))
        {
            comando.Parameters.AddWithValue("novo_estado", NomeBanco(transicao.EstadoAtual));
            comando.Parameters.AddWithValue("agora", agoraUtc);
            comando.Parameters.AddWithValue("id", rodadaId);
            await comando.ExecuteNonQueryAsync(cancellationToken);
        }

        int sequencia;
        await using (var comando = new NpgsqlCommand(
            "SELECT COALESCE(MAX(sequencia), 0) + 1 FROM eventos_rodada WHERE rodada_id = @id",
            conexao, transacao))
        {
            comando.Parameters.AddWithValue("id", rodadaId);
            sequencia = Convert.ToInt32(await comando.ExecuteScalarAsync(cancellationToken));
        }

        await InserirEventoEAOutboxAsync(
            conexao, transacao, Guid.NewGuid(), rodadaId, sequencia,
            "ESTADO_RODADA_ALTERADO", NomeBanco(transicao.EstadoAnterior),
            NomeBanco(transicao.EstadoAtual), transicao.Motivo,
            atorReferencia, agoraUtc, cancellationToken);

        await transacao.CommitAsync(cancellationToken);
        return transicao;
    }

    private static async Task InserirEventoEAOutboxAsync(
        NpgsqlConnection conexao,
        NpgsqlTransaction transacao,
        Guid eventoId,
        Guid rodadaId,
        int sequencia,
        string tipoEvento,
        string? estadoAnterior,
        string estadoNovo,
        string motivo,
        string atorReferencia,
        DateTimeOffset ocorridoEmUtc,
        CancellationToken cancellationToken)
    {
        await using (var comando = new NpgsqlCommand("""
            INSERT INTO eventos_rodada
                (id, rodada_id, sequencia, tipo_evento, estado_anterior,
                 estado_novo, motivo, ator_referencia, ocorrido_em_utc)
            VALUES
                (@id, @rodada_id, @sequencia, @tipo, @anterior,
                 @novo, @motivo, @ator, @ocorrido)
            """, conexao, transacao))
        {
            comando.Parameters.AddWithValue("id", eventoId);
            comando.Parameters.AddWithValue("rodada_id", rodadaId);
            comando.Parameters.AddWithValue("sequencia", sequencia);
            comando.Parameters.AddWithValue("tipo", tipoEvento);
            comando.Parameters.AddWithValue("anterior", (object?)estadoAnterior ?? DBNull.Value);
            comando.Parameters.AddWithValue("novo", estadoNovo);
            comando.Parameters.AddWithValue("motivo", motivo);
            comando.Parameters.AddWithValue("ator", atorReferencia);
            comando.Parameters.AddWithValue("ocorrido", ocorridoEmUtc);
            await comando.ExecuteNonQueryAsync(cancellationToken);
        }

        var conteudo = JsonSerializer.Serialize(new
        {
            evento_id = eventoId,
            rodada_id = rodadaId,
            sequencia,
            tipo_evento = tipoEvento,
            estado_anterior = estadoAnterior,
            estado_novo = estadoNovo,
            motivo,
            ator_referencia = atorReferencia,
            ocorrido_em_utc = ocorridoEmUtc
        });

        await using (var comando = new NpgsqlCommand("""
            INSERT INTO outbox_mensagens
                (id, agregado_id, tipo_evento, conteudo_json, criada_em_utc)
            VALUES
                (@id, @rodada_id, @tipo, @conteudo, @criada)
            """, conexao, transacao))
        {
            comando.Parameters.AddWithValue("id", Guid.NewGuid());
            comando.Parameters.AddWithValue("rodada_id", rodadaId);
            comando.Parameters.AddWithValue("tipo", tipoEvento);
            comando.Parameters.AddWithValue("conteudo", NpgsqlDbType.Jsonb, conteudo);
            comando.Parameters.AddWithValue("criada", ocorridoEmUtc);
            await comando.ExecuteNonQueryAsync(cancellationToken);
        }
    }

    private static string NomeBanco(EstadoRodada estado) =>
        estado.ToString().ToUpperInvariant();

    private static void ValidarAtor(string ator)
    {
        if (string.IsNullOrWhiteSpace(ator) || ator.Length > 120)
            throw new ArgumentException("A referência do ator deve conter de 1 a 120 caracteres.", nameof(ator));
    }
}
