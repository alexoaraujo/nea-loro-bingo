using NeaLotoBingo.Persistencia.PostgreSQL;

namespace NeaLotoBingo.Api.TempoReal;

public interface IValidadorRodadaPublica
{
    Task<bool> EhRodadaPublicaAsync(Guid rodadaId, CancellationToken cancelamento = default);
}

public sealed class ValidadorRodadaPublica(
    RepositorioPainelPublicoPostgreSQL repositorio) : IValidadorRodadaPublica
{
    public Task<bool> EhRodadaPublicaAsync(
        Guid rodadaId,
        CancellationToken cancelamento = default) =>
        repositorio.EhRodadaPublicaAsync(rodadaId, cancelamento);
}
