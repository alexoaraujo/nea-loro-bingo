using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using NeaLotoBingo.Persistencia.PostgreSQL;

namespace NeaLotoBingo.Api.Cartelas;

public sealed record SolicitarMarcacaoManualRequest(
    int Numero,
    string ChaveIdempotencia);

public static class RotasMarcacoesManuais
{
    public static IEndpointRouteBuilder MapRotasMarcacoesManuais(this IEndpointRouteBuilder rotas)
    {
        rotas.MapPost("/api/v1/rodadas/{rodadaId:guid}/cartelas/{cartelaId:guid}/marcacoes", async (
            Guid rodadaId,
            Guid cartelaId,
            SolicitarMarcacaoManualRequest requisicao,
            ClaimsPrincipal usuario,
            [FromServices] RepositorioMarcacoesManuaisPostgreSQL repositorio,
            CancellationToken cancelamento) =>
        {
            var sub = usuario.FindFirst("sub")?.Value;
            if (string.IsNullOrWhiteSpace(sub))
                return Results.Unauthorized();

            try
            {
                var resultado = await repositorio.SolicitarAsync(
                    rodadaId, cartelaId, sub, requisicao.Numero,
                    requisicao.ChaveIdempotencia, DateTimeOffset.UtcNow, cancelamento);
                return Results.Ok(resultado);
            }
            catch (KeyNotFoundException)
            {
                return Results.NotFound();
            }
            catch (UnauthorizedAccessException)
            {
                return Results.Forbid();
            }
            catch (ArgumentException erro)
            {
                return Results.BadRequest(new { mensagem = erro.Message });
            }
        })
        .RequireAuthorization("Jogador")
        .WithName("SolicitarMarcacaoManual")
        .WithTags("Cartelas")
        .WithSummary("Registra solicitação manual; o servidor aceita somente número pertencente à cartela e já sorteado.");

        return rotas;
    }
}
