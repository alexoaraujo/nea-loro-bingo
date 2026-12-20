using Npgsql;

namespace NeaLotoBingo.Persistencia.Testes;

public sealed class PapeisNeonPostgreSQLTests
{
    [Fact]
    public async Task ScriptDePapeisFuncionaComAdministradorNaoSuperusuario()
    {
        var connectionString = Environment.GetEnvironmentVariable("NEA_TEST_DATABASE_URL")
            ?? throw new InvalidOperationException("Defina NEA_TEST_DATABASE_URL para executar o teste de privilégios.");

        var superusuario = new NpgsqlConnectionStringBuilder(connectionString)
        {
            Pooling = false
        };
        await using var conexaoBootstrap = new NpgsqlConnection(superusuario.ConnectionString);
        await conexaoBootstrap.OpenAsync();

        var ehSuperusuario = await ScalarAsync<bool>(
            conexaoBootstrap,
            "SELECT rolsuper FROM pg_roles WHERE rolname = current_user;");
        Assert.True(ehSuperusuario,
            "O teste precisa de um PostgreSQL descartável com usuário de bootstrap; nunca use um banco persistente.");

        const string proprietario = "nea_loto_owner";
        const string migrador = "nea_loto_migrator";
        const string runtime = "nea_loto_runtime";
        const string auditor = "nea_loto_audit_reader";
        const string administrador = "nea_loto_test_admin";

        var nomes = new[] { proprietario, migrador, runtime, auditor, administrador };
        var existentes = await ScalarAsync<int>(
            conexaoBootstrap,
            "SELECT count(*)::int FROM pg_roles WHERE rolname = ANY(@nomes);",
            new NpgsqlParameter("nomes", nomes));
        Assert.Equal(0, existentes);

        var banco = $"nea_papeis_{Guid.NewGuid():N}";
        var senha = $"Teste-{Guid.NewGuid():N}-Seguro";
        var criadoBanco = false;
        var criadosPapeis = new List<string>();

        try
        {
            await ExecuteAsync(conexaoBootstrap, $"CREATE ROLE {Q(proprietario)} NOLOGIN;");
            criadosPapeis.Add(proprietario);
            await ExecuteAsync(conexaoBootstrap,
                $"CREATE ROLE {Q(administrador)} LOGIN CREATEROLE PASSWORD '{senha}';");
            criadosPapeis.Add(administrador);

            await ExecuteAsync(conexaoBootstrap,
                $"GRANT {Q(proprietario)} TO {Q(administrador)} WITH ADMIN TRUE, SET TRUE, INHERIT FALSE;");
            await ExecuteAsync(conexaoBootstrap,
                $"CREATE DATABASE {Q(banco)} OWNER {Q(administrador)};");
            criadoBanco = true;

            var adminCs = new NpgsqlConnectionStringBuilder(connectionString)
            {
                Database = banco,
                Username = administrador,
                Password = senha,
                Pooling = false
            };

            await using var conexaoAdmin = new NpgsqlConnection(adminCs.ConnectionString);
            await conexaoAdmin.OpenAsync();

            await ExecuteAsync(conexaoAdmin, "ALTER SCHEMA public OWNER TO nea_loto_test_admin;");
            await ExecuteAsync(conexaoAdmin, "GRANT CREATE ON SCHEMA public TO nea_loto_owner;");
            await ExecuteAsync(conexaoAdmin, "GRANT CREATE ON DATABASE " + Q(banco) + " TO nea_loto_owner;");

            await ExecuteAsync(conexaoAdmin, "SET ROLE nea_loto_owner;");
            var diretorio = AppContext.BaseDirectory;
            var migrations = Directory.GetFiles(diretorio, "*.sql")
                .OrderBy(Path.GetFileName, StringComparer.Ordinal)
                .ToArray();
            Assert.NotEmpty(migrations);

            foreach (var migrationPath in migrations)
            {
                var sql = await File.ReadAllTextAsync(migrationPath);
                await ExecuteAsync(conexaoAdmin, sql, timeoutSeconds: 90);
            }

            await ExecuteAsync(conexaoAdmin, "RESET ROLE;");

            var scriptPath = Path.Combine(diretorio, "Seguranca", "01_papeis_e_grants_neon.sql");
            Assert.True(File.Exists(scriptPath), "O script de privilégios precisa estar publicado na saída dos testes.");
            var script = await File.ReadAllTextAsync(scriptPath);
            await ExecuteAsync(conexaoAdmin, script, timeoutSeconds: 90);

            var membership = await ReadMembershipAsync(conexaoAdmin, migrador, proprietario);
            Assert.False(membership.Inherit);
            Assert.True(membership.CanSetRole);

            var adminEhSuperusuario = await ScalarAsync<bool>(
                conexaoAdmin,
                "SELECT rolsuper FROM pg_roles WHERE rolname = current_user;");
            Assert.False(adminEhSuperusuario);

            var runtimePodeCriar = await ScalarAsync<bool>(
                conexaoAdmin,
                "SELECT has_schema_privilege('nea_loto_runtime', 'public', 'CREATE');");
            Assert.False(runtimePodeCriar);

            var runtimePodeAtualizarRodada = await ScalarAsync<bool>(
                conexaoAdmin,
                "SELECT has_table_privilege('nea_loto_runtime', 'public.rodadas', 'UPDATE');");
            var runtimePodeExcluirRodada = await ScalarAsync<bool>(
                conexaoAdmin,
                "SELECT has_table_privilege('nea_loto_runtime', 'public.rodadas', 'DELETE');");
            Assert.True(runtimePodeAtualizarRodada);
            Assert.False(runtimePodeExcluirRodada);

            var auditorPodeLer = await ScalarAsync<bool>(
                conexaoAdmin,
                "SELECT has_table_privilege('nea_loto_audit_reader', 'public.rodadas', 'SELECT');");
            var auditorPodeInserir = await ScalarAsync<bool>(
                conexaoAdmin,
                "SELECT has_table_privilege('nea_loto_audit_reader', 'public.rodadas', 'INSERT');");
            Assert.True(auditorPodeLer);
            Assert.False(auditorPodeInserir);

            var runtimeExecutaValidacao = await ScalarAsync<bool>(
                conexaoAdmin,
                "SELECT has_function_privilege('nea_loto_runtime', 'public.validar_matriz_cartela_90(uuid)', 'EXECUTE');");
            Assert.True(runtimeExecutaValidacao);

            await ExecuteAsync(conexaoAdmin, "SET ROLE nea_loto_owner;");
            await ExecuteAsync(conexaoAdmin,
                "CREATE TABLE public.validacao_privilegios_futuros (id integer PRIMARY KEY, valor text NOT NULL);");
            await ExecuteAsync(conexaoAdmin, "RESET ROLE;");

            Assert.True(await ScalarAsync<bool>(conexaoAdmin,
                "SELECT has_table_privilege('nea_loto_runtime', 'public.validacao_privilegios_futuros', 'SELECT');"));
            Assert.True(await ScalarAsync<bool>(conexaoAdmin,
                "SELECT has_table_privilege('nea_loto_runtime', 'public.validacao_privilegios_futuros', 'INSERT');"));
            Assert.False(await ScalarAsync<bool>(conexaoAdmin,
                "SELECT has_table_privilege('nea_loto_runtime', 'public.validacao_privilegios_futuros', 'UPDATE');"));
            Assert.True(await ScalarAsync<bool>(conexaoAdmin,
                "SELECT has_table_privilege('nea_loto_audit_reader', 'public.validacao_privilegios_futuros', 'SELECT');"));
            Assert.False(await ScalarAsync<bool>(conexaoAdmin,
                "SELECT has_table_privilege('nea_loto_audit_reader', 'public.validacao_privilegios_futuros', 'INSERT');"));
        }
        finally
        {
            if (criadoBanco)
                await ExecuteAsync(conexaoBootstrap, $"DROP DATABASE IF EXISTS {Q(banco)} WITH (FORCE);");

            foreach (var papel in new[] { auditor, runtime, migrador, administrador, proprietario })
            {
                if (criadosPapeis.Contains(papel) || await RoleExistsAsync(conexaoBootstrap, papel))
                    await ExecuteAsync(conexaoBootstrap, $"DROP ROLE IF EXISTS {Q(papel)};");
            }
        }
    }

