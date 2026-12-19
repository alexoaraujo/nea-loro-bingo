using System.Security.Claims;
using NeaLotoBingo.Dominio.Cartelas;
using NeaLotoBingo.Persistencia.PostgreSQL;

namespace NeaLotoBingo.Api.Cartelas;

public sealed record DistribuirCartelaRequest(string UsuarioSub, short Ordem);

public static class RotasCartelas
{
    public static IEndpointRouteBuilder MapRotasCartelas(this IEndpointRouteBuilder rotas)
    {
        rotas.MapPost("/api/v1/rodadas/{rodadaId:guid}/cartelas", async (
            Guid rodadaId,
            DistribuirCartelaRequest requisicao,
            ClaimsPrincipal usuario,
            RepositorioCartelasPostgreSQL repositorio,
            CancellationToken cancelamento) =>
        {
            if (string.IsNullOrWhiteSpace(requisicao.UsuarioSub) || requisicao.Ordem <= 0)
                return Results.BadRequest(new { mensagem = "Informe usuário e ordem válida para a cartela." });

            var cartela = CartelaDistribuida.Criar(
                Guid.NewGuid(), rodadaId, requisicao.UsuarioSub, requisicao.Ordem,
                GeradorCartela15.Gerar().Numeros, DateTimeOffset.UtcNow);

            try
            {
                await repositorio.DistribuirAsync(cartela, cancelamento);
                return Results.Created(
                    $"/api/v1/rodadas/{rodadaId}/cartelas/{cartela.Id}",
                    new
                    {
                        cartela.Id,
                        cartela.RodadaId,
                        cartela.UsuarioSub,
                        cartela.Ordem,
                        numeros = cartela.Cartela.Numeros,
                        grupos = Enumerable.Range(0, Cartela15.QuantidadeGrupos)
                            .Select(indice => cartela.Cartela.ObterGrupo(indice))
                    });
            }
            catch (KeyNotFoundException erro)
            {
                return Results.NotFound(new { mensagem = erro.Message });
            }
            catch (UnauthorizedAccessException erro)
            {
                return Results.Forbid();
            }
            catch (InvalidOperationException erro)
            {
                return Results.Conflict(new { mensagem = erro.Message });
            }
        })
        .RequireAuthorization("Operador")
        .WithName("DistribuirCartela")
        .WithTags("Cartelas")
        .WithSummary("Gera e distribui cartela 3x5 para participante ativo antes da abertura da rodada.");

        rotas.MapGet("/api/v1/rodadas/{rodadaId:guid}/minhas-cartelas", async (
            Guid rodadaId,
            ClaimsPrincipal usuario,
            RepositorioCartelasPostgreSQL repositorio,
            CancellationToken cancelamento) =>
        {
            var sub = usuario.FindFirst("sub")?.Value;
            if (string.IsNullOrWhiteSpace(sub))
                return Results.Unauthorized();

            var cartelas = await repositorio.ListarDoUsuarioAsync(rodadaId, sub, cancelamento);
            return Results.Ok(new { rodadaId, quantidade = cartelas.Count, cartelas });
        })
        .RequireAuthorization("Jogador")
        .WithName("ListarMinhasCartelas")
        .WithTags("Cartelas")
        .WithSummary("Lista somente as cartelas ativas pertencentes ao usuário autenticado.");

        return rotas;
    }
}
