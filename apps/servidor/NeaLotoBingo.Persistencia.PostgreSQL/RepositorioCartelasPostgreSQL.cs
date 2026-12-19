using NeaLotoBingo.Dominio.Cartelas;
using Npgsql;
using NpgsqlTypes;

namespace NeaLotoBingo.Persistencia.PostgreSQL;

/// <summary>
/// Persiste a distribuição de cartelas sem permitir atribuição a usuário não participante
/// ou alteração do conjunto de cartelas após o início da rodada.
/// </summary>
public sealed class RepositorioCartelasPostgreSQL(NpgsqlDataSource fonteDados)
{
    public async Task DistribuirAsync(
        CartelaDistribuida cartela,
        CancellationToken cancelamento = default)
    {
        ArgumentNullException.ThrowIfNull(cartela);

        await using var conexao = await fonteDados.OpenConnectionAsync(cancelamento);
        await using var transacao = await conexao.BeginTransactionAsync(cancelamento);

        await using (var comandoRodada = new NpgsqlCommand(
            """
            SELECT estado
              FROM rodadas
             WHERE id = @rodada_id
             FOR UPDATE
            """, conexao, transacao))
        {
            comandoRodada.Parameters.AddWithValue("rodada_id", NpgsqlDbType.Uuid, cartela.RodadaId);
            var estado = await comandoRodada.ExecuteScalarAsync(cancelamento);
            if (estado is null)
                throw new KeyNotFoundException("Rodada não encontrada.");
            if (estado is not string estadoTexto || estadoTexto is not ("RASCUNHO" or "PRONTA"))
                throw new InvalidOperationException("A distribuição de cartelas só é permitida antes da abertura da rodada.");
        }

        await using (var comandoParticipante = new NpgsqlCommand(
            """
            SELECT 1
              FROM participantes_rodada
             WHERE rodada_id = @rodada_id
               AND usuario_sub = @usuario_sub
               AND revogado_em_utc IS NULL
             FOR UPDATE
            """, conexao, transacao))
        {
            comandoParticipante.Parameters.AddWithValue("rodada_id", NpgsqlDbType.Uuid, cartela.RodadaId);
            comandoParticipante.Parameters.AddWithValue("usuario_sub", NpgsqlDbType.Varchar, cartela.UsuarioSub);
            if (await comandoParticipante.ExecuteScalarAsync(cancelamento) is null)
                throw new UnauthorizedAccessException("O usuário não possui participação ativa nesta rodada.");
        }

        await using (var comandoCartela = new NpgsqlCommand(
            """
            INSERT INTO cartelas (id, rodada_id, usuario_sub, ordem, estado, criada_em_utc)
            VALUES (@id, @rodada_id, @usuario_sub, @ordem, 'ATIVA', @criada_em_utc)
            """, conexao, transacao))
        {
            comandoCartela.Parameters.AddWithValue("id", NpgsqlDbType.Uuid, cartela.Id);
            comandoCartela.Parameters.AddWithValue("rodada_id", NpgsqlDbType.Uuid, cartela.RodadaId);
            comandoCartela.Parameters.AddWithValue("usuario_sub", NpgsqlDbType.Varchar, cartela.UsuarioSub);
            comandoCartela.Parameters.AddWithValue("ordem", NpgsqlDbType.Smallint, cartela.Ordem);
            comandoCartela.Parameters.AddWithValue("criada_em_utc", NpgsqlDbType.TimestampTz, cartela.CriadaEmUtc);
            await comandoCartela.ExecuteNonQueryAsync(cancelamento);
        }

        await using (var comandoNumero = new NpgsqlCommand(
            """
            INSERT INTO cartela_numeros (cartela_id, posicao, linha, coluna, numero)
            VALUES (@cartela_id, @posicao, @linha, @coluna, @numero)
            """, conexao, transacao))
        {
            var parametroCartela = comandoNumero.Parameters.Add("cartela_id", NpgsqlDbType.Uuid);
            var parametroPosicao = comandoNumero.Parameters.Add("posicao", NpgsqlDbType.Smallint);
            var parametroLinha = comandoNumero.Parameters.Add("linha", NpgsqlDbType.Smallint);
            var parametroColuna = comandoNumero.Parameters.Add("coluna", NpgsqlDbType.Smallint);
            var parametroNumero = comandoNumero.Parameters.Add("numero", NpgsqlDbType.Smallint);
            parametroCartela.Value = cartela.Id;

            short posicao = 0;
            foreach (var item in cartela.Matriz.Posicoes)
            {
                parametroPosicao.Value = posicao++;
                parametroLinha.Value = checked((short)item.Linha);
                parametroColuna.Value = checked((short)item.Coluna);
                parametroNumero.Value = checked((short)item.Numero);
                await comandoNumero.ExecuteNonQueryAsync(cancelamento);
            }
        }

        await transacao.CommitAsync(cancelamento);
    }

