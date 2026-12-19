using NeaLotoBingo.Api;
using Npgsql;

var construtor = WebApplication.CreateBuilder(args);

construtor.Services.AddOpenApi();

var conexaoBanco = construtor.Configuration["NEA_DATABASE_URL"];
if (!string.IsNullOrWhiteSpace(conexaoBanco))
{
    construtor.Services.AddSingleton(NpgsqlDataSource.Create(conexaoBanco));
}

var aplicacao = construtor.Build();

aplicacao.UseHttpsRedirection();

if (aplicacao.Environment.IsDevelopment())
{
    aplicacao.MapOpenApi();
}

aplicacao.MapGet("/api/v1/saude", () =>
    Results.Ok(new RespostaSaude("operacional", "NEA Loto Bingo Online", "1.0.0")))
    .WithName("ConsultarSaude")
    .WithTags("Operação")
    .WithSummary("Verifica se o processo HTTP está ativo.");

aplicacao.MapGet("/api/v1/prontidao", async (
    IServiceProvider servicos,
    CancellationToken cancelamento) =>
{
    var fonteDados = servicos.GetService<NpgsqlDataSource>();
    if (fonteDados is null)
    {
        return Results.Json(
            new RespostaProntidao("indisponivel", "Configuração do banco ausente."),
            statusCode: StatusCodes.Status503ServiceUnavailable);
    }

    try
    {
        await using var conexao = await fonteDados.OpenConnectionAsync(cancelamento);
        await using var comando = new NpgsqlCommand("SELECT 1", conexao);
        await comando.ExecuteScalarAsync(cancelamento);
        return Results.Ok(new RespostaProntidao("pronto", "Banco de dados acessível."));
    }
    catch (NpgsqlException)
    {
        return Results.Json(
            new RespostaProntidao("indisponivel", "Banco de dados indisponível."),
            statusCode: StatusCodes.Status503ServiceUnavailable);
    }
    catch (TimeoutException)
    {
        return Results.Json(
            new RespostaProntidao("indisponivel", "Tempo limite ao acessar o banco de dados."),
            statusCode: StatusCodes.Status503ServiceUnavailable);
    }
})
    .WithName("ConsultarProntidao")
    .WithTags("Operação")
    .WithSummary("Verifica a conectividade com o banco configurado.");

aplicacao.Run();

public partial class Program { }
