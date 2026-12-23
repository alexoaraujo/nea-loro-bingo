using Npgsql;
using NeaLotoBingo.Dominio.Apuracao;
using NeaLotoBingo.Persistencia.PostgreSQL;

namespace NeaLotoBingo.Persistencia.Testes;

public sealed class PapeisNeonPostgreSQLTests
{
    [Fact]
    public async Task ScriptDePapeisFuncionaComAdministradorNaoSuperusuario()
    {
        var connectionString = Environment.GetEnvironmentVariable("NEA_SECURITY_TEST_DATABASE_URL")
            ?? throw new InvalidOperationException("Defina NEA_SECURITY_TEST_DATABASE_URL para executar o teste de privilégios.");

        var superusuario = new NpgsqlConnectionStringBuilder(connectionString)
        {
            Pooling = false
        };
        await using var conexaoBootstrap = new NpgsqlConnection(superusuario.ConnectionString);
        await conexaoBootstrap.OpenAsync();

        Assert.True(await ScalarAsync<bool>(
            conexaoBootstrap,
            "SELECT rolsuper FROM pg_roles WHERE rolname = current_user;"),
            "O teste exige bootstrap superusuário em PostgreSQL descartável; nunca use banco persistente.");

        const string proprietario = "nea_loto_schema_owner";
        const string migrador = "nea_loto_migrator";
        const string runtime = "nea_loto_runtime";
        const string auditor = "nea_loto_audit_reader";
        const string administrador = "nea_loto_owner";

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
            await ExecuteAsync(conexaoBootstrap,
                $"CREATE ROLE {Q(administrador)} LOGIN CREATEROLE PASSWORD '{senha}';");
            criadosPapeis.Add(administrador);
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

            await using (var conexaoAdmin = new NpgsqlConnection(adminCs.ConnectionString))
            {
                await conexaoAdmin.OpenAsync();
                await ExecuteAsync(conexaoAdmin, $"ALTER SCHEMA public OWNER TO {Q(administrador)};");

                var bootstrapPath = Path.Combine(
                    AppContext.BaseDirectory, "Seguranca", "00_bootstrap_proprietario_neon.sql");
                Assert.True(File.Exists(bootstrapPath), "O bootstrap do papel proprietário precisa estar publicado na saída dos testes.");
                await ExecuteAsync(conexaoAdmin, await File.ReadAllTextAsync(bootstrapPath), timeoutSeconds: 90);
                criadosPapeis.Add(proprietario);
            }

            // O mesmo administrador CREATEROLE, sem SUPERUSER, assume o papel owner
            // e aplica as migrations antes de configurar os papéis de aplicação.
            await using (var conexaoMigracoes = new NpgsqlConnection(adminCs.ConnectionString))
            {
                await conexaoMigracoes.OpenAsync();
                await ExecuteAsync(conexaoMigracoes, "SET ROLE nea_loto_schema_owner;");
                var diretorio = AppContext.BaseDirectory;
                var migrations = Directory.GetFiles(diretorio, "*.sql")
                    .OrderBy(Path.GetFileName, StringComparer.Ordinal)
                    .ToArray();
                Assert.NotEmpty(migrations);

                foreach (var migrationPath in migrations)
                {
                    var sql = await File.ReadAllTextAsync(migrationPath);
                    await ExecuteAsync(conexaoMigracoes, sql, timeoutSeconds: 90);
                }

                await ExecuteAsync(conexaoMigracoes, "RESET ROLE;");
            }

            await using var conexaoExecucao = new NpgsqlConnection(adminCs.ConnectionString);
            await conexaoExecucao.OpenAsync();

            // Simula papéis preexistentes com NOLOGIN: o script precisa normalizá-los.
            await ExecuteAsync(conexaoExecucao, """
                CREATE ROLE nea_loto_migrator NOLOGIN;
                CREATE ROLE nea_loto_runtime NOLOGIN;
                CREATE ROLE nea_loto_audit_reader NOLOGIN;
                """);

            var scriptPath = Path.Combine(AppContext.BaseDirectory, "Seguranca", "01_papeis_e_grants_neon.sql");
            Assert.True(File.Exists(scriptPath), "O script de privilégios precisa estar publicado na saída dos testes.");
            await ExecuteAsync(conexaoExecucao, await File.ReadAllTextAsync(scriptPath), timeoutSeconds: 90);

            var membershipMigrador = await ReadMembershipAsync(conexaoExecucao, migrador, proprietario);
            Assert.False(membershipMigrador.Inherit);
            Assert.True(membershipMigrador.CanSetRole);

            var membershipAdministrador = await ReadMembershipAsync(conexaoExecucao, administrador, proprietario);
            Assert.False(membershipAdministrador.Inherit);
            Assert.True(membershipAdministrador.CanSetRole);
            Assert.True(membershipAdministrador.HasAdminOption);

            Assert.False(await ScalarAsync<bool>(
                conexaoExecucao,
                "SELECT rolsuper FROM pg_roles WHERE rolname = current_user;"));
            Assert.True(await ScalarAsync<bool>(
                conexaoExecucao,
                "SELECT rolcanlogin FROM pg_roles WHERE rolname = 'nea_loto_owner';"));
            Assert.True(await ScalarAsync<bool>(
                conexaoExecucao,
                "SELECT rolcreaterole FROM pg_roles WHERE rolname = 'nea_loto_owner';"));
            Assert.False(await ScalarAsync<bool>(
                conexaoExecucao,
                "SELECT rolcanlogin FROM pg_roles WHERE rolname = 'nea_loto_schema_owner';"));
            Assert.True(await ScalarAsync<bool>(
                conexaoExecucao,
                "SELECT rolcanlogin FROM pg_roles WHERE rolname = 'nea_loto_migrator';"));
            Assert.True(await ScalarAsync<bool>(
                conexaoExecucao,
                "SELECT rolcanlogin FROM pg_roles WHERE rolname = 'nea_loto_runtime';"));
            Assert.True(await ScalarAsync<bool>(
                conexaoExecucao,
                "SELECT rolcanlogin FROM pg_roles WHERE rolname = 'nea_loto_audit_reader';"));
            Assert.False(await ScalarAsync<bool>(
                conexaoExecucao,
                "SELECT bool_or(rolsuper OR rolcreatedb OR rolcreaterole OR rolreplication OR rolbypassrls) FROM pg_roles WHERE rolname = ANY(ARRAY['nea_loto_migrator','nea_loto_runtime','nea_loto_audit_reader']);"));
            Assert.False(await ScalarAsync<bool>(
                conexaoExecucao,
                "SELECT rolsuper FROM pg_roles WHERE rolname = 'nea_loto_schema_owner';"));
            Assert.False(await ScalarAsync<bool>(
                conexaoExecucao,
                "SELECT pg_has_role('nea_loto_runtime', 'nea_loto_owner', 'MEMBER');"));
            Assert.False(await ScalarAsync<bool>(
                conexaoExecucao,
                "SELECT pg_has_role('nea_loto_audit_reader', 'nea_loto_owner', 'MEMBER');"));
            Assert.False(await ScalarAsync<bool>(
                conexaoExecucao,
                "SELECT pg_has_role('nea_loto_migrator', 'nea_loto_owner', 'MEMBER');"));

            Assert.False(await ScalarAsync<bool>(
                conexaoExecucao,
                "SELECT has_schema_privilege('nea_loto_runtime', 'public', 'CREATE');"));

            Assert.True(await ScalarAsync<bool>(
                conexaoExecucao,
                "SELECT has_table_privilege('nea_loto_runtime', c.oid, 'UPDATE') FROM pg_class c JOIN pg_namespace n ON n.oid = c.relnamespace WHERE n.nspname = 'public' AND c.relname = 'rodadas';"));
            Assert.False(await ScalarAsync<bool>(
                conexaoExecucao,
                "SELECT has_table_privilege('nea_loto_runtime', c.oid, 'DELETE') FROM pg_class c JOIN pg_namespace n ON n.oid = c.relnamespace WHERE n.nspname = 'public' AND c.relname = 'rodadas';"));

            Assert.True(await ScalarAsync<bool>(
                conexaoExecucao,
                "SELECT has_table_privilege('nea_loto_runtime', c.oid, 'UPDATE') FROM pg_class c JOIN pg_namespace n ON n.oid = c.relnamespace WHERE n.nspname = 'public' AND c.relname = 'agendamentos_rodada';"));
            Assert.True(await ScalarAsync<bool>(
                conexaoExecucao,
                "SELECT has_table_privilege('nea_loto_runtime', c.oid, 'UPDATE') FROM pg_class c JOIN pg_namespace n ON n.oid = c.relnamespace WHERE n.nspname = 'public' AND c.relname = 'configuracoes_premiacao_rodada';"));
            Assert.False(await ScalarAsync<bool>(
                conexaoExecucao,
                "SELECT has_table_privilege('nea_loto_runtime', c.oid, 'DELETE') FROM pg_class c JOIN pg_namespace n ON n.oid = c.relnamespace WHERE n.nspname = 'public' AND c.relname = 'agendamentos_rodada';"));
            Assert.False(await ScalarAsync<bool>(
                conexaoExecucao,
                "SELECT has_table_privilege('nea_loto_runtime', c.oid, 'UPDATE') FROM pg_class c JOIN pg_namespace n ON n.oid = c.relnamespace WHERE n.nspname = 'public' AND c.relname = 'eventos_agendamento_rodada';"));
            Assert.False(await ScalarAsync<bool>(
                conexaoExecucao,
                "SELECT has_table_privilege('nea_loto_runtime', c.oid, 'DELETE') FROM pg_class c JOIN pg_namespace n ON n.oid = c.relnamespace WHERE n.nspname = 'public' AND c.relname = 'eventos_agendamento_rodada';"));
            Assert.True(await ScalarAsync<bool>(
                conexaoExecucao,
                "SELECT has_table_privilege('nea_loto_audit_reader', c.oid, 'SELECT') FROM pg_class c JOIN pg_namespace n ON n.oid = c.relnamespace WHERE n.nspname = 'public' AND c.relname = 'eventos_agendamento_rodada';"));
            Assert.False(await ScalarAsync<bool>(
                conexaoExecucao,
                "SELECT has_table_privilege('nea_loto_audit_reader', c.oid, 'INSERT') FROM pg_class c JOIN pg_namespace n ON n.oid = c.relnamespace WHERE n.nspname = 'public' AND c.relname = 'eventos_agendamento_rodada';"));

            Assert.True(await ScalarAsync<bool>(
                conexaoExecucao,
                "SELECT has_table_privilege('nea_loto_audit_reader', c.oid, 'SELECT') FROM pg_class c JOIN pg_namespace n ON n.oid = c.relnamespace WHERE n.nspname = 'public' AND c.relname = 'rodadas';"));
            Assert.False(await ScalarAsync<bool>(
                conexaoExecucao,
                "SELECT has_table_privilege('nea_loto_audit_reader', c.oid, 'INSERT') FROM pg_class c JOIN pg_namespace n ON n.oid = c.relnamespace WHERE n.nspname = 'public' AND c.relname = 'rodadas';"));

            Assert.True(await ScalarAsync<bool>(
                conexaoExecucao,
                "SELECT has_function_privilege('nea_loto_runtime', p.oid, 'EXECUTE') FROM pg_proc p JOIN pg_namespace n ON n.oid = p.pronamespace WHERE n.nspname = 'public' AND p.proname = 'validar_matriz_cartela_90' LIMIT 1;"));

            var rodadaRuntimeId = Guid.NewGuid();
            var agendamentoRuntimeId = Guid.NewGuid();
            var eventoAgendamentoId = Guid.NewGuid();
            await ExecuteAsync(conexaoExecucao, "SET ROLE nea_loto_schema_owner;");
            await ExecuteAsync(conexaoExecucao,
                "CREATE TABLE public.validacao_privilegios_futuros (id integer PRIMARY KEY, valor text NOT NULL);");
            await ExecuteAsync(conexaoExecucao,
                "INSERT INTO public.validacao_privilegios_futuros (id, valor) VALUES (1, 'inicial');");
            await ExecuteAsync(conexaoExecucao,
                $"INSERT INTO public.rodadas (id, estado) VALUES ('{rodadaRuntimeId}', 'RASCUNHO');");
            await ExecuteAsync(conexaoExecucao, $"""
                INSERT INTO public.agendamentos_rodada
                    (id, rodada_id, programada_para_utc, estado, criado_por_sub, criado_em_utc, atualizado_em_utc)
                VALUES ('{agendamentoRuntimeId}', '{rodadaRuntimeId}', now() + interval '1 hour',
                    'AGENDADO', 'teste:privilegios', now(), now());
                """);
            await ExecuteAsync(conexaoExecucao, $"""
                INSERT INTO public.eventos_agendamento_rodada
                    (id, agendamento_id, tipo_evento, ator_referencia, programada_para_utc, ocorrido_em_utc)
                VALUES ('{eventoAgendamentoId}', '{agendamentoRuntimeId}', 'CRIADO',
                    'teste:privilegios', now() + interval '1 hour', now());
                """);
            await ExecuteAsync(conexaoExecucao, "RESET ROLE;");

            Assert.True(await ScalarAsync<bool>(conexaoExecucao,
                "SELECT has_table_privilege('nea_loto_runtime', c.oid, 'SELECT') FROM pg_class c JOIN pg_namespace n ON n.oid = c.relnamespace WHERE n.nspname = 'public' AND c.relname = 'validacao_privilegios_futuros';"));
            Assert.True(await ScalarAsync<bool>(conexaoExecucao,
                "SELECT has_table_privilege('nea_loto_runtime', c.oid, 'INSERT') FROM pg_class c JOIN pg_namespace n ON n.oid = c.relnamespace WHERE n.nspname = 'public' AND c.relname = 'validacao_privilegios_futuros';"));
            Assert.False(await ScalarAsync<bool>(conexaoExecucao,
                "SELECT has_table_privilege('nea_loto_runtime', c.oid, 'UPDATE') FROM pg_class c JOIN pg_namespace n ON n.oid = c.relnamespace WHERE n.nspname = 'public' AND c.relname = 'validacao_privilegios_futuros';"));
            Assert.True(await ScalarAsync<bool>(conexaoExecucao,
                "SELECT has_table_privilege('nea_loto_audit_reader', c.oid, 'SELECT') FROM pg_class c JOIN pg_namespace n ON n.oid = c.relnamespace WHERE n.nspname = 'public' AND c.relname = 'validacao_privilegios_futuros';"));
            Assert.False(await ScalarAsync<bool>(conexaoExecucao,
                "SELECT has_table_privilege('nea_loto_audit_reader', c.oid, 'INSERT') FROM pg_class c JOIN pg_namespace n ON n.oid = c.relnamespace WHERE n.nspname = 'public' AND c.relname = 'validacao_privilegios_futuros';"));

            var senhaRuntime = $"Runtime-{Guid.NewGuid():N}-Teste";
            var senhaAuditor = $"Auditor-{Guid.NewGuid():N}-Teste";
            var senhaMigrador = $"Migrador-{Guid.NewGuid():N}-Teste";
            await ExecuteAsync(conexaoBootstrap, $"ALTER ROLE {Q(runtime)} PASSWORD '{senhaRuntime}';");
            await ExecuteAsync(conexaoBootstrap, $"ALTER ROLE {Q(auditor)} PASSWORD '{senhaAuditor}';");
            await ExecuteAsync(conexaoBootstrap, $"ALTER ROLE {Q(migrador)} PASSWORD '{senhaMigrador}';");

            var runtimeCs = new NpgsqlConnectionStringBuilder(superusuario.ConnectionString)
            {
                Database = banco,
                Username = runtime,
                Password = senhaRuntime,
                Pooling = false
            };
            await using (var fonteDadosRuntime = NpgsqlDataSource.Create(runtimeCs.ConnectionString))
            {
                var agoraRuntime = DateTimeOffset.UtcNow;
                var repositorioRodada = new RepositorioRodadaPostgreSQL(fonteDadosRuntime);
                var rodadaConfiguracaoId = await repositorioRodada.CriarAsync(
                    "teste:runtime",
                    agoraRuntime,
                    CancellationToken.None);
                await repositorioRodada.ConfigurarPremiacaoAsync(
                    rodadaConfiguracaoId,
                    new ConfiguracaoPremiacaoRodada(quadraHabilitada: true),
                    "teste:runtime",
                    agoraRuntime.AddSeconds(1),
                    CancellationToken.None);
                var configuracaoRuntime = await repositorioRodada.ObterConfiguracaoPremiacaoAsync(
                    rodadaConfiguracaoId, CancellationToken.None);
                Assert.NotNull(configuracaoRuntime);
                Assert.True(configuracaoRuntime.QuadraHabilitada);
                Assert.False(configuracaoRuntime.Congelada);

                var repositorioAgendamento = new RepositorioAgendamentoRodadaPostgreSQL(fonteDadosRuntime);
                await repositorioAgendamento.ReagendarAsync(
                    rodadaRuntimeId,
                    DateTimeOffset.UtcNow.AddHours(3),
                    "teste:runtime",
                    DateTimeOffset.UtcNow,
                    CancellationToken.None);

                await using (var conexaoVencimento = await fonteDadosRuntime.OpenConnectionAsync())
                {
                    await ExecuteAsync(conexaoVencimento, $"""
                        UPDATE public.agendamentos_rodada
                           SET programada_para_utc = now() - interval '1 minute',
                               atualizado_em_utc = now()
                         WHERE id = '{agendamentoRuntimeId}';
                        """);
                }

                var reservas = await repositorioAgendamento.ReservarVencidosAsync(
                    "teste:runtime",
                    1,
                    DateTimeOffset.UtcNow,
                    TimeSpan.FromMinutes(2),
                    CancellationToken.None);
                var reserva = Assert.Single(reservas);
                await repositorioAgendamento.MarcarExecutadoAsync(
                    reserva, DateTimeOffset.UtcNow, CancellationToken.None);
                var agendamentoFinal = await repositorioAgendamento.ObterPorRodadaAsync(
                    rodadaRuntimeId, CancellationToken.None);
                Assert.NotNull(agendamentoFinal);
                Assert.Equal("EXECUTADO", agendamentoFinal.Estado);
            }

            await using (var conexaoRuntime = new NpgsqlConnection(runtimeCs.ConnectionString))
            {
                await conexaoRuntime.OpenAsync();
                Assert.Equal("inicial", await ScalarAsync<string>(
                    conexaoRuntime,
                    "SELECT valor FROM public.validacao_privilegios_futuros WHERE id = 1;"));
                await ExecuteAsync(conexaoRuntime,
                    "INSERT INTO public.validacao_privilegios_futuros (id, valor) VALUES (2, 'runtime');");
                await ExecuteAsync(conexaoRuntime,
                    $"UPDATE public.rodadas SET estado = 'PRONTA' WHERE id = '{rodadaRuntimeId}';");
                await Assert.ThrowsAsync<PostgresException>(() => ExecuteAsync(conexaoRuntime,
                    $"DELETE FROM public.agendamentos_rodada WHERE id = '{agendamentoRuntimeId}';"));
                await Assert.ThrowsAsync<PostgresException>(() => ExecuteAsync(conexaoRuntime,
                    $"UPDATE public.eventos_agendamento_rodada SET detalhes = 'alterado' WHERE id = '{eventoAgendamentoId}';"));
                await Assert.ThrowsAsync<PostgresException>(() => ExecuteAsync(conexaoRuntime,
                    $"DELETE FROM public.eventos_agendamento_rodada WHERE id = '{eventoAgendamentoId}';"));
                await Assert.ThrowsAsync<PostgresException>(() => ExecuteAsync(conexaoRuntime,
                    "UPDATE public.validacao_privilegios_futuros SET valor = 'alterado' WHERE id = 1;"));
                await Assert.ThrowsAsync<PostgresException>(() => ExecuteAsync(conexaoRuntime,
                    "DELETE FROM public.validacao_privilegios_futuros WHERE id = 1;"));
                await Assert.ThrowsAsync<PostgresException>(() => ExecuteAsync(conexaoRuntime,
                    "CREATE TABLE public.tabela_proibida_runtime (id integer);"));
            }

            var auditorCs = new NpgsqlConnectionStringBuilder(superusuario.ConnectionString)
            {
                Database = banco,
                Username = auditor,
                Password = senhaAuditor,
                Pooling = false
            };
            await using (var conexaoAuditor = new NpgsqlConnection(auditorCs.ConnectionString))
            {
                await conexaoAuditor.OpenAsync();
                Assert.Equal(2L, await ScalarAsync<long>(
                    conexaoAuditor,
                    "SELECT count(*) FROM public.validacao_privilegios_futuros;"));
                await Assert.ThrowsAsync<PostgresException>(() => ExecuteAsync(conexaoAuditor,
                    "INSERT INTO public.validacao_privilegios_futuros (id, valor) VALUES (3, 'negado');"));
            }

            var migradorCs = new NpgsqlConnectionStringBuilder(superusuario.ConnectionString)
            {
                Database = banco,
                Username = migrador,
                Password = senhaMigrador,
                Pooling = false
            };
            await using (var conexaoMigrador = new NpgsqlConnection(migradorCs.ConnectionString))
            {
                await conexaoMigrador.OpenAsync();
                await Assert.ThrowsAsync<PostgresException>(() => ExecuteAsync(conexaoMigrador,
                    "CREATE TABLE public.tabela_proibida_migrador (id integer);"));
                await ExecuteAsync(conexaoMigrador, "SET ROLE nea_loto_schema_owner;");
                await ExecuteAsync(conexaoMigrador,
                    "CREATE TABLE public.tabela_criada_pelo_migrador (id integer);");
                await ExecuteAsync(conexaoMigrador,
                    "DROP TABLE public.tabela_criada_pelo_migrador;");
                await ExecuteAsync(conexaoMigrador, "RESET ROLE;");
            }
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

    private static async Task<(bool Inherit, bool CanSetRole, bool HasAdminOption)> ReadMembershipAsync(
        NpgsqlConnection conexao, string membro, string papel)
    {
        await using var comando = new NpgsqlCommand(
            """
            SELECT bool_or(m.inherit_option), bool_or(m.set_option), bool_or(m.admin_option)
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
        return (leitor.GetBoolean(0), leitor.GetBoolean(1), leitor.GetBoolean(2));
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
