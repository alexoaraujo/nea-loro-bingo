using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Npgsql;

namespace NeaLotoBingo.Persistencia.PostgreSQL;

/// <summary>
/// Compara uma estrutura PostgreSQL existente com a baseline catalogada.
/// Somente leitura: não cria ledger e não executa migrations.
/// </summary>
public sealed class VerificadorBaselinePostgreSQL(NpgsqlDataSource fonteDados)
{
    public const string FingerprintEsperado = "91aa7b5027f248f89d7762f5009eb726";
    public const long ObjetosEsperados = 506;
    public const int MigrationsEsperadas = 22;

    private readonly NpgsqlDataSource _fonteDados =
        fonteDados ?? throw new ArgumentNullException(nameof(fonteDados));

    private const string SqlFingerprint = """
        WITH objetos AS (
            SELECT 'column'::text AS tipo, table_name||'.'||column_name AS nome,
                   ordinal_position::text||'|'||data_type||'|'||udt_name||'|'||
                   is_nullable||'|'||COALESCE(column_default,'') AS definicao
              FROM information_schema.columns
             WHERE table_schema='public' AND table_name <> 'nea_schema_migrations'
            UNION ALL
            SELECT 'constraint', c.relname||'.'||con.conname,
                   con.contype::text||'|'||pg_get_constraintdef(con.oid)
              FROM pg_constraint con
              JOIN pg_class c ON c.oid=con.conrelid
              JOIN pg_namespace n ON n.oid=c.relnamespace
             WHERE n.nspname='public' AND c.relname <> 'nea_schema_migrations'
            UNION ALL
            SELECT 'index', tablename||'.'||indexname, indexdef
              FROM pg_indexes
             WHERE schemaname='public' AND tablename <> 'nea_schema_migrations'
            UNION ALL
            SELECT 'function', p.proname||'('||pg_get_function_identity_arguments(p.oid)||')',
                   pg_get_functiondef(p.oid)
              FROM pg_proc p
              JOIN pg_namespace n ON n.oid=p.pronamespace
             WHERE n.nspname='public' AND p.prokind IN ('f','p')
            UNION ALL
            SELECT 'trigger', event_object_table||'.'||trigger_name,
                   action_timing||'|'||event_manipulation||'|'||action_statement
              FROM information_schema.triggers
             WHERE trigger_schema='public'
               AND event_object_table <> 'nea_schema_migrations'
            UNION ALL
            SELECT 'view', table_name, COALESCE(view_definition,'')
              FROM information_schema.views
             WHERE table_schema='public'
            UNION ALL
            SELECT 'sequence', sequence_name,
                   data_type||'|'||start_value||'|'||minimum_value||'|'||
                   maximum_value||'|'||increment
              FROM information_schema.sequences
             WHERE sequence_schema='public'
        )
        SELECT COUNT(*)::bigint,
               md5(string_agg(tipo||'|'||nome||'|'||definicao,
                              E'\n' ORDER BY tipo,nome,definicao))
          FROM objetos
        """;

    public async Task<ResultadoValidacaoBaseline> VerificarAsync(
        string diretorioMigracoes,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(diretorioMigracoes) ||
            !Directory.Exists(diretorioMigracoes))
            throw new DirectoryNotFoundException("Diretório de migrations não encontrado.");

        var arquivos = Directory.GetFiles(diretorioMigracoes, "*.sql")
            .Where(path => Regex.IsMatch(Path.GetFileName(path),
                @"^\d{3,}_.+\.sql$", RegexOptions.CultureInvariant))
            .OrderBy(Path.GetFileName, StringComparer.Ordinal)
            .ToArray();

