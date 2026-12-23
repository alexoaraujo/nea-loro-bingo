using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Npgsql;

namespace NeaLotoBingo.Persistencia.PostgreSQL;

/// <summary>
/// Aplica a cadeia SQL de forma serializada e atômica. O ledger e cada migration
/// são confirmados na mesma transação; falhas revertem toda a execução.
/// </summary>
public sealed class AplicadorMigracoesPostgreSQL(NpgsqlDataSource fonteDados)
{
    private const int LockNamespace = 20261223;
    private const int LockId = 1;

    private static readonly Regex ComandoTransacionalExterno = new(
        @"^\s*(BEGIN|COMMIT)\s*;\s*(?:--.*)?$",
        RegexOptions.IgnoreCase | RegexOptions.Multiline | RegexOptions.Compiled);

    private readonly NpgsqlDataSource _fonteDados =
        fonteDados ?? throw new ArgumentNullException(nameof(fonteDados));

    public async Task<IReadOnlyList<ResultadoMigration>> AplicarAsync(
        string diretorioMigracoes,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(diretorioMigracoes))
            throw new ArgumentException("O diretório de migrations é obrigatório.", nameof(diretorioMigracoes));
        if (!Directory.Exists(diretorioMigracoes))
            throw new DirectoryNotFoundException($"Diretório de migrations não encontrado: {diretorioMigracoes}");

        var arquivos = Directory.GetFiles(diretorioMigracoes, "*.sql")
            .Where(path => Regex.IsMatch(Path.GetFileName(path), @"^\d{3,}_.+\.sql$", RegexOptions.CultureInvariant))
            .OrderBy(Path.GetFileName, StringComparer.Ordinal)
            .ToArray();

        if (arquivos.Length == 0)
            throw new InvalidOperationException("Nenhuma migration numerada foi encontrada.");

        var nomes = arquivos.Select(Path.GetFileName).ToArray();
        if (nomes.Distinct(StringComparer.Ordinal).Count() != nomes.Length)
            throw new InvalidOperationException("A cadeia contém identificadores de migration duplicados.");

        await using var conexao = await _fonteDados.OpenConnectionAsync(cancellationToken);
        await using var transacao = await conexao.BeginTransactionAsync(cancellationToken);

        await using (var bloqueio = new NpgsqlCommand(
            "SELECT pg_advisory_xact_lock(@namespace, @id)", conexao, transacao))
        {
            bloqueio.Parameters.AddWithValue("namespace", LockNamespace);
            bloqueio.Parameters.AddWithValue("id", LockId);
            await bloqueio.ExecuteNonQueryAsync(cancellationToken);
        }

        var papelProprietarioExiste = false;
        await using (var verificarPapel = new NpgsqlCommand(
            "SELECT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'nea_loto_schema_owner')",
            conexao, transacao))
            papelProprietarioExiste = (bool)(await verificarPapel.ExecuteScalarAsync(cancellationToken) ?? false);

        if (papelProprietarioExiste)
        {
            string papelAtual;
            await using (var consultarPapelAtual = new NpgsqlCommand("SELECT current_user", conexao, transacao))
                papelAtual = (string)(await consultarPapelAtual.ExecuteScalarAsync(cancellationToken)
                    ?? throw new InvalidOperationException("Não foi possível identificar o papel PostgreSQL atual."));

            if (!string.Equals(papelAtual, "nea_loto_schema_owner", StringComparison.Ordinal))
            {
                await using var podeAssumir = new NpgsqlCommand(
                    "SELECT pg_has_role(current_user, 'nea_loto_schema_owner', 'SET')",
                    conexao, transacao);
                if (!(bool)(await podeAssumir.ExecuteScalarAsync(cancellationToken) ?? false))
                    throw new InvalidOperationException(
                        "O executor deve ser nea_loto_schema_owner ou possuir SET ROLE para esse papel.");

                await using var assumirPapel = new NpgsqlCommand(
                    "SET ROLE nea_loto_schema_owner", conexao, transacao);
                await assumirPapel.ExecuteNonQueryAsync(cancellationToken);
            }
        }

