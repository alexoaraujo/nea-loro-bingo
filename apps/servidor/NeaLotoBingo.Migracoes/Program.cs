using NeaLotoBingo.Persistencia.PostgreSQL;
using Npgsql;

if (args.Length == 0 || args[0] is "--help" or "-h")
{
    Console.WriteLine("""
        Uso:
          nea-loto-migracoes --validar-baseline [diretorio-migrations]
          nea-loto-migracoes --aplicar [diretorio-migrations]

        --validar-baseline: somente leitura; compara catálogo e calcula SHA-256.
        --aplicar: executa migrations; exige autorização operacional explícita.
        Nenhum modo é executado por padrão.
        """);
    return 0;
}

var modo = args[0];
if (modo is not ("--validar-baseline" or "--aplicar"))
{
    Console.Error.WriteLine("Modo inválido. Use --validar-baseline, --aplicar ou --help.");
    return 2;
}

if (args.Length > 2)
{
    Console.Error.WriteLine("Argumentos excedentes. Informe no máximo um diretório de migrations.");
    return 2;
}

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

    var diretorioMigracoes = args.Length == 2
        ? Path.GetFullPath(args[1])
        : Path.Combine(AppContext.BaseDirectory, "Migrations");

    await using var fonteDados = NpgsqlDataSource.Create(configuracao.ConnectionString);

    if (modo == "--validar-baseline")
    {
        var verificador = new VerificadorBaselinePostgreSQL(fonteDados);
        var resultado = await verificador.VerificarAsync(diretorioMigracoes);

        foreach (var migration in resultado.Migrations)
            Console.WriteLine($"MIGRATION {migration.Identificador} sha256={migration.ChecksumSha256}");

        Console.WriteLine($"Migrations encontradas: {resultado.QuantidadeMigrations}");
        Console.WriteLine($"Objetos catalogados: {resultado.ObjetosCatalogados}");
        Console.WriteLine($"Fingerprint: {resultado.Fingerprint}");
        Console.WriteLine($"Ledger existente: {resultado.LedgerExiste}; registros: {resultado.RegistrosLedger}");
        if (resultado.LedgerExiste)
            Console.WriteLine($"Ledger consistente com os arquivos: {resultado.LedgerConsistente}");
        else
            Console.WriteLine("Ledger ausente; validação do schema não realiza adoção nem gravação.");
        foreach (var divergencia in resultado.DivergenciasLedger)
            Console.WriteLine($"DIVERGÊNCIA {divergencia}");
        Console.WriteLine($"Baseline correspondente: {resultado.CorrespondeAoBaseline}");

        return resultado.CorrespondeAoBaseline ? 0 : 3;
    }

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
    Console.Error.WriteLine($"Falha na operação de migrations: {erro.GetType().Name}: {erro.Message}");
    return 1;
}