        var migrations = new List<ChecksumMigrationBaseline>(arquivos.Length);
        foreach (var arquivo in arquivos)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var bytes = await File.ReadAllBytesAsync(arquivo, cancellationToken);
            migrations.Add(new ChecksumMigrationBaseline(
                Path.GetFileName(arquivo),
                Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant()));
        }

        await using var conexao = await _fonteDados.OpenConnectionAsync(cancellationToken);
        await using var transacao = await conexao.BeginTransactionAsync(
            System.Data.IsolationLevel.RepeatableRead, cancellationToken);

        await using (var somenteLeitura = new NpgsqlCommand(
            "SET TRANSACTION READ ONLY", conexao, transacao))
            await somenteLeitura.ExecuteNonQueryAsync(cancellationToken);

        bool papelProprietarioExiste;
        await using (var verificarPapel = new NpgsqlCommand(
            "SELECT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'nea_loto_schema_owner')",
            conexao, transacao))
            papelProprietarioExiste = (bool)(await verificarPapel.ExecuteScalarAsync(cancellationToken) ?? false);

        if (papelProprietarioExiste)
        {
            string papelAtual;
            await using (var consultarPapelAtual = new NpgsqlCommand(
                "SELECT current_user", conexao, transacao))
                papelAtual = (string)(await consultarPapelAtual.ExecuteScalarAsync(cancellationToken)
                    ?? throw new InvalidOperationException("Não foi possível identificar o papel PostgreSQL atual."));

            if (!string.Equals(papelAtual, "nea_loto_schema_owner", StringComparison.Ordinal))
            {
                await using var podeAssumir = new NpgsqlCommand(
                    "SELECT pg_has_role(current_user, 'nea_loto_schema_owner', 'SET')",
                    conexao, transacao);
                if (!(bool)(await podeAssumir.ExecuteScalarAsync(cancellationToken) ?? false))
                    throw new InvalidOperationException(
                        "O verificador exige nea_loto_schema_owner ou associação SET a esse papel.");

                await using var assumirPapel = new NpgsqlCommand(
                    "SET ROLE nea_loto_schema_owner", conexao, transacao);
                await assumirPapel.ExecuteNonQueryAsync(cancellationToken);
            }
        }

        long quantidadeObjetos;
        string fingerprint;
        await using (var comando = new NpgsqlCommand(SqlFingerprint, conexao, transacao))
        await using (var leitor = await comando.ExecuteReaderAsync(cancellationToken))
        {
            if (!await leitor.ReadAsync(cancellationToken))
                throw new InvalidOperationException("Não foi possível calcular a impressão digital do catálogo.");
            quantidadeObjetos = leitor.GetInt64(0);
            fingerprint = leitor.GetString(1);
        }

        bool ledgerExiste;
        long registrosLedger = 0;
        var divergenciasLedger = new List<string>();
        await using (var comando = new NpgsqlCommand(
            "SELECT to_regclass('public.nea_schema_migrations') IS NOT NULL",
            conexao, transacao))
            ledgerExiste = (bool)(await comando.ExecuteScalarAsync(cancellationToken) ?? false);

        if (ledgerExiste)
        {
            var checksumsEsperados = migrations.ToDictionary(
                item => item.Identificador,
                item => item.ChecksumSha256,
                StringComparer.Ordinal);
            var checksumsRegistrados = new HashSet<string>(StringComparer.Ordinal);

            await using var comando = new NpgsqlCommand(
                "SELECT migration_id, checksum_sha256 FROM public.nea_schema_migrations",
                conexao, transacao);
            await using var leitorLedger = await comando.ExecuteReaderAsync(cancellationToken);
            while (await leitorLedger.ReadAsync(cancellationToken))
            {
                registrosLedger++;
                var identificador = leitorLedger.GetString(0);
                var checksum = leitorLedger.GetString(1).Trim();
                checksumsRegistrados.Add(identificador);

                if (!checksumsEsperados.TryGetValue(identificador, out var esperado))
                    divergenciasLedger.Add($"Migration inesperada no ledger: {identificador}.");
                else if (!string.Equals(checksum, esperado, StringComparison.Ordinal))
                    divergenciasLedger.Add($"Checksum divergente no ledger: {identificador}.");
            }

            foreach (var identificador in checksumsEsperados.Keys)
            {
                if (!checksumsRegistrados.Contains(identificador))
                    divergenciasLedger.Add($"Migration ausente no ledger: {identificador}.");
            }
        }

        await transacao.CommitAsync(cancellationToken);

        var ledgerConsistente = !ledgerExiste || divergenciasLedger.Count == 0;
        var corresponde = migrations.Count == MigrationsEsperadas
            && quantidadeObjetos == ObjetosEsperados
            && string.Equals(fingerprint, FingerprintEsperado, StringComparison.Ordinal)
            && ledgerConsistente;

        return new ResultadoValidacaoBaseline(
            migrations.Count,
            quantidadeObjetos,
            fingerprint,
            corresponde,
            ledgerExiste,
            registrosLedger,
            ledgerConsistente,
            divergenciasLedger,
            migrations);
    }
}

public sealed record ChecksumMigrationBaseline(string Identificador, string ChecksumSha256);

public sealed record ResultadoValidacaoBaseline(
    int QuantidadeMigrations,
    long ObjetosCatalogados,
    string Fingerprint,
    bool CorrespondeAoBaseline,
    bool LedgerExiste,
    long RegistrosLedger,
    bool LedgerConsistente,
    IReadOnlyList<string> DivergenciasLedger,
    IReadOnlyList<ChecksumMigrationBaseline> Migrations);
