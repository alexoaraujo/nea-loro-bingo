using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using NeaLotoBingo.Persistencia.PostgreSQL;

namespace NeaLotoBingo.Api.Apuracao;

public static class RotasApuracao
{
    public static IEndpointRouteBuilder MapRotasApuracao(this IEndpointRouteBuilder rotas)
    {
        rotas.MapGet("/api/v1/rodadas/{rodadaId:guid}/premiacoes", async (
            Guid rodadaId,
            ClaimsPrincipal usuario,
            [FromServices] RepositorioParticipacaoRodadaPostgreSQL participacoes,
            [FromServices] RepositorioApuracaoPostgreSQL apuracao,
            CancellationToken cancelamento) =>
        {
            var sub = usuario.FindFirst("sub")?.Value;
            if (string.IsNullOrWhiteSpace(sub))
                return Results.Unauthorized();

            if (!await participacoes.UsuarioParticipaAsync(rodadaId, sub, cancelamento))
                return Results.Forbid();

            var etapas = await apuracao.ObterResumoAsync(rodadaId, cancelamento);
            var acumulado = await apuracao.ObterResultadoAcumuladoAsync(rodadaId, cancelamento);
            return Results.Ok(new { rodadaId, etapas, acumulado });
        })
        .RequireAuthorization("Jogador")
        .WithName("ObterPremiacoesDaRodada")
        .WithTags("Apuração")
        .WithSummary("Lista etapas tradicionais e todos os ganhadores, inclusive empates simultâneos, da rodada do jogador.");

        return rotas;
    }
}