    public async Task<IReadOnlyList<CartelaDistribuida>> ListarDoUsuarioAsync(
        Guid rodadaId,
        string usuarioSub,
        CancellationToken cancelamento = default)
    {
        if (rodadaId == Guid.Empty) throw new ArgumentException("Identificador da rodada inválido.", nameof(rodadaId));
        if (string.IsNullOrWhiteSpace(usuarioSub)) throw new ArgumentException("Identificador do usuário obrigatório.", nameof(usuarioSub));

        await using var conexao = await fonteDados.OpenConnectionAsync(cancelamento);
        await using var comando = new NpgsqlCommand(
            """
            SELECT c.id, c.ordem, c.criada_em_utc,
                   n.posicao, n.linha, n.coluna, n.numero
              FROM cartelas c
              JOIN cartela_numeros n ON n.cartela_id = c.id
              JOIN participantes_rodada p
                ON p.rodada_id = c.rodada_id
               AND p.usuario_sub = c.usuario_sub
               AND p.revogado_em_utc IS NULL
             WHERE c.rodada_id = @rodada_id
               AND c.usuario_sub = @usuario_sub
               AND c.estado = 'ATIVA'
             ORDER BY c.ordem, n.posicao
            """, conexao);

        comando.Parameters.AddWithValue("rodada_id", NpgsqlDbType.Uuid, rodadaId);
        comando.Parameters.AddWithValue("usuario_sub", NpgsqlDbType.Varchar, usuarioSub.Trim());

        var cartelas = new List<CartelaDistribuida>();
        Guid? idAtual = null;
        short ordemAtual = 0;
        DateTimeOffset criadaAtual = default;
        var posicoes = new List<PosicaoCartela90>(Cartela90.QuantidadeNumeros);

        void FinalizarAtual()
        {
            if (idAtual is null) return;
            if (posicoes.Count != Cartela90.QuantidadeNumeros)
                throw new InvalidOperationException("Cartela persistida com quantidade de posições inválida.");
            var matriz = new Cartela90(posicoes);
            cartelas.Add(CartelaDistribuida.Criar(
                idAtual.Value, rodadaId, usuarioSub, ordemAtual, matriz, criadaAtual));
        }

        await using var leitor = await comando.ExecuteReaderAsync(cancelamento);
        while (await leitor.ReadAsync(cancelamento))
        {
            var id = leitor.GetGuid(0);
            if (idAtual != id)
            {
                FinalizarAtual();
                posicoes.Clear();
                idAtual = id;
                ordemAtual = leitor.GetInt16(1);
                criadaAtual = leitor.GetFieldValue<DateTimeOffset>(2);
            }

            var posicao = leitor.GetInt16(3);
            if (posicao != posicoes.Count)
                throw new InvalidOperationException("Sequência de posições da cartela inconsistente.");
            posicoes.Add(new PosicaoCartela90(
                leitor.GetInt16(4), leitor.GetInt16(5), leitor.GetInt16(6)));
        }

        FinalizarAtual();
        return cartelas;
    }

    public async Task<IReadOnlyList<CartelaComMarcacoes>> ListarDoUsuarioComMarcacoesAsync(
        Guid rodadaId,
        string usuarioSub,
        CancellationToken cancelamento = default)
    {
        if (rodadaId == Guid.Empty) throw new ArgumentException("Identificador da rodada inválido.", nameof(rodadaId));
        if (string.IsNullOrWhiteSpace(usuarioSub)) throw new ArgumentException("Identificador do usuário obrigatório.", nameof(usuarioSub));

        await using var conexao = await fonteDados.OpenConnectionAsync(cancelamento);
        await using var comando = new NpgsqlCommand(
            """
            SELECT c.id, c.ordem, c.criada_em_utc,
                   n.posicao, n.linha, n.coluna, n.numero,
                   (b.numero IS NOT NULL) AS marcado
              FROM cartelas c
              JOIN cartela_numeros n ON n.cartela_id = c.id
              JOIN participantes_rodada p
                ON p.rodada_id = c.rodada_id
               AND p.usuario_sub = c.usuario_sub
               AND p.revogado_em_utc IS NULL
              LEFT JOIN bolas_sorteadas b
                ON b.rodada_id = c.rodada_id
               AND b.numero = n.numero
             WHERE c.rodada_id = @rodada_id
               AND c.usuario_sub = @usuario_sub
               AND c.estado = 'ATIVA'
             ORDER BY c.ordem, n.posicao
            """, conexao);

        comando.Parameters.AddWithValue("rodada_id", NpgsqlDbType.Uuid, rodadaId);
        comando.Parameters.AddWithValue("usuario_sub", NpgsqlDbType.Varchar, usuarioSub.Trim());

        var cartelas = new List<CartelaComMarcacoes>();
        Guid? idAtual = null;
        short ordemAtual = 0;
        DateTimeOffset criadaAtual = default;
        var posicoes = new List<PosicaoCartela90>(Cartela90.QuantidadeNumeros);
        var marcados = new HashSet<int>();

        void FinalizarAtual()
        {
            if (idAtual is null) return;
            if (posicoes.Count != Cartela90.QuantidadeNumeros)
                throw new InvalidOperationException("Cartela persistida com quantidade de posições inválida.");
            var matriz = new Cartela90(posicoes);
            var distribuida = CartelaDistribuida.Criar(
                idAtual.Value, rodadaId, usuarioSub, ordemAtual, matriz, criadaAtual);
            cartelas.Add(CartelaComMarcacoes.Criar(distribuida, marcados));
        }

        await using var leitor = await comando.ExecuteReaderAsync(cancelamento);
        while (await leitor.ReadAsync(cancelamento))
        {
            var id = leitor.GetGuid(0);
            if (idAtual != id)
            {
                FinalizarAtual();
                posicoes.Clear();
                marcados.Clear();
                idAtual = id;
                ordemAtual = leitor.GetInt16(1);
                criadaAtual = leitor.GetFieldValue<DateTimeOffset>(2);
            }

            var posicao = leitor.GetInt16(3);
            if (posicao != posicoes.Count)
                throw new InvalidOperationException("Sequência de posições da cartela inconsistente.");
            var linha = leitor.GetInt16(4);
            var coluna = leitor.GetInt16(5);
            var numero = leitor.GetInt16(6);
            posicoes.Add(new PosicaoCartela90(linha, coluna, numero));
            if (leitor.GetBoolean(7))
                marcados.Add(numero);
        }

        FinalizarAtual();
        return cartelas;
    }

}
