using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using NeaLotoBingo.Dominio.Rodadas;
using NeaLotoBingo.Dominio.Sorteio;
using NeaLotoBingo.Persistencia.PostgreSQL;

namespace NeaLotoBingo.Api.Sorteio;

public sealed record TransicionarRodadaRequest(
    string Estado,
    string Motivo,
    bool CancelamentoAutorizado = false);

public sealed record SortearProximaBolaRequest(string ChaveIdempotencia);

public static class RotasSorteio
{
    public static IEndpointRouteBuilder MapRotasSorteio(this IEndpointRouteBuilder rotas)
    {
        rotas.MapPost("/api/v1/rodadas/{rodadaId:guid}/transicoes", async (
            Guid rodadaId,
            TransicionarRodadaRequest requisicao,
            ClaimsPrincipal usuario,
            [FromServices] RepositorioRodadaPostgreSQL repositorio,
            CancellationToken cancelamento) =>
        {
            var ator = usuario.FindFirst("sub")?.Value;
            if (string.IsNullOrWhiteSpace(ator))
                return Results.Unauthorized();

            if (!Enum.TryParse<EstadoRodada>(requisicao.Estado, true, out var estado)
                || !Enum.IsDefined(estado))
                return Results.BadRequest(new { mensagem = "Estado de rodada inválido." });

            try
            {
                var transicao = await repositorio.TransicionarAsync(
                    rodadaId, estado, requisicao.Motivo, ator,
                    requisicao.CancelamentoAutorizado,
                    DateTimeOffset.UtcNow, cancelamento);
                return Results.Ok(transicao);
            }
            catch (KeyNotFoundException)
            {
                return Results.NotFound();
            }
            catch (ArgumentException erro)
            {
                return Results.BadRequest(new { mensagem = erro.Message });
            }
            catch (InvalidOperationException erro)
            {
                return Results.Conflict(new { mensagem = erro.Message });
            }
        })
        .RequireAuthorization("Operador")
        .WithName("TransicionarRodada")
        .WithTags("Rodadas")
        .WithSummary("Executa transição validada da máquina de estados da rodada.");

        rotas.MapPost("/api/v1/rodadas/{rodadaId:guid}/sorteio/proxima", async (
            Guid rodadaId,
            SortearProximaBolaRequest requisicao,
            [FromServices] ServicoSorteio servico,
            CancellationToken cancelamento) =>
        {
            try
            {
                var evento = await servico.SortearProximaAsync(
                    rodadaId, requisicao.ChaveIdempotencia, cancelamento);
                return Results.Ok(evento);
            }
            catch (KeyNotFoundException)
            {
                return Results.NotFound();
            }
            catch (ArgumentException erro)
            {
                return Results.BadRequest(new { mensagem = erro.Message });
            }
            catch (InvalidOperationException erro)
            {
                return Results.Conflict(new { mensagem = erro.Message });
            }
        })
        .RequireAuthorization("Operador")
        .WithName("SortearProximaBola")
        .WithTags("Sorteio")
        .WithSummary("Sorteia uma bola com aleatoriedade criptográfica e persiste bola, apuração e Outbox antes da resposta.");

        return rotas;
    }
}
