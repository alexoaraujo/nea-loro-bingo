using System.Security.Cryptography;
using System.Text.Json;
using NeaLotoBingo.Dominio.Sorteio;
using Npgsql;

namespace NeaLotoBingo.Persistencia.PostgreSQL;

/// <summary>
/// Persistência atômica do sorteio. O bloqueio da linha da rodada serializa
/// chamadas concorrentes da mesma rodada; a chave idempotente é consultada
/// antes da validação do estado para permitir repetição segura após timeout.
/// </summary>
public sealed class RepositorioSorteioPostgreSQL(NpgsqlDataSource fonteDados) : IRepositorioSorteio
{
    private readonly NpgsqlDataSource _fonteDados =
        fonteDados ?? throw new ArgumentNullException(nameof(fonteDados));

    public async Task<EventoBolaSorteada> PersistirProximaBolaAsync(
        Guid rodadaId,
        int numeroCandidato,
        string chaveIdempotencia,
        DateTimeOffset ocorridoEmUtc,
        CancellationToken cancellationToken)
    {
        if (rodadaId == Guid.Empty)
            throw new ArgumentException("O identificador da rodada é obrigatório.", nameof(rodadaId));
        if (numeroCandidato is < 1 or > 90)
            throw new ArgumentOutOfRangeException(nameof(numeroCandidato), "A bola deve estar entre 1 e 90.");
        if (string.IsNullOrWhiteSpace(chaveIdempotencia) || chaveIdempotencia.Length > 128)
            throw new ArgumentException("A chave de idempotência deve conter de 1 a 128 caracteres.", nameof(chaveIdempotencia));

        await using var conexao = await _fonteDados.OpenConnectionAsync(cancellationToken);
        await using var transacao = await conexao.BeginTransactionAsync(
            System.Data.IsolationLevel.ReadCommitted, cancellationToken);

        try
        {
            string estado;
            await using (var comando = new NpgsqlCommand(
                "SELECT estado FROM rodadas WHERE id = @rodada_id FOR UPDATE",
                conexao, transacao))
            {
                comando.Parameters.AddWithValue("rodada_id", rodadaId);
                var resultado = await comando.ExecuteScalarAsync(cancellationToken);
                estado = resultado as string
                    ?? throw new KeyNotFoundException("Rodada não encontrada.");
            }

            var repetido = await ObterPorChaveAsync(
                conexao, transacao, rodadaId, chaveIdempotencia, cancellationToken);
            if (repetido is not null)
            {
                await transacao.CommitAsync(cancellationToken);
                return repetido;
            }

            if (estado is not ("ABERTA" or "SORTEANDO"))
                throw new InvalidOperationException($"A rodada não aceita sorteio no estado {estado}.");

            var numerosUsados = new HashSet<int>();
            await using (var comando = new NpgsqlCommand(
                "SELECT numero FROM bolas_sorteadas WHERE rodada_id = @rodada_id",
                conexao, transacao))
            {
                comando.Parameters.AddWithValue("rodada_id", rodadaId);
                await using var leitor = await comando.ExecuteReaderAsync(cancellationToken);
                while (await leitor.ReadAsync(cancellationToken))
                    numerosUsados.Add(leitor.GetInt32(0));
            }

            if (numerosUsados.Count >= 90)
                throw new InvalidOperationException("A rodada já utilizou as 90 bolas.");

            var numero = numerosUsados.Contains(numeroCandidato)
                ? EscolherNumeroDisponivel(numerosUsados)
                : numeroCandidato;
            var sequencia = numerosUsados.Count + 1;
            var eventoId = Guid.NewGuid();

            await using (var comando = new NpgsqlCommand("""
                INSERT INTO bolas_sorteadas
                    (id, rodada_id, sequencia, numero, ocorrido_em_utc)
                VALUES
                    (@id, @rodada_id, @sequencia, @numero, @ocorrido_em_utc)
                """, conexao, transacao))
            {
                comando.Parameters.AddWithValue("id", eventoId);
                comando.Parameters.AddWithValue("rodada_id", rodadaId);
                comando.Parameters.AddWithValue("sequencia", sequencia);
                comando.Parameters.AddWithValue("numero", numero);
                comando.Parameters.AddWithValue("ocorrido_em_utc", ocorridoEmUtc);
                await comando.ExecuteNonQueryAsync(cancellationToken);
            }

            await using (var comando = new NpgsqlCommand("""
                INSERT INTO chaves_idempotencia
                    (rodada_id, chave, evento_id, criada_em_utc)
                VALUES
                    (@rodada_id, @chave, @evento_id, @criada_em_utc)
                """, conexao, transacao))
            {
                comando.Parameters.AddWithValue("rodada_id", rodadaId);
                comando.Parameters.AddWithValue("chave", chaveIdempotencia);
                comando.Parameters.AddWithValue("evento_id", eventoId);
                comando.Parameters.AddWithValue("criada_em_utc", ocorridoEmUtc);
                await comando.ExecuteNonQueryAsync(cancellationToken);
            }

            var estadoNovoEvento = estado == "ABERTA" ? "SORTEANDO" : estado;
            int sequenciaEvento;
            await using (var comando = new NpgsqlCommand(
                "SELECT COALESCE(MAX(sequencia), 0) + 1 FROM eventos_rodada WHERE rodada_id = @rodada_id",
                conexao, transacao))
            {
                comando.Parameters.AddWithValue("rodada_id", rodadaId);
                sequenciaEvento = Convert.ToInt32(await comando.ExecuteScalarAsync(cancellationToken));
            }

            await using (var comando = new NpgsqlCommand("""
                INSERT INTO eventos_rodada
                    (id, rodada_id, sequencia, tipo_evento, estado_anterior,
                     estado_novo, motivo, ator_referencia, ocorrido_em_utc)
                VALUES
                    (@id, @rodada_id, @sequencia, 'BOLA_SORTEADA', @estado_anterior,
                     @estado_novo, @motivo, 'sistema:sorteio', @ocorrido)
                """, conexao, transacao))
            {
                comando.Parameters.AddWithValue("id", eventoId);
                comando.Parameters.AddWithValue("rodada_id", rodadaId);
                comando.Parameters.AddWithValue("sequencia", sequenciaEvento);
                comando.Parameters.AddWithValue("estado_anterior", estado);
                comando.Parameters.AddWithValue("estado_novo", estadoNovoEvento);
                comando.Parameters.AddWithValue("motivo", $"Bola {numero} sorteada.");
                comando.Parameters.AddWithValue("ocorrido", ocorridoEmUtc);
                await comando.ExecuteNonQueryAsync(cancellationToken);
            }

            var conteudoEvento = JsonSerializer.Serialize(new
            {
                evento_id = eventoId,
                rodada_id = rodadaId,
                sequencia_evento = sequenciaEvento,
                sequencia_bola = sequencia,
                sequencia,
                numero,
                ocorrido_em_utc = ocorridoEmUtc
            });

            await using (var comando = new NpgsqlCommand("""
                INSERT INTO outbox_mensagens
                    (id, agregado_id, tipo_evento, conteudo_json, criada_em_utc)
                VALUES
                    (@id, @agregado_id, 'BOLA_SORTEADA', @conteudo_json, @criada_em_utc)
                """, conexao, transacao))
            {
                comando.Parameters.AddWithValue("id", eventoId);
                comando.Parameters.AddWithValue("agregado_id", rodadaId);
                comando.Parameters.AddWithValue("conteudo_json", NpgsqlTypes.NpgsqlDbType.Jsonb, conteudoEvento);
                comando.Parameters.AddWithValue("criada_em_utc", ocorridoEmUtc);
                await comando.ExecuteNonQueryAsync(cancellationToken);
            }

            await ApuradorTradicionalPostgreSQL.ApurarAsync(
                conexao, transacao, rodadaId, eventoId, sequencia,
                numero, ocorridoEmUtc, cancellationToken);

            if (estado == "ABERTA")
            {
                await using var comando = new NpgsqlCommand(
                    "UPDATE rodadas SET estado = 'SORTEANDO', atualizada_em_utc = @agora WHERE id = @rodada_id",
                    conexao, transacao);
                comando.Parameters.AddWithValue("agora", ocorridoEmUtc);
                comando.Parameters.AddWithValue("rodada_id", rodadaId);
                await comando.ExecuteNonQueryAsync(cancellationToken);
            }

            await transacao.CommitAsync(cancellationToken);
            return new EventoBolaSorteada(eventoId, rodadaId, sequencia, numero, ocorridoEmUtc);
        }
        catch
        {
            await transacao.RollbackAsync(cancellationToken);
            throw;
        }
    }

