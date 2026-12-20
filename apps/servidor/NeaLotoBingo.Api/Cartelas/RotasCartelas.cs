using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using NeaLotoBingo.Dominio.Cartelas;
using NeaLotoBingo.Persistencia.PostgreSQL;
using Npgsql;

namespace NeaLotoBingo.Api.Cartelas;

public sealed record DistribuirCartelaRequest(string UsuarioSub, short Ordem);

public static class RotasCartelas
{
    public static IEndpointRouteBuilder MapRotasCartelas(this IEndpointRouteBuilder rotas)
    {
        rotas.MapPost("/api/v1/rodadas/{rodadaId:guid}/cartelas", async (
            Guid rodadaId,
            DistribuirCartelaRequest requisicao,
            [FromServices] RepositorioCartelasPostgreSQL repositorio,
            CancellationToken cancelamento) =>
        {
            if (string.IsNullOrWhiteSpace(requisicao.UsuarioSub) || requisicao.Ordem <= 0)
                return Results.BadRequest(new { mensagem = "Informe usuário e ordem válida para a cartela." });

            var cartela = CartelaDistribuida.Criar(
                Guid.NewGuid(), rodadaId, requisicao.UsuarioSub, requisicao.Ordem,
                GeradorCartela15.GerarCartela90(), DateTimeOffset.UtcNow);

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
                        matriz3x9 = cartela.Matriz.Matriz3x9,
                        grupos = Enumerable.Range(0, Cartela15.QuantidadeGrupos)
                            .Select(indice => cartela.Cartela.ObterGrupo(indice))
                    });
            }
            catch (KeyNotFoundException erro)
            {
                return Results.NotFound(new { mensagem = erro.Message });
            }
            catch (UnauthorizedAccessException)
            {
                return Results.Forbid();
            }
            catch (InvalidOperationException erro)
            {
                return Results.Conflict(new { mensagem = erro.Message });
            }
            catch (PostgresException erro) when (erro.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                return Results.Conflict(new { mensagem = "Já existe uma cartela com essa ordem para o jogador nesta rodada." });
            }
        })
        .RequireAuthorization("Operador")
        .WithName("DistribuirCartela")
        .WithTags("Cartelas")
        .WithSummary("Gera e distribui cartela tradicional 3x9, com visão compacta 3x5, para participante ativo antes da abertura.");

        rotas.MapGet("/api/v1/rodadas/{rodadaId:guid}/minhas-cartelas", async (
            Guid rodadaId,
            ClaimsPrincipal usuario,
            [FromServices] RepositorioParticipacaoRodadaPostgreSQL participacoes,
            [FromServices] RepositorioCartelasPostgreSQL repositorio,
            CancellationToken cancelamento) =>
        {
            var sub = usuario.FindFirst("sub")?.Value;
            if (string.IsNullOrWhiteSpace(sub))
                return Results.Unauthorized();
            if (!await participacoes.UsuarioParticipaAsync(rodadaId, sub, cancelamento))
                return Results.Forbid();

            var cartelas = await repositorio.ListarDoUsuarioComMarcacoesAsync(rodadaId, sub, cancelamento);
            return Results.Ok(new { rodadaId, quantidade = cartelas.Count, cartelas });
        })
        .RequireAuthorization("Jogador")
        .WithName("ListarMinhasCartelas")
        .WithTags("Cartelas")
        .WithSummary("Lista as cartelas do usuário com marcações calculadas pelas bolas persistidas.");

        return rotas;
    }
}
