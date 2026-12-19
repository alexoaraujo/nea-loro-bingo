using NeaLotoBingo.Dominio.Jogadores;
using Npgsql;
using NpgsqlTypes;

namespace NeaLotoBingo.Persistencia.PostgreSQL;

public sealed class RepositorioJogadoresPostgreSQL(NpgsqlDataSource fonteDados)
{
    public async Task<PerfilJogador> SalvarPerfilAsync(
        string usuarioSub,
        string nomeExibicao,
        DateTimeOffset agoraUtc,
        CancellationToken cancelamento = default)
    {
        var perfil = PerfilJogador.Criar(usuarioSub, nomeExibicao, agoraUtc);
        await using var conexao = await fonteDados.OpenConnectionAsync(cancelamento);
        await using var comando = new NpgsqlCommand(
            """
            INSERT INTO jogadores (usuario_sub, nome_exibicao, criado_em_utc, atualizado_em_utc)
            VALUES (@usuario_sub, @nome_exibicao, @agora_utc, @agora_utc)
            ON CONFLICT (usuario_sub) DO UPDATE
                SET nome_exibicao = EXCLUDED.nome_exibicao,
                    atualizado_em_utc = EXCLUDED.atualizado_em_utc
            RETURNING usuario_sub, nome_exibicao, criado_em_utc, atualizado_em_utc
            """, conexao);

        comando.Parameters.AddWithValue("usuario_sub", NpgsqlDbType.Varchar, perfil.UsuarioSub);
        comando.Parameters.AddWithValue("nome_exibicao", NpgsqlDbType.Varchar, perfil.NomeExibicao);
        comando.Parameters.AddWithValue("agora_utc", NpgsqlDbType.TimestampTz, agoraUtc);

        await using var leitor = await comando.ExecuteReaderAsync(cancelamento);
        if (!await leitor.ReadAsync(cancelamento))
            throw new InvalidOperationException("Não foi possível persistir o perfil do jogador.");

        return new PerfilJogador(
            leitor.GetString(0),
            leitor.GetString(1),
            leitor.GetFieldValue<DateTimeOffset>(2),
            leitor.GetFieldValue<DateTimeOffset>(3));
    }

    public async Task<PerfilJogador?> ObterPerfilAsync(
        string usuarioSub,
        CancellationToken cancelamento = default)
    {
        if (string.IsNullOrWhiteSpace(usuarioSub))
            throw new ArgumentException("Identificador do usuário obrigatório.", nameof(usuarioSub));

        await using var conexao = await fonteDados.OpenConnectionAsync(cancelamento);
        await using var comando = new NpgsqlCommand(
            """
            SELECT usuario_sub, nome_exibicao, criado_em_utc, atualizado_em_utc
              FROM jogadores
             WHERE usuario_sub = @usuario_sub
            """, conexao);
        comando.Parameters.AddWithValue("usuario_sub", NpgsqlDbType.Varchar, usuarioSub.Trim());

        await using var leitor = await comando.ExecuteReaderAsync(cancelamento);
        if (!await leitor.ReadAsync(cancelamento))
            return null;

        return new PerfilJogador(
            leitor.GetString(0),
            leitor.GetString(1),
            leitor.GetFieldValue<DateTimeOffset>(2),
            leitor.GetFieldValue<DateTimeOffset>(3));
    }
}