    private static async Task<EventoBolaSorteada?> ObterPorChaveAsync(
        NpgsqlConnection conexao,
        NpgsqlTransaction transacao,
        Guid rodadaId,
        string chave,
        CancellationToken cancellationToken)
    {
        await using var comando = new NpgsqlCommand("""
            SELECT b.id, b.rodada_id, b.sequencia, b.numero, b.ocorrido_em_utc
            FROM chaves_idempotencia c
            JOIN bolas_sorteadas b ON b.id = c.evento_id
            WHERE c.rodada_id = @rodada_id AND c.chave = @chave
            """, conexao, transacao);
        comando.Parameters.AddWithValue("rodada_id", rodadaId);
        comando.Parameters.AddWithValue("chave", chave);
        await using var leitor = await comando.ExecuteReaderAsync(cancellationToken);
        if (!await leitor.ReadAsync(cancellationToken))
            return null;

        return new EventoBolaSorteada(
            leitor.GetGuid(0),
            leitor.GetGuid(1),
            leitor.GetInt32(2),
            leitor.GetInt32(3),
            leitor.GetFieldValue<DateTimeOffset>(4));
    }

    private static int EscolherNumeroDisponivel(HashSet<int> utilizados)
    {
        var disponiveis = Enumerable.Range(1, 90)
            .Where(numero => !utilizados.Contains(numero))
            .ToArray();
        return disponiveis[RandomNumberGenerator.GetInt32(disponiveis.Length)];
    }
}
