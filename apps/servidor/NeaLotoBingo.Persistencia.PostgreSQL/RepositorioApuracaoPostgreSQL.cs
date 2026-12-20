using Npgsql;

namespace NeaLotoBingo.Persistencia.PostgreSQL;

public sealed record GanhadorResumo(
    Guid CartelaId,
    string NomeExibicao,
    short SequenciaBola,
    DateTimeOffset ValidadoEmUtc);

public sealed record ResultadoAcumuladoResumo(
    string ResultadoCodigo,
    short SequenciaBola,
    short LimiteBolas,
    int CartelasVencedoras,
    int JogadoresDistintos,
    DateTimeOffset RegistradoEmUtc);

public sealed record EtapaPremiacaoResumo(
    string Codigo,
    short Ordem,
    string Estado,
    short? SequenciaBola,
    DateTimeOffset? EncerradaEmUtc,
    IReadOnlyList<GanhadorResumo> Ganhadores);

public sealed class RepositorioApuracaoPostgreSQL(NpgsqlDataSource fonteDados)
{

    public async Task<ResultadoAcumuladoResumo?> ObterResultadoAcumuladoAsync(
        Guid rodadaId,
        CancellationToken cancelamento = default)
    {
        if (rodadaId == Guid.Empty)
            throw new ArgumentException("Identificador da rodada inválido.", nameof(rodadaId));

        await using var conexao = await fonteDados.OpenConnectionAsync(cancelamento);
        await using var comando = new NpgsqlCommand(
            """
            SELECT resultado_codigo, sequencia_bola, limite_bolas,
                   cartelas_vencedoras, jogadores_distintos, registrado_em_utc
              FROM resultados_acumulado_rodada
             WHERE rodada_id = @rodada_id
            """, conexao);
        comando.Parameters.AddWithValue("rodada_id", rodadaId);
        await using var leitor = await comando.ExecuteReaderAsync(cancelamento);
        if (!await leitor.ReadAsync(cancelamento))
            return null;

        return new ResultadoAcumuladoResumo(
            leitor.GetString(0),
            leitor.GetInt16(1),
            leitor.GetInt16(2),
            leitor.GetInt32(3),
            leitor.GetInt32(4),
            leitor.GetFieldValue<DateTimeOffset>(5));
    }

    public async Task<IReadOnlyList<EtapaPremiacaoResumo>> ObterResumoAsync(
        Guid rodadaId,
        CancellationToken cancelamento = default)
    {
        if (rodadaId == Guid.Empty)
            throw new ArgumentException("Identificador da rodada inválido.", nameof(rodadaId));

        await using var conexao = await fonteDados.OpenConnectionAsync(cancelamento);
        await using var comando = new NpgsqlCommand(
            """
            SELECT e.etapa_codigo, e.ordem, e.estado, e.sequencia_bola,
                   e.encerrada_em_utc, g.cartela_id,
                   COALESCE(j.nome_exibicao, 'Jogador') AS nome_exibicao,
                   g.sequencia_bola AS sequencia_ganhador,
                   g.validado_em_utc
              FROM etapas_premiacao_rodada e
              LEFT JOIN ganhadores g
                ON g.rodada_id = e.rodada_id
               AND g.etapa_codigo = e.etapa_codigo
              LEFT JOIN jogadores j ON j.usuario_sub = g.usuario_sub
             WHERE e.rodada_id = @rodada_id
             ORDER BY e.ordem, g.sequencia_bola, g.cartela_id
            """, conexao);
        comando.Parameters.AddWithValue("rodada_id", rodadaId);

        var etapas = new List<EtapaPremiacaoResumo>();
        string? codigoAtual = null;
        short ordemAtual = 0;
        string estadoAtual = "";
        short? sequenciaAtual = null;
        DateTimeOffset? encerradaAtual = null;
        var ganhadores = new List<GanhadorResumo>();

        void FinalizarAtual()
        {
            if (codigoAtual is null) return;
            etapas.Add(new EtapaPremiacaoResumo(
                codigoAtual, ordemAtual, estadoAtual, sequenciaAtual,
                encerradaAtual, ganhadores.ToArray()));
        }

        await using var leitor = await comando.ExecuteReaderAsync(cancelamento);
        while (await leitor.ReadAsync(cancelamento))
        {
            var codigo = leitor.GetString(0);
            if (!string.Equals(codigoAtual, codigo, StringComparison.Ordinal))
            {
                FinalizarAtual();
                ganhadores.Clear();
                codigoAtual = codigo;
                ordemAtual = leitor.GetInt16(1);
                estadoAtual = leitor.GetString(2);
                sequenciaAtual = leitor.IsDBNull(3) ? null : leitor.GetInt16(3);
                encerradaAtual = leitor.IsDBNull(4)
                    ? null
                    : leitor.GetFieldValue<DateTimeOffset>(4);
            }

            if (!leitor.IsDBNull(5))
            {
                ganhadores.Add(new GanhadorResumo(
                    leitor.GetGuid(5),
                    leitor.GetString(6),
                    leitor.GetInt16(7),
                    leitor.GetFieldValue<DateTimeOffset>(8)));
            }
        }

        FinalizarAtual();
        return etapas;
    }
}
