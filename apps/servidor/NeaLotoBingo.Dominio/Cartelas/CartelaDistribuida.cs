namespace NeaLotoBingo.Dominio.Cartelas;

/// <summary>
/// Cartela distribuída a um participante. A matriz 3x9 é a estrutura lógica;
/// a visão 3x5 é derivada dos mesmos 15 números, sem duplicar a cartela.
/// </summary>
public sealed record CartelaDistribuida(
    Guid Id,
    Guid RodadaId,
    string UsuarioSub,
    short Ordem,
    Cartela90 Matriz,
    DateTimeOffset CriadaEmUtc)
{
    public Cartela15 Cartela => Matriz.Compacta3x5;

    public static CartelaDistribuida Criar(
        Guid id,
        Guid rodadaId,
        string usuarioSub,
        short ordem,
        Cartela90 matriz,
        DateTimeOffset criadaEmUtc)
    {
        if (id == Guid.Empty) throw new ArgumentException("Identificador da cartela inválido.", nameof(id));
        if (rodadaId == Guid.Empty) throw new ArgumentException("Identificador da rodada inválido.", nameof(rodadaId));
        if (string.IsNullOrWhiteSpace(usuarioSub)) throw new ArgumentException("Identificador do usuário obrigatório.", nameof(usuarioSub));
        if (ordem <= 0) throw new ArgumentOutOfRangeException(nameof(ordem));
        ArgumentNullException.ThrowIfNull(matriz);
        return new CartelaDistribuida(id, rodadaId, usuarioSub.Trim(), ordem, matriz, criadaEmUtc);
    }
}
