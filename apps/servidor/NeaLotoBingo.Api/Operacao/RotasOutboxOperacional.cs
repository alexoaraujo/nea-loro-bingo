using NeaLotoBingo.Persistencia.PostgreSQL.Outbox;
using Microsoft.AspNetCore.Mvc;

namespace NeaLotoBingo.Api.Operacao;

public sealed record ReativarOutboxRequest(string Motivo);

public static class RotasOutboxOperacional
{
    public static IEndpointRouteBuilder MapRotasOutboxOperacional(this IEndpointRouteBuilder rotas)
    {
        var grupo = rotas.MapGroup("/api/v1/operacao/outbox")
            .RequireAuthorization("Administrador")
            .WithTags("Operação");

        grupo.MapGet("/resumo", async (
            [FromServices] RepositorioOutboxPostgreSQL repositorio,
            CancellationToken cancelamento) =>
        {
            var resumo = await repositorio.ObterResumoOperacionalAsync(
                DateTimeOffset.UtcNow, cancelamento);
            return Results.Ok(resumo);
        })
        .WithName("ConsultarResumoOperacionalOutbox")
        .WithSummary("Administrador consulta backlog, idade, latência P95, tentativas, reservas expiradas e falhas da Outbox.");

        grupo.MapGet("/falhas-permanentes", async (
            int? limite,
            [FromServices] RepositorioOutboxPostgreSQL repositorio,
            CancellationToken cancelamento) =>
        {
            try
            {
                var falhas = await repositorio.ListarFalhasPermanentesAsync(
                    limite ?? 100, cancelamento);
                return Results.Ok(new { quantidade = falhas.Count, falhas });
            }
            catch (ArgumentOutOfRangeException erro)
            {
                return Results.BadRequest(new { mensagem = erro.Message });
            }
        })
        .WithName("ListarFalhasPermanentesOutbox")
        .WithSummary("Administrador consulta mensagens que atingiram o limite de tentativas.");

        grupo.MapPost("/{mensagemId:guid}/reativacoes", async (
            Guid mensagemId,
            ReativarOutboxRequest requisicao,
            System.Security.Claims.ClaimsPrincipal usuario,
            [FromServices] RepositorioOutboxPostgreSQL repositorio,
            CancellationToken cancelamento) =>
        {
            var ator = usuario.FindFirst("sub")?.Value;
            if (string.IsNullOrWhiteSpace(ator))
                return Results.Unauthorized();

            try
            {
                var reativada = await repositorio.ReativarFalhaPermanenteAsync(
                    mensagemId, ator, requisicao.Motivo,
                    DateTimeOffset.UtcNow, cancelamento);
                return reativada ? Results.NoContent() : Results.NotFound();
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
        .WithName("ReativarFalhaPermanenteOutbox")
        .WithSummary("Administrador reativa uma mensagem terminal com motivo obrigatório e registro imutável.");

        grupo.MapGet("/{mensagemId:guid}/reativacoes", async (
            Guid mensagemId,
            [FromServices] RepositorioOutboxPostgreSQL repositorio,
            CancellationToken cancelamento) =>
        {
            var registros = await repositorio.ListarReprocessamentosAsync(
                mensagemId, cancelamento);
            return Results.Ok(new { quantidade = registros.Count, registros });
        })
        .WithName("ListarReativacoesOutbox")
        .WithSummary("Administrador consulta a trilha imutável de reativações de uma mensagem.");

        return rotas;
    }
}
