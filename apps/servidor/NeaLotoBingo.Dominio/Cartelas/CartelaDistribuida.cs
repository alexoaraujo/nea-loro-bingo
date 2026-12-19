using NeaLotoBingo.Dominio.Cartelas;

namespace NeaLotoBingo.Dominio.Cartelas;

/// <summary>Representa uma cartela atribuída a um participante em uma rodada.</summary>
public sealed record CartelaDistribuida(
    Guid Id,
    Guid RodadaId,
    string UsuarioSub,
    short Ordem,
    Cartela15 Cartela,
    DateTimeOffset CriadaEmUtc)
{
    public static CartelaDistribuida Criar(
        Guid id,
        Guid rodadaId,
        string usuarioSub,
        short ordem,
        IEnumerable<int> numeros,
        DateTimeOffset criadaEmUtc)
    {
        if (id == Guid.Empty) throw new ArgumentException("Identificador da cartela inválido.", nameof(id));
        if (rodadaId == Guid.Empty) throw new ArgumentException("Identificador da rodada inválido.", nameof(rodadaId));
        if (string.IsNullOrWhiteSpace(usuarioSub)) throw new ArgumentException("Identificador do usuário obrigatório.", nameof(usuarioSub));
        if (ordem <= 0) throw new ArgumentOutOfRangeException(nameof(ordem));
        return new CartelaDistribuida(id, rodadaId, usuarioSub.Trim(), ordem,
            new Cartela15(numeros), criadaEmUtc);
    }
}
