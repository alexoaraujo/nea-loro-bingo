namespace NeaLotoBingo.Dominio.Jogadores;

/// <summary>Perfil público mínimo do jogador, separado das credenciais do provedor de identidade.</summary>
public sealed record PerfilJogador(
    string UsuarioSub,
    string NomeExibicao,
    DateTimeOffset CriadoEmUtc,
    DateTimeOffset AtualizadoEmUtc)
{
    public static PerfilJogador Criar(
        string usuarioSub,
        string nomeExibicao,
        DateTimeOffset agoraUtc)
    {
        if (string.IsNullOrWhiteSpace(usuarioSub))
            throw new ArgumentException("Identificador do usuário obrigatório.", nameof(usuarioSub));
        if (string.IsNullOrWhiteSpace(nomeExibicao))
            throw new ArgumentException("Nome de exibição obrigatório.", nameof(nomeExibicao));

        var nome = nomeExibicao.Trim();
        if (nome.Length > 100)
            throw new ArgumentOutOfRangeException(nameof(nomeExibicao), "O nome de exibição deve ter até 100 caracteres.");

        return new PerfilJogador(usuarioSub.Trim(), nome, agoraUtc, agoraUtc);
    }
}