    private static async Task<(bool Inherit, bool CanSetRole)> ReadMembershipAsync(
        NpgsqlConnection conexao, string membro, string papel)
    {
        await using var comando = new NpgsqlCommand(
            """
            SELECT m.inherit_option, m.set_option
              FROM pg_auth_members m
              JOIN pg_roles r_papel ON r_papel.oid = m.roleid
              JOIN pg_roles r_membro ON r_membro.oid = m.member
             WHERE r_papel.rolname = @papel
               AND r_membro.rolname = @membro
            """, conexao);
        comando.Parameters.AddWithValue("papel", papel);
        comando.Parameters.AddWithValue("membro", membro);
        await using var leitor = await comando.ExecuteReaderAsync();
        Assert.True(await leitor.ReadAsync(), $"Não existe associação de {membro} a {papel}.");
        return (leitor.GetBoolean(0), leitor.GetBoolean(1));
    }

    private static async Task<bool> RoleExistsAsync(NpgsqlConnection conexao, string role) =>
        await ScalarAsync<bool>(conexao,
            "SELECT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = @role);",
            new NpgsqlParameter("role", role));

    private static async Task<T> ScalarAsync<T>(
        NpgsqlConnection conexao, string sql, params NpgsqlParameter[] parametros)
    {
        await using var comando = new NpgsqlCommand(sql, conexao);
        comando.Parameters.AddRange(parametros);
        var valor = await comando.ExecuteScalarAsync();
        return (T)Convert.ChangeType(valor!, typeof(T));
    }

    private static async Task ExecuteAsync(
        NpgsqlConnection conexao, string sql, int timeoutSeconds = 30)
    {
        await using var comando = new NpgsqlCommand(sql, conexao)
        {
            CommandTimeout = timeoutSeconds
        };
        await comando.ExecuteNonQueryAsync();
    }

    private static string Q(string identificador) =>
        "\"" + identificador.Replace("\"", "\"\"") + "\"";
}
