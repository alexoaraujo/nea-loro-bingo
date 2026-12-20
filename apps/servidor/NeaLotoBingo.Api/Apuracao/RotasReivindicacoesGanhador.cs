using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using NeaLotoBingo.Persistencia.PostgreSQL;

namespace NeaLotoBingo.Api.Apuracao;

public sealed record SolicitarReivindicacaoGanhadorRequest(
    string EtapaCodigo,
    string ChaveIdempotencia);

public static class RotasReivindicacoesGanhador
{
    public static IEndpointRouteBuilder MapRotasReivindicacoesGanhador(this IEndpointRouteBuilder rotas)
    {
        rotas.MapPost("/api/v1/rodadas/{rodadaId:guid}/cartelas/{cartelaId:guid}/reivindicacoes", async (
            Guid rodadaId,
            Guid cartelaId,
            SolicitarReivindicacaoGanhadorRequest requisicao,
            ClaimsPrincipal usuario,
            [FromServices] RepositorioReivindicacoesGanhadorPostgreSQL repositorio,
            CancellationToken cancelamento) =>
        {
            var sub = usuario.FindFirst("sub")?.Value;
            if (string.IsNullOrWhiteSpace(sub))
                return Results.Unauthorized();

            if (string.IsNullOrWhiteSpace(requisicao.EtapaCodigo))
                return Results.BadRequest(new { mensagem = "Informe a etapa de premiação." });

            try
            {
                var resultado = await repositorio.SolicitarAsync(
                    rodadaId, cartelaId, sub,
                    requisicao.EtapaCodigo.Trim().ToUpperInvariant(),
                    requisicao.ChaveIdempotencia,
                    DateTimeOffset.UtcNow, cancelamento);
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
        .WithName("SolicitarReivindicacaoGanhador")
        .WithTags("Apuração")
        .WithSummary("Confirma ou rejeita reivindicação do próprio jogador com base no resultado já apurado pelo servidor.");

        return rotas;
    }
}