        await using (var criarLedger = new NpgsqlCommand("""
            CREATE TABLE IF NOT EXISTS public.nea_schema_migrations (
                migration_id VARCHAR(200) PRIMARY KEY,
                checksum_sha256 CHAR(64) NOT NULL
                    CHECK (checksum_sha256 ~ '^[0-9a-f]{64}$'),
                applied_at_utc TIMESTAMPTZ NOT NULL DEFAULT NOW(),
                execution_duration_ms BIGINT NOT NULL CHECK (execution_duration_ms >= 0),
                executor VARCHAR(160) NOT NULL
            )
            """, conexao, transacao))
        {
            await criarLedger.ExecuteNonQueryAsync(cancellationToken);
        }

        await using (var revogarPublico = new NpgsqlCommand(
            "REVOKE ALL PRIVILEGES ON TABLE public.nea_schema_migrations FROM PUBLIC",
            conexao, transacao))
            await revogarPublico.ExecuteNonQueryAsync(cancellationToken);

        await using (var revogarPapeisAplicacao = new NpgsqlCommand("""
            DO $ledger_privileges$
            BEGIN
                IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'nea_loto_runtime') THEN
                    EXECUTE 'REVOKE ALL PRIVILEGES ON TABLE public.nea_schema_migrations FROM nea_loto_runtime';
                END IF;
                IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'nea_loto_audit_reader') THEN
                    EXECUTE 'REVOKE ALL PRIVILEGES ON TABLE public.nea_schema_migrations FROM nea_loto_audit_reader';
                END IF;
                IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'nea_loto_migrator') THEN
                    EXECUTE 'REVOKE ALL PRIVILEGES ON TABLE public.nea_schema_migrations FROM nea_loto_migrator';
                END IF;
            END;
            $ledger_privileges$;
            """, conexao, transacao))
            await revogarPapeisAplicacao.ExecuteNonQueryAsync(cancellationToken);

        string executor;
        await using (var consultarExecutor = new NpgsqlCommand("SELECT current_user", conexao, transacao))
            executor = (string)(await consultarExecutor.ExecuteScalarAsync(cancellationToken)
                ?? throw new InvalidOperationException("Não foi possível identificar o executor PostgreSQL."));

        var resultados = new List<ResultadoMigration>(arquivos.Length);
        foreach (var arquivo in arquivos)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var nome = Path.GetFileName(arquivo);
            var bytes = await File.ReadAllBytesAsync(arquivo, cancellationToken);
            var checksum = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
            var sqlOriginal = new UTF8Encoding(false, true).GetString(bytes);
            var sql = ComandoTransacionalExterno.Replace(sqlOriginal, string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(sql))
                throw new InvalidOperationException($"A migration {nome} está vazia.");

            string? checksumAplicado;
            await using (var consultar = new NpgsqlCommand("""
                SELECT checksum_sha256
                  FROM public.nea_schema_migrations
                 WHERE migration_id = @id
                """, conexao, transacao))
            {
                consultar.Parameters.AddWithValue("id", nome);
                checksumAplicado = (string?)await consultar.ExecuteScalarAsync(cancellationToken);
            }

            if (checksumAplicado is not null)
            {
                if (!string.Equals(checksumAplicado.Trim(), checksum, StringComparison.Ordinal))
                    throw new InvalidOperationException(
                        $"Checksum divergente para migration já aplicada: {nome}. Execução interrompida.");
                resultados.Add(new ResultadoMigration(nome, checksum, false, 0));
                continue;
            }

            var cronometro = Stopwatch.StartNew();
            await using (var executar = new NpgsqlCommand(sql, conexao, transacao)
            {
                CommandTimeout = 120
            })
            {
                await executar.ExecuteNonQueryAsync(cancellationToken);
            }
            cronometro.Stop();

            await using (var registrar = new NpgsqlCommand("""
                INSERT INTO public.nea_schema_migrations
                    (migration_id, checksum_sha256, execution_duration_ms, executor)
                VALUES (@id, @checksum, @duration, @executor)
                """, conexao, transacao))
            {
                registrar.Parameters.AddWithValue("id", nome);
                registrar.Parameters.AddWithValue("checksum", checksum);
                registrar.Parameters.AddWithValue("duration", Math.Max(0L, cronometro.ElapsedMilliseconds));
                registrar.Parameters.AddWithValue("executor", executor);
                await registrar.ExecuteNonQueryAsync(cancellationToken);
            }

            resultados.Add(new ResultadoMigration(nome, checksum, true, cronometro.ElapsedMilliseconds));
        }

        await transacao.CommitAsync(cancellationToken);
        return resultados;
    }
}

public sealed record ResultadoMigration(
    string Identificador,
    string ChecksumSha256,
    bool AplicadaNestaExecucao,
    long DuracaoMs);
