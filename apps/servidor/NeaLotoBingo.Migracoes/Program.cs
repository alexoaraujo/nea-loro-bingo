using NeaLotoBingo.Persistencia.PostgreSQL;
using Npgsql;

const string variavelConexao = "NEA_MIGRATION_DATABASE_URL";
var connectionString = Environment.GetEnvironmentVariable(variavelConexao);
if (string.IsNullOrWhiteSpace(connectionString))
{
    Console.Error.WriteLine($"Variável obrigatória ausente: {variavelConexao}.");
    return 2;
}

try
{
    var configuracao = new NpgsqlConnectionStringBuilder(connectionString);
    if (configuracao.SslMode != SslMode.VerifyFull)
        throw new InvalidOperationException("A conexão de migrations exige SSL Mode=VerifyFull.");

    if (!configuracao.TryGetValue("Channel Binding", out var channelBinding) ||
        !string.Equals(Convert.ToString(channelBinding), "Require", StringComparison.OrdinalIgnoreCase))
        throw new InvalidOperationException("A conexão de migrations exige Channel Binding=Require.");

    var diretorioMigracoes = args.Length == 0
        ? Path.Combine(AppContext.BaseDirectory, "Migrations")
        : Path.GetFullPath(args[0]);

    await using var fonteDados = NpgsqlDataSource.Create(configuracao.ConnectionString);
    var aplicador = new AplicadorMigracoesPostgreSQL(fonteDados);
    var resultados = await aplicador.AplicarAsync(diretorioMigracoes);

    foreach (var resultado in resultados)
    {
        var estado = resultado.AplicadaNestaExecucao ? "APLICADA" : "INALTERADA";
        Console.WriteLine(
            $"{estado} {resultado.Identificador} sha256={resultado.ChecksumSha256} duracao_ms={resultado.DuracaoMs}");
    }

    Console.WriteLine(
        $"Concluído: {resultados.Count(x => x.AplicadaNestaExecucao)} aplicada(s), " +
        $"{resultados.Count(x => !x.AplicadaNestaExecucao)} já aplicada(s).");
    return 0;
}
catch (Exception erro)
{
    Console.Error.WriteLine($"Falha ao aplicar migrations: {erro.GetType().Name}: {erro.Message}");
    return 1;
}
