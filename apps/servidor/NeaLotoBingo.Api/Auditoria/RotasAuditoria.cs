using NeaLotoBingo.Persistencia.PostgreSQL;
using Microsoft.AspNetCore.Mvc;

namespace NeaLotoBingo.Api.Auditoria;

public static class RotasAuditoria
{
    public static IEndpointRouteBuilder MapRotasAuditoria(this IEndpointRouteBuilder rotas)
    {
        rotas.MapGet("/api/v1/auditoria/rodadas/{rodadaId:guid}/marcacoes-manuais", async (
            Guid rodadaId,
            int? limite,
            [FromServices] RepositorioMarcacoesManuaisPostgreSQL repositorio,
            CancellationToken cancelamento) =>
        {
            try
            {
                var registros = await repositorio.ListarAuditoriaAsync(
                    rodadaId, limite ?? 200, cancelamento);
                return Results.Ok(new {
                    rodadaId,
                    quantidade = registros.Count,
                    registros
                });
            }
            catch (ArgumentException erro)
            {
                return Results.BadRequest(new { mensagem = erro.Message });
            }
        })
        .RequireAuthorization("Auditor")
        .WithName("ListarAuditoriaMarcacoesManuais")
        .WithTags("Auditoria")
        .WithSummary("Auditor consulta solicitações aceitas/rejeitadas sem expor chaves de idempotência.");


        rotas.MapGet("/api/v1/auditoria/rodadas/{rodadaId:guid}/reivindicacoes", async (
            Guid rodadaId,
            int? limite,
            [FromServices] RepositorioReivindicacoesGanhadorPostgreSQL repositorio,
            CancellationToken cancelamento) =>
        {
            try
            {
                var registros = await repositorio.ListarAuditoriaAsync(
                    rodadaId, limite ?? 200, cancelamento);
                return Results.Ok(new {
                    rodadaId,
                    quantidade = registros.Count,
                    registros
                });
            }
            catch (ArgumentException erro)
            {
                return Results.BadRequest(new { mensagem = erro.Message });
            }
        })
        .RequireAuthorization("Auditor")
        .WithName("ListarAuditoriaReivindicacoes")
        .WithTags("Auditoria")
        .WithSummary("Auditor consulta reivindicações confirmadas/rejeitadas sem expor chaves de idempotência.");

        rotas.MapGet("/api/v1/auditoria/salas/{salaId:guid}/eventos", async (
            Guid salaId,
            int? limite,
            [FromServices] RepositorioSalasPostgreSQL repositorio,
            CancellationToken cancelamento) =>
        {
            try
            {
                var eventos = await repositorio.ListarAuditoriaAsync(
                    salaId, limite ?? 200, cancelamento);
                return Results.Ok(new
                {
                    salaId,
                    quantidade = eventos.Count,
                    eventos
                });
            }
            catch (ArgumentException erro)
            {
                return Results.BadRequest(new { mensagem = erro.Message });
            }
        })
        .RequireAuthorization("Auditor")
        .WithName("ListarAuditoriaAlteracoesSala")
        .WithTags("Auditoria")
        .WithSummary("Auditor consulta alterações de estado das salas, com ator, estado anterior/novo e data.");

        return rotas;
    }
}
