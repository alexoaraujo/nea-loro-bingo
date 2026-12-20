using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using NeaLotoBingo.Api;
using NeaLotoBingo.Dominio.Apuracao;
using NeaLotoBingo.Persistencia.PostgreSQL;

namespace NeaLotoBingo.Api.Premiacao;

public sealed record ConfigurarPremiacaoRodadaRequest(
    bool QuadraHabilitada,
    bool DuplaLinhaHabilitada,
    bool BingoConsolacaoHabilitado,
    int LimiteAcumuladoEmBolas = 40);

public static class RotasPremiacaoRodada
{
    public static IEndpointRouteBuilder MapRotasPremiacaoRodada(
        this IEndpointRouteBuilder rotas)
    {
        rotas.MapPut("/api/v1/rodadas/{rodadaId:guid}/premiacao", async (
            Guid rodadaId,
            ConfigurarPremiacaoRodadaRequest requisicao,
            ClaimsPrincipal usuario,
            IServiceProvider servicos,
            CancellationToken cancelamento) =>
        {
            var ator = usuario.FindFirst("sub")?.Value;
            if (string.IsNullOrWhiteSpace(ator))
                return Results.Unauthorized();

            var rodadas = servicos.GetService<RepositorioRodadaPostgreSQL>();
            if (rodadas is null)
                return Results.Json(
                    new RespostaProntidao("indisponivel", "Persistência não configurada."),
                    statusCode: StatusCodes.Status503ServiceUnavailable);

            try
            {
                var configuracao = new ConfiguracaoPremiacaoRodada(
                    requisicao.QuadraHabilitada,
                    requisicao.DuplaLinhaHabilitada,
                    requisicao.BingoConsolacaoHabilitado,
                    requisicao.LimiteAcumuladoEmBolas);

                await rodadas.ConfigurarPremiacaoAsync(
                    rodadaId, configuracao, ator,
                    DateTimeOffset.UtcNow, cancelamento);
                return Results.NoContent();
            }
            catch (KeyNotFoundException)
            {
                return Results.NotFound();
            }
            catch (InvalidOperationException erro)
            {
                return Results.Conflict(new { mensagem = erro.Message });
            }
            catch (ArgumentException erro)
            {
                return Results.BadRequest(new { mensagem = erro.Message });
            }
        })
        .RequireAuthorization("Operador")
        .WithName("ConfigurarPremiacaoRodada")
        .WithTags("Premiação")
        .WithSummary("Configura modalidades especiais antes da primeira bola; Linha, Bingo e Acumulado permanecem padrão.");

        return rotas;
    }
}
