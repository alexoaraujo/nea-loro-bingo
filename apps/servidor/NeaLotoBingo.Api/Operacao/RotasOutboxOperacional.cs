using NeaLotoBingo.Persistencia.PostgreSQL.Outbox;

namespace NeaLotoBingo.Api.Operacao;

public static class RotasOutboxOperacional
{
    public static IEndpointRouteBuilder MapRotasOutboxOperacional(this IEndpointRouteBuilder rotas)
    {
        var grupo = rotas.MapGroup("/api/v1/operacao/outbox")
            .RequireAuthorization("Administrador")
            .WithTags("Operação");

        grupo.MapGet("/resumo", async (
            RepositorioOutboxPostgreSQL repositorio,
            CancellationToken cancelamento) =>
        {
            var resumo = await repositorio.ObterResumoOperacionalAsync(
                DateTimeOffset.UtcNow, cancelamento);
            return Results.Ok(resumo);
        })
        .WithName("ConsultarResumoOperacionalOutbox")
        .WithSummary("Administrador consulta contagens, reservas ativas e disponibilidade da Outbox.");

        grupo.MapGet("/falhas-permanentes", async (
            int? limite,
            RepositorioOutboxPostgreSQL repositorio,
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

        return rotas;
    }
}
