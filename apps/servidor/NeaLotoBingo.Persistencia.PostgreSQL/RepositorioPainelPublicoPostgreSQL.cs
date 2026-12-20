using Npgsql;

namespace NeaLotoBingo.Persistencia.PostgreSQL;

public sealed record BolaPainelPublico(short Numero, short Sequencia, DateTimeOffset OcorridoEmUtc);
public sealed record GanhadorPainelPublico(string NomeExibicao, short SequenciaBola, DateTimeOffset ValidadoEmUtc);
public sealed record EtapaPainelPublico(
    string Codigo,
    short Ordem,
    string Estado,
    short? SequenciaBola,
    DateTimeOffset? EncerradaEmUtc,
    IReadOnlyList<GanhadorPainelPublico> Ganhadores);
public sealed record PainelPublicoResumo(
    Guid RodadaId,
    string NomeSala,
    string EstadoRodada,
    IReadOnlyList<BolaPainelPublico> Bolas,
    IReadOnlyList<EtapaPainelPublico> Etapas,
    ResultadoAcumuladoResumo? Acumulado);

public sealed class RepositorioPainelPublicoPostgreSQL(
    NpgsqlDataSource fonteDados,
    RepositorioApuracaoPostgreSQL apuracao)
{
    public async Task<bool> EhRodadaPublicaAsync(
        Guid rodadaId,
        CancellationToken cancelamento = default)
    {
        if (rodadaId == Guid.Empty)
            return false;

        await using var conexao = await fonteDados.OpenConnectionAsync(cancelamento);
        await using var comando = new NpgsqlCommand(
            """
            SELECT EXISTS (
                SELECT 1
                  FROM rodadas r
                  JOIN salas s ON s.id = r.sala_id
                 WHERE r.id = @rodada
                   AND s.tipo_acesso = 'PUBLICA'
            )
            """, conexao);
        comando.Parameters.AddWithValue("rodada", rodadaId);
        return (bool)(await comando.ExecuteScalarAsync(cancelamento) ?? false);
    }

    public async Task<PainelPublicoResumo> ObterAsync(
        Guid rodadaId,
        CancellationToken cancelamento = default)
    {
        if (rodadaId == Guid.Empty)
            throw new ArgumentException("Identificador da rodada inválido.", nameof(rodadaId));

        string nomeSala;
        string estadoRodada;
        await using (var conexao = await fonteDados.OpenConnectionAsync(cancelamento))
        await using (var comando = new NpgsqlCommand(
            """
            SELECT s.nome, r.estado
              FROM rodadas r
              JOIN salas s ON s.id = r.sala_id
             WHERE r.id = @rodada
               AND s.tipo_acesso = 'PUBLICA'
            """, conexao))
        {
            comando.Parameters.AddWithValue("rodada", rodadaId);
            await using var leitor = await comando.ExecuteReaderAsync(cancelamento);
            if (!await leitor.ReadAsync(cancelamento))
                throw new KeyNotFoundException("Rodada pública não encontrada.");
            nomeSala = leitor.GetString(0);
            estadoRodada = leitor.GetString(1);
        }

        var bolas = new List<BolaPainelPublico>();
        await using (var conexao = await fonteDados.OpenConnectionAsync(cancelamento))
        await using (var comando = new NpgsqlCommand(
            """
            SELECT numero, sequencia, ocorrido_em_utc
              FROM bolas_sorteadas
             WHERE rodada_id = @rodada
             ORDER BY sequencia
            """, conexao))
        {
            comando.Parameters.AddWithValue("rodada", rodadaId);
            await using var leitor = await comando.ExecuteReaderAsync(cancelamento);
            while (await leitor.ReadAsync(cancelamento))
            {
                bolas.Add(new BolaPainelPublico(
                    leitor.GetInt16(0), leitor.GetInt16(1),
                    leitor.GetFieldValue<DateTimeOffset>(2)));
            }
        }

        var etapasInternas = await apuracao.ObterResumoAsync(rodadaId, cancelamento);
        var acumulado = await apuracao.ObterResultadoAcumuladoAsync(rodadaId, cancelamento);
        var etapas = etapasInternas.Select(etapa => new EtapaPainelPublico(
            etapa.Codigo,
            etapa.Ordem,
            etapa.Estado,
            etapa.SequenciaBola,
            etapa.EncerradaEmUtc,
            etapa.Ganhadores.Select(ganhador => new GanhadorPainelPublico(
                ganhador.NomeExibicao,
                ganhador.SequenciaBola,
                ganhador.ValidadoEmUtc)).ToArray()
        )).ToArray();

        return new PainelPublicoResumo(rodadaId, nomeSala, estadoRodada, bolas, etapas, acumulado);
    }
}
