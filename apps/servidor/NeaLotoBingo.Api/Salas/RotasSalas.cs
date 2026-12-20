using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using NeaLotoBingo.Persistencia.PostgreSQL;

namespace NeaLotoBingo.Api.Salas;

public sealed record AlterarEstadoSalaRequest(string Estado);

public sealed record CriarSalaRequest(
    string Nome,
    string? Descricao,
    string TipoAcesso,
    short CapacidadeJogadores);

public static class RotasSalas
{
    public static IEndpointRouteBuilder MapRotasSalas(this IEndpointRouteBuilder rotas)
    {
        rotas.MapPost("/api/v1/salas", async (
            CriarSalaRequest requisicao,
            ClaimsPrincipal usuario,
            IServiceProvider servicos,
            CancellationToken cancelamento) =>
        {
            var criador = usuario.FindFirst("sub")?.Value;
            if (string.IsNullOrWhiteSpace(criador))
                return Results.Unauthorized();

            var repositorio = servicos.GetService<RepositorioSalasPostgreSQL>();
            if (repositorio is null)
                return Results.Json(new { mensagem = "Persistência não configurada." },
                    statusCode: StatusCodes.Status503ServiceUnavailable);

            if (string.IsNullOrWhiteSpace(requisicao.TipoAcesso))
                return Results.BadRequest(new { mensagem = "Informe o tipo de acesso da sala." });

            try
            {
                var sala = await repositorio.CriarAsync(
                    requisicao.Nome, requisicao.Descricao,
                    requisicao.TipoAcesso.Trim().ToUpperInvariant(),
                    requisicao.CapacidadeJogadores, criador,
                    DateTimeOffset.UtcNow, cancelamento);
                return Results.Created("/api/v1/salas", sala);
            }
            catch (ArgumentException erro)
            {
                return Results.BadRequest(new { mensagem = erro.Message });
            }
        })
        .RequireAuthorization("Operador")
        .WithName("CriarSala")
        .WithTags("Salas")
        .WithSummary("Cria sala pública ou privada com capacidade limitada.");


        rotas.MapPut("/api/v1/salas/{salaId:guid}/estado", async (
            Guid salaId,
            AlterarEstadoSalaRequest requisicao,
            ClaimsPrincipal usuario,
            IServiceProvider servicos,
            CancellationToken cancelamento) =>
        {
            var ator = usuario.FindFirst("sub")?.Value;
            if (string.IsNullOrWhiteSpace(ator))
                return Results.Unauthorized();

            var repositorio = servicos.GetService<RepositorioSalasPostgreSQL>();
            if (repositorio is null)
                return Results.Json(new { mensagem = "Persistência não configurada." },
                    statusCode: StatusCodes.Status503ServiceUnavailable);

            if (string.IsNullOrWhiteSpace(requisicao.Estado))
                return Results.BadRequest(new { mensagem = "Informe o estado da sala." });

            try
            {
                var sala = await repositorio.AlterarEstadoAsync(
                    salaId, requisicao.Estado.Trim().ToUpperInvariant(),
                    ator, DateTimeOffset.UtcNow, cancelamento);
                return Results.Ok(sala);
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
        .WithName("AlterarEstadoSala")
        .WithTags("Salas")
        .WithSummary("Ativa ou inativa sala; impede inativação enquanto houver rodada não concluída/cancelada.");

        rotas.MapGet("/api/v1/salas", async (
            ClaimsPrincipal usuario,
            IServiceProvider servicos,
            CancellationToken cancelamento) =>
        {
            var repositorio = servicos.GetService<RepositorioSalasPostgreSQL>();
            if (repositorio is null)
                return Results.Json(new { mensagem = "Persistência não configurada." },
                    statusCode: StatusCodes.Status503ServiceUnavailable);

            var operador = usuario.IsInRole("administrador") || usuario.IsInRole("operador");
            var salas = await repositorio.ListarAsync(
                incluirPrivadas: operador,
                incluirInativas: operador,
                cancelamento);
            return Results.Ok(new { quantidade = salas.Count, salas });
        })
        .RequireAuthorization("Jogador")
        .WithName("ListarSalas")
        .WithTags("Salas")
        .WithSummary("Lista salas públicas ativas; operador também pode consultar salas privadas e inativas.");

        rotas.MapGet("/api/v1/salas/{salaId:guid}/rodadas", async (
            Guid salaId,
            ClaimsPrincipal usuario,
            IServiceProvider servicos,
            CancellationToken cancelamento) =>
        {
            var repositorio = servicos.GetService<RepositorioSalasPostgreSQL>();
            if (repositorio is null)
                return Results.Json(new { mensagem = "Persistência não configurada." },
                    statusCode: StatusCodes.Status503ServiceUnavailable);

            var operador = usuario.IsInRole("administrador") || usuario.IsInRole("operador");
            var rodadas = await repositorio.ListarRodadasAsync(salaId, operador, cancelamento);
            return Results.Ok(new { salaId, quantidade = rodadas.Count, rodadas });
        })
        .RequireAuthorization("Jogador")
        .WithName("ListarRodadasDaSala")
        .WithTags("Salas")
        .WithSummary("Lista rodadas da sala respeitando sua visibilidade.");


        rotas.MapPost("/api/v1/rodadas/{rodadaId:guid}/participantes/entrada", async (
            Guid rodadaId,
            ClaimsPrincipal usuario,
            [FromServices] RepositorioParticipacaoRodadaPostgreSQL participacoes,
            CancellationToken cancelamento) =>
        {
            var sub = usuario.FindFirst("sub")?.Value;
            if (string.IsNullOrWhiteSpace(sub))
                return Results.Unauthorized();

            try
            {
                await participacoes.AssociarAsync(
                    rodadaId, sub, sub, DateTimeOffset.UtcNow,
                    cancelamento, exigirSalaPublica: true);
                return Results.NoContent();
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
        .RequireAuthorization("Jogador")
        .WithName("EntrarEmRodadaPublica")
        .WithTags("Participantes")
        .WithSummary("Permite ao próprio jogador entrar em rodada de sala pública antes da abertura, respeitando capacidade.");

        rotas.MapPost("/api/v1/salas/{salaId:guid}/rodadas", async (
            Guid salaId,
            ClaimsPrincipal usuario,
            IServiceProvider servicos,
            CancellationToken cancelamento) =>
        {
            var ator = usuario.FindFirst("sub")?.Value;
            if (string.IsNullOrWhiteSpace(ator))
                return Results.Unauthorized();

            var repositorio = servicos.GetService<RepositorioRodadaPostgreSQL>();
            if (repositorio is null)
                return Results.Json(new { mensagem = "Persistência não configurada." },
                    statusCode: StatusCodes.Status503ServiceUnavailable);

            try
            {
                var rodadaId = await repositorio.CriarNaSalaAsync(
                    salaId, ator, DateTimeOffset.UtcNow, cancelamento);
                return Results.Created(
                    $"/api/v1/salas/{salaId}/rodadas",
                    new { rodadaId, salaId, estado = "RASCUNHO" });
            }
            catch (KeyNotFoundException)
            {
                return Results.NotFound();
            }
            catch (InvalidOperationException erro)
            {
                return Results.Conflict(new { mensagem = erro.Message });
            }
        })
        .RequireAuthorization("Operador")
        .WithName("CriarRodadaNaSala")
        .WithTags("Salas")
        .WithSummary("Cria rodada em sala ativa; somente administrador ou operador.");

        return rotas;
    }
}
