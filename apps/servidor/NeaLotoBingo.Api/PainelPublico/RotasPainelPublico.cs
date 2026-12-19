using NeaLotoBingo.Persistencia.PostgreSQL;

namespace NeaLotoBingo.Api.PainelPublico;

public static class RotasPainelPublico
{
    public static IEndpointRouteBuilder MapRotasPainelPublico(this IEndpointRouteBuilder rotas)
    {
        rotas.MapGet("/api/v1/painel-publico/rodadas/{rodadaId:guid}", async (
            Guid rodadaId,
            RepositorioPainelPublicoPostgreSQL repositorio,
            CancellationToken cancelamento) =>
        {
            try
            {
                var painel = await repositorio.ObterAsync(rodadaId, cancelamento);
                return Results.Ok(painel);
            }
            catch (KeyNotFoundException)
            {
                return Results.NotFound();
            }
            catch (ArgumentException erro)
            {
                return Results.BadRequest(new { mensagem = erro.Message });
            }
        })
        .AllowAnonymous()
        .WithName("ObterPainelPublico")
        .WithTags("Painel público")
        .WithSummary("Consulta somente bolas, estado, nome da sala e ganhadores de rodada vinculada a sala pública.");

        return rotas;
    }
}
