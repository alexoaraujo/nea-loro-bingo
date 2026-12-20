using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using NeaLotoBingo.Persistencia.PostgreSQL;

namespace NeaLotoBingo.Api.Rodadas;

public sealed record CriarAgendamentoRodadaRequest(string ProgramadaPara);
public sealed record ReagendarRodadaRequest(string ProgramadaPara);

public static class RotasAgendamentoRodadas
{
    public static IEndpointRouteBuilder MapRotasAgendamentoRodadas(this IEndpointRouteBuilder rotas)
    {
        rotas.MapPost("/api/v1/rodadas/{rodadaId:guid}/agendamento", async (
            Guid rodadaId,
            CriarAgendamentoRodadaRequest requisicao,
            ClaimsPrincipal usuario,
            [FromServices] RepositorioAgendamentoRodadaPostgreSQL repositorio,
            CancellationToken cancelamento) =>
        {
            var ator = usuario.FindFirst("sub")?.Value;
            if (string.IsNullOrWhiteSpace(ator)) return Results.Unauthorized();
            if (!TentarLerDataComFuso(requisicao.ProgramadaPara, out var horario))
                return Results.BadRequest(new { mensagem = "Informe data/hora ISO 8601 com fuso explícito, por exemplo 2026-12-20T15:30:00-03:00." });

            try
            {
                var agendamento = await repositorio.CriarAsync(
                    rodadaId, horario, ator, DateTimeOffset.UtcNow, cancelamento);
                return Results.Created($"/api/v1/rodadas/{rodadaId}/agendamento", agendamento);
            }
            catch (KeyNotFoundException) { return Results.NotFound(); }
            catch (ArgumentException erro) { return Results.BadRequest(new { mensagem = erro.Message }); }
            catch (InvalidOperationException erro) { return Results.Conflict(new { mensagem = erro.Message }); }
        })
        .RequireAuthorization("Operador")
        .WithName("AgendarRodada")
        .WithTags("Agendamento")
        .WithSummary("Agenda abertura pontual da rodada; não inicia o sorteio automaticamente.");

        rotas.MapGet("/api/v1/agendamentos", async (
            string? estado,
            string? de,
            string? ate,
            int? pagina,
            int? tamanho,
            [FromServices] RepositorioAgendamentoRodadaPostgreSQL repositorio,
            CancellationToken cancelamento) =>
        {
            DateTimeOffset? inicio = null;
            DateTimeOffset? fim = null;
            if (de is not null)
            {
                if (!TentarLerDataComFuso(de, out var dataInicio))
                    return Results.BadRequest(new { mensagem = "O filtro 'de' deve usar ISO 8601 com fuso explícito." });
                inicio = dataInicio;
            }
            if (ate is not null)
            {
                if (!TentarLerDataComFuso(ate, out var dataFim))
                    return Results.BadRequest(new { mensagem = "O filtro 'ate' deve usar ISO 8601 com fuso explícito." });
                fim = dataFim;
            }

            try
            {
                var resultado = await repositorio.ListarAsync(
                    estado, inicio, fim, pagina ?? 1, tamanho ?? 20, cancelamento);
                return Results.Ok(resultado);
            }
            catch (ArgumentException erro)
            {
                return Results.BadRequest(new { mensagem = erro.Message });
            }
        })
        .RequireAuthorization("Operador")
        .WithName("ListarAgendamentos")
        .WithTags("Agendamento")
        .WithSummary("Lista agendamentos com filtros por estado e período e paginação.");

        rotas.MapGet("/api/v1/rodadas/{rodadaId:guid}/agendamento", async (
            Guid rodadaId,
            [FromServices] RepositorioAgendamentoRodadaPostgreSQL repositorio,
            CancellationToken cancelamento) =>
        {
            var agendamento = await repositorio.ObterPorRodadaAsync(rodadaId, cancelamento);
            return agendamento is null ? Results.NotFound() : Results.Ok(agendamento);
        })
        .RequireAuthorization("Operador")
        .WithName("ConsultarAgendamentoRodada")
        .WithTags("Agendamento");

        rotas.MapPut("/api/v1/rodadas/{rodadaId:guid}/agendamento", async (
            Guid rodadaId,
            ReagendarRodadaRequest requisicao,
            ClaimsPrincipal usuario,
            [FromServices] RepositorioAgendamentoRodadaPostgreSQL repositorio,
            CancellationToken cancelamento) =>
        {
            var ator = usuario.FindFirst("sub")?.Value;
            if (string.IsNullOrWhiteSpace(ator)) return Results.Unauthorized();
            if (!TentarLerDataComFuso(requisicao.ProgramadaPara, out var horario))
                return Results.BadRequest(new { mensagem = "Informe data/hora ISO 8601 com fuso explícito." });

            try
            {
                return Results.Ok(await repositorio.ReagendarAsync(
                    rodadaId, horario, ator, DateTimeOffset.UtcNow, cancelamento));
            }
            catch (KeyNotFoundException) { return Results.NotFound(); }
            catch (ArgumentException erro) { return Results.BadRequest(new { mensagem = erro.Message }); }
            catch (InvalidOperationException erro) { return Results.Conflict(new { mensagem = erro.Message }); }
        })
        .RequireAuthorization("Operador")
        .WithName("ReagendarRodada")
        .WithTags("Agendamento");

        rotas.MapDelete("/api/v1/rodadas/{rodadaId:guid}/agendamento", async (
            Guid rodadaId,
            ClaimsPrincipal usuario,
            [FromServices] RepositorioAgendamentoRodadaPostgreSQL repositorio,
            CancellationToken cancelamento) =>
        {
            var ator = usuario.FindFirst("sub")?.Value;
            if (string.IsNullOrWhiteSpace(ator)) return Results.Unauthorized();
            try
            {
                var cancelado = await repositorio.CancelarAsync(
                    rodadaId, ator, DateTimeOffset.UtcNow, cancelamento);
                return cancelado ? Results.NoContent() : Results.NotFound();
            }
            catch (ArgumentException erro) { return Results.BadRequest(new { mensagem = erro.Message }); }
            catch (InvalidOperationException erro) { return Results.Conflict(new { mensagem = erro.Message }); }
        })
        .RequireAuthorization("Operador")
        .WithName("CancelarAgendamentoRodada")
        .WithTags("Agendamento");

        return rotas;
    }

    private static bool TentarLerDataComFuso(string? valor, out DateTimeOffset horario)
    {
        horario = default;
        if (string.IsNullOrWhiteSpace(valor)) return false;
        var texto = valor.Trim();
        var possuiFuso = texto.EndsWith("Z", StringComparison.OrdinalIgnoreCase)
            || (texto.Length >= 6
                && (texto[^6] == '+' || texto[^6] == '-')
                && texto[^3] == ':');
        return possuiFuso && DateTimeOffset.TryParse(
            texto, CultureInfo.InvariantCulture, DateTimeStyles.None, out horario);
    }
}
