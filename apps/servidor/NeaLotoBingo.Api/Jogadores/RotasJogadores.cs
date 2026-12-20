using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using NeaLotoBingo.Persistencia.PostgreSQL;

namespace NeaLotoBingo.Api.Jogadores;

public sealed record AtualizarPerfilJogadorRequest(string NomeExibicao);

public static class RotasJogadores
{
    public static IEndpointRouteBuilder MapRotasJogadores(this IEndpointRouteBuilder rotas)
    {
        rotas.MapPut("/api/v1/jogadores/meu-perfil", async (
            AtualizarPerfilJogadorRequest requisicao,
            ClaimsPrincipal usuario,
            [FromServices] RepositorioJogadoresPostgreSQL repositorio,
            CancellationToken cancelamento) =>
        {
            var sub = usuario.FindFirst("sub")?.Value;
            if (string.IsNullOrWhiteSpace(sub))
                return Results.Unauthorized();

            try
            {
                var perfil = await repositorio.SalvarPerfilAsync(
                    sub, requisicao.NomeExibicao, DateTimeOffset.UtcNow, cancelamento);
                return Results.Ok(perfil);
            }
            catch (ArgumentException erro)
            {
                return Results.BadRequest(new { mensagem = erro.Message });
            }
        })
        .RequireAuthorization("Jogador")
        .WithName("AtualizarMeuPerfilJogador")
        .WithTags("Jogadores")
        .WithSummary("Cria ou atualiza o perfil público do usuário autenticado.");

        rotas.MapGet("/api/v1/jogadores/meu-perfil", async (
            ClaimsPrincipal usuario,
            [FromServices] RepositorioJogadoresPostgreSQL repositorio,
            CancellationToken cancelamento) =>
        {
            var sub = usuario.FindFirst("sub")?.Value;
            if (string.IsNullOrWhiteSpace(sub))
                return Results.Unauthorized();

            var perfil = await repositorio.ObterPerfilAsync(sub, cancelamento);
            return perfil is null ? Results.NotFound() : Results.Ok(perfil);
        })
        .RequireAuthorization("Jogador")
        .WithName("ObterMeuPerfilJogador")
        .WithTags("Jogadores")
        .WithSummary("Consulta exclusivamente o perfil associado ao claim sub do usuário autenticado.");

        return rotas;
    }
}
