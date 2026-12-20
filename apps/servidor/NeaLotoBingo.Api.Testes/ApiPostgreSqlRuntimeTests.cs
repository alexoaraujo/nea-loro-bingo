using System.Net;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Npgsql;
using Xunit;

namespace NeaLotoBingo.Api.Testes;

[CollectionDefinition("BancoRuntime", DisableParallelization = true)]
public sealed class BancoRuntimeCollection { }

[Collection("BancoRuntime")]
public sealed class ApiPostgreSqlRuntimeTests
{
    [Fact]
    public async Task ApiUsaCredencialRuntimeRestritaParaConsultarProntidao()
    {
        var connectionStringBootstrap = Environment.GetEnvironmentVariable("NEA_SECURITY_TEST_DATABASE_URL")
            ?? throw new InvalidOperationException(
                "Defina NEA_SECURITY_TEST_DATABASE_URL para executar o teste da API com papel runtime.");

        var bootstrapBuilder = new NpgsqlConnectionStringBuilder(connectionStringBootstrap)
        {
            Pooling = false
        };
        await using var bootstrap = new NpgsqlConnection(bootstrapBuilder.ConnectionString);
        await bootstrap.OpenAsync();

        var sufixo = Guid.NewGuid().ToString("N");
        var banco = $"nea_api_runtime_{sufixo}";
        var papel = $"nea_api_runtime_{sufixo}";
        var senha = $"Runtime-{sufixo}-Teste";
        var bancoCriado = false;
        var papelCriado = false;

        var runtimeBuilder = new NpgsqlConnectionStringBuilder(connectionStringBootstrap)
        {
            Database = banco,
            Username = papel,
            Password = senha,
            Pooling = false
        };

        var valorAnteriorBanco = Environment.GetEnvironmentVariable("NEA_DATABASE_URL");

        try
        {
            await ExecutarAsync(bootstrap,
                $"CREATE ROLE {Q(papel)} LOGIN PASSWORD '{EscaparLiteral(senha)}' NOSUPERUSER NOCREATEDB NOCREATEROLE NOREPLICATION NOBYPASSRLS;");
            papelCriado = true;

            // Sem OWNER explícito, PostgreSQL atribui o banco ao usuário que executa CREATE DATABASE.
            await ExecutarAsync(bootstrap,
                $"CREATE DATABASE {Q(banco)};");
            bancoCriado = true;

            await ExecutarAsync(bootstrap,
                $"GRANT CONNECT ON DATABASE {Q(banco)} TO {Q(papel)};");

            Environment.SetEnvironmentVariable("NEA_DATABASE_URL", runtimeBuilder.ConnectionString);

            using var fabrica = new FabricaApiRuntimeRestritaTeste();
            using var cliente = fabrica.CreateClient();
            using var resposta = await cliente.GetAsync("/api/v1/prontidao");

            Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
            var corpo = await resposta.Content.ReadAsStringAsync();
            Assert.Contains("pronto", corpo, StringComparison.OrdinalIgnoreCase);

            await using var runtime = new NpgsqlConnection(runtimeBuilder.ConnectionString);
            await runtime.OpenAsync();
            await using var comandoProibido = new NpgsqlCommand(
                "CREATE TABLE public.runtime_nao_pode_criar (id integer);", runtime);
            var erro = await Assert.ThrowsAsync<PostgresException>(
                () => comandoProibido.ExecuteNonQueryAsync());
            Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, erro.SqlState);

            Assert.False(await ScalarAsync<bool>(
                runtime,
                "SELECT rolsuper FROM pg_roles WHERE rolname = current_user;"));
            Assert.False(await ScalarAsync<bool>(
                runtime,
                "SELECT rolcreaterole FROM pg_roles WHERE rolname = current_user;"));
            Assert.False(await ScalarAsync<bool>(
                runtime,
                "SELECT rolcreatedb FROM pg_roles WHERE rolname = current_user;"));
        }
        finally
        {
            Environment.SetEnvironmentVariable("NEA_DATABASE_URL", valorAnteriorBanco);

            if (bancoCriado)
                await ExecutarAsync(bootstrap, $"DROP DATABASE IF EXISTS {Q(banco)} WITH (FORCE);");

            if (papelCriado)
                await ExecutarAsync(bootstrap, $"DROP ROLE IF EXISTS {Q(papel)};");
        }
    }

    [Fact]
    public async Task RotasDeSalaOperamComSchemaMigradoEPrivilegiosRuntimeMinimos()
    {
        var connectionStringBootstrap = Environment.GetEnvironmentVariable("NEA_SECURITY_TEST_DATABASE_URL")
            ?? throw new InvalidOperationException(
                "Defina NEA_SECURITY_TEST_DATABASE_URL para executar a integração HTTP com schema migrado.");

        var bootstrapBuilder = new NpgsqlConnectionStringBuilder(connectionStringBootstrap)
        {
            Pooling = false
        };
        await using var bootstrap = new NpgsqlConnection(bootstrapBuilder.ConnectionString);
        await bootstrap.OpenAsync();

        var sufixo = Guid.NewGuid().ToString("N");
        var banco = $"nea_api_schema_runtime_{sufixo}";
        var senhaRuntime = $"Runtime-{sufixo}-Schema";
        var bancoCriado = false;
        var valorAnteriorBanco = Environment.GetEnvironmentVariable("NEA_DATABASE_URL");

        var papeis = new[]
        {
            "nea_loto_schema_owner",
            "nea_loto_migrator",
            "nea_loto_runtime",
            "nea_loto_audit_reader"
        };

        try
        {
            var papeisExistentes = await ScalarAsync<int>(
                bootstrap,
                "SELECT count(*)::int FROM pg_roles WHERE rolname = ANY(@nomes);",
                papeis);
            Assert.Equal(0, papeisExistentes);

            await ExecutarAsync(bootstrap, $"CREATE DATABASE {Q(banco)};");
            bancoCriado = true;

            var adminBuilder = new NpgsqlConnectionStringBuilder(connectionStringBootstrap)
            {
                Database = banco,
                Pooling = false
            };
            await using var admin = new NpgsqlConnection(adminBuilder.ConnectionString);
            await admin.OpenAsync();

            var bootstrapPath = Path.Combine(
                AppContext.BaseDirectory, "Seguranca", "00_bootstrap_proprietario_neon.sql");
            var grantsPath = Path.Combine(
                AppContext.BaseDirectory, "Seguranca", "01_papeis_e_grants_neon.sql");
            Assert.True(File.Exists(bootstrapPath), "O bootstrap do papel proprietário deve estar na saída dos testes.");
            Assert.True(File.Exists(grantsPath), "O script de privilégios deve estar na saída dos testes.");

            await ExecutarAsync(admin, await File.ReadAllTextAsync(bootstrapPath), timeoutSeconds: 90);
            await ExecutarAsync(admin, "SET ROLE nea_loto_schema_owner;");

            var diretorioMigracoes = Path.Combine(AppContext.BaseDirectory, "Migrations");
            Assert.True(Directory.Exists(diretorioMigracoes), "As migrations devem estar na saída dos testes.");
            var migrations = Directory.GetFiles(diretorioMigracoes, "*.sql")
                .OrderBy(Path.GetFileName, StringComparer.Ordinal)
                .ToArray();
            Assert.NotEmpty(migrations);

            foreach (var migrationPath in migrations)
                await ExecutarAsync(admin, await File.ReadAllTextAsync(migrationPath), timeoutSeconds: 90);

            await ExecutarAsync(admin, "RESET ROLE;");
            await ExecutarAsync(admin, await File.ReadAllTextAsync(grantsPath), timeoutSeconds: 90);
            await ExecutarAsync(admin,
                $"ALTER ROLE nea_loto_runtime PASSWORD '{EscaparLiteral(senhaRuntime)}';");

            var runtimeBuilder = new NpgsqlConnectionStringBuilder(adminBuilder.ConnectionString)
            {
                Username = "nea_loto_runtime",
                Password = senhaRuntime,
                Pooling = false
            };

            Guid salaId;
            Environment.SetEnvironmentVariable("NEA_DATABASE_URL", runtimeBuilder.ConnectionString);

            using (var fabrica = new FabricaApiRuntimeRestritaTeste())
            using (var cliente = fabrica.CreateClient())
            {
                using var criarSala = new HttpRequestMessage(HttpMethod.Post, "/api/v1/salas")
                {
                    Content = JsonContent.Create(new
                    {
                        nome = "Sala Runtime Integrada",
                        descricao = "Criada pela API com papel runtime restrito.",
                        tipoAcesso = "PUBLICA",
                        capacidadeJogadores = (short)12
                    })
                };
                criarSala.Headers.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue(
                        "Bearer", CriarToken("oidc|operador-runtime", "operador"));

                using var respostaCriacao = await cliente.SendAsync(criarSala);
                Assert.Equal(HttpStatusCode.Created, respostaCriacao.StatusCode);
                using var documentoCriacao = JsonDocument.Parse(
                    await respostaCriacao.Content.ReadAsStringAsync());
                salaId = documentoCriacao.RootElement.GetProperty("id").GetGuid();

                foreach (var estado in new[] { "INATIVA", "ATIVA" })
                {
                    using var alterarEstado = new HttpRequestMessage(
                        HttpMethod.Put, $"/api/v1/salas/{salaId}/estado")
                    {
                        Content = JsonContent.Create(new { estado })
                    };
                    alterarEstado.Headers.Authorization =
                        new System.Net.Http.Headers.AuthenticationHeaderValue(
                            "Bearer", CriarToken("oidc|operador-runtime", "operador"));
                    using var respostaEstado = await cliente.SendAsync(alterarEstado);
                    Assert.Equal(HttpStatusCode.OK, respostaEstado.StatusCode);
                }

                using var listarSalas = new HttpRequestMessage(HttpMethod.Get, "/api/v1/salas");
                listarSalas.Headers.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue(
                        "Bearer", CriarToken("oidc|jogador-runtime", "jogador"));

                using var respostaLista = await cliente.SendAsync(listarSalas);
                Assert.Equal(HttpStatusCode.OK, respostaLista.StatusCode);
                var corpo = await respostaLista.Content.ReadAsStringAsync();
                Assert.Contains("Sala Runtime Integrada", corpo);

                using var criarRodada = new HttpRequestMessage(
                    HttpMethod.Post, $"/api/v1/salas/{salaId}/rodadas");
                criarRodada.Headers.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue(
                        "Bearer", CriarToken("oidc|operador-runtime", "operador"));
                using var respostaRodada = await cliente.SendAsync(criarRodada);
                Assert.Equal(HttpStatusCode.Created, respostaRodada.StatusCode);
                using var documentoRodada = JsonDocument.Parse(
                    await respostaRodada.Content.ReadAsStringAsync());
                var rodadaId = documentoRodada.RootElement.GetProperty("rodadaId").GetGuid();

                using var consultarPainel = new HttpRequestMessage(
                    HttpMethod.Get, $"/api/v1/painel-publico/rodadas/{rodadaId}");
                using var respostaPainel = await cliente.SendAsync(consultarPainel);
                Assert.Equal(HttpStatusCode.OK, respostaPainel.StatusCode);
                var corpoPainel = await respostaPainel.Content.ReadAsStringAsync();
                Assert.Contains("Sala Runtime Integrada", corpoPainel);
                Assert.Contains("RASCUNHO", corpoPainel);
            }

            await using (var runtime = new NpgsqlConnection(runtimeBuilder.ConnectionString))
            {
                await runtime.OpenAsync();
                await using var deleteProibido = new NpgsqlCommand(
                    "DELETE FROM public.salas;", runtime);
                var erroDelete = await Assert.ThrowsAsync<PostgresException>(
                    () => deleteProibido.ExecuteNonQueryAsync());
                Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, erroDelete.SqlState);
            }

            var senhaAuditor = $"Auditor-{sufixo}-Schema";
            await ExecutarAsync(admin,
                $"ALTER ROLE nea_loto_audit_reader PASSWORD '{EscaparLiteral(senhaAuditor)}';");
            var auditorBuilder = new NpgsqlConnectionStringBuilder(adminBuilder.ConnectionString)
            {
                Username = "nea_loto_audit_reader",
                Password = senhaAuditor,
                Pooling = false
            };

            Environment.SetEnvironmentVariable("NEA_DATABASE_URL", auditorBuilder.ConnectionString);
            using (var fabricaAuditor = new FabricaApiRuntimeRestritaTeste())
            using (var clienteAuditor = fabricaAuditor.CreateClient())
            {
                using var consultarAuditoria = new HttpRequestMessage(
                    HttpMethod.Get, $"/api/v1/auditoria/salas/{salaId}/eventos");
                consultarAuditoria.Headers.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue(
                        "Bearer", CriarToken("oidc|auditor-runtime", "auditor"));

                using var respostaAuditoria = await clienteAuditor.SendAsync(consultarAuditoria);
                Assert.Equal(HttpStatusCode.OK, respostaAuditoria.StatusCode);
                var corpoAuditoria = await respostaAuditoria.Content.ReadAsStringAsync();
                Assert.Contains("INATIVA", corpoAuditoria);
                Assert.Contains("ATIVA", corpoAuditoria);
            }

            await using (var auditor = new NpgsqlConnection(auditorBuilder.ConnectionString))
            {
                await auditor.OpenAsync();
                await using var updateProibido = new NpgsqlCommand(
                    $"UPDATE public.salas SET nome = 'alteracao-negada' WHERE id = '{salaId}';",
                    auditor);
                var erroUpdate = await Assert.ThrowsAsync<PostgresException>(
                    () => updateProibido.ExecuteNonQueryAsync());
                Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, erroUpdate.SqlState);
            }
        }
        finally
        {
            Environment.SetEnvironmentVariable("NEA_DATABASE_URL", valorAnteriorBanco);

            if (bancoCriado)
                await ExecutarAsync(bootstrap, $"DROP DATABASE IF EXISTS {Q(banco)} WITH (FORCE);");

            foreach (var papel in papeis.Reverse())
                await ExecutarAsync(bootstrap, $"DROP ROLE IF EXISTS {Q(papel)};");
        }
    }

    private static string CriarToken(string sub, string papel)
    {
        var chave = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes("NEA-API-RUNTIME-TEST-KEY-32-BYTES"));
        var credenciais = new SigningCredentials(chave, SecurityAlgorithms.HmacSha256);
        var agora = DateTime.UtcNow;
        var token = new JwtSecurityToken(
            issuer: "https://runtime-test.nea.invalid/",
            audience: "https://runtime-api.nea.invalid",
            claims:
            [
                new Claim("sub", sub),
                new Claim("name", "Identidade runtime de teste"),
                new Claim("role", papel)
            ],
            notBefore: agora.AddSeconds(-5),
            expires: agora.AddMinutes(5),
            signingCredentials: credenciais);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static async Task ExecutarAsync(
        NpgsqlConnection conexao, string sql, int timeoutSeconds = 30)
    {
        await using var comando = new NpgsqlCommand(sql, conexao)
        {
            CommandTimeout = timeoutSeconds
        };
        await comando.ExecuteNonQueryAsync();
    }

    private static async Task<T> ScalarAsync<T>(NpgsqlConnection conexao, string sql)
    {
        await using var comando = new NpgsqlCommand(sql, conexao);
        var valor = await comando.ExecuteScalarAsync();
        return (T)Convert.ChangeType(valor!, typeof(T));
    }

    private static async Task<T> ScalarAsync<T>(
        NpgsqlConnection conexao, string sql, string[] nomes)
    {
        await using var comando = new NpgsqlCommand(sql, conexao);
        comando.Parameters.AddWithValue("nomes", nomes);
        var valor = await comando.ExecuteScalarAsync();
        return (T)Convert.ChangeType(valor!, typeof(T));
    }

    private static string Q(string identificador) =>
        "\"" + identificador.Replace("\"", "\"\"") + "\"";

    private static string EscaparLiteral(string valor) =>
        valor.Replace("'", "''");
}

public sealed class FabricaApiRuntimeRestritaTeste : WebApplicationFactory<Program>
{
    private static readonly SymmetricSecurityKey ChaveJwt = new(
        Encoding.UTF8.GetBytes("NEA-API-RUNTIME-TEST-KEY-32-BYTES"));

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureTestServices(servicos =>
        {
            servicos.Configure<JwtBearerOptions>(
                JwtBearerDefaults.AuthenticationScheme, opcoes =>
                {
                    opcoes.Authority = null;
                    opcoes.RequireHttpsMetadata = false;
                    opcoes.MapInboundClaims = false;
                    opcoes.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidIssuer = "https://runtime-test.nea.invalid/",
                        ValidateAudience = true,
                        ValidAudience = "https://runtime-api.nea.invalid",
                        ValidateLifetime = true,
                        RequireExpirationTime = true,
                        ValidateIssuerSigningKey = true,
                        IssuerSigningKey = ChaveJwt,
                        NameClaimType = "name",
                        RoleClaimType = "role",
                        ClockSkew = TimeSpan.Zero
                    };
                });

            var hosted = servicos
                .Where(descritor =>
                    descritor.ServiceType == typeof(IHostedService) &&
                    (descritor.ImplementationType == typeof(NeaLotoBingo.Api.Servicos.TrabalhadorAgendamentoRodadas) ||
                     descritor.ImplementationType == typeof(NeaLotoBingo.Api.Servicos.PublicadorOutboxSignalR)))
                .ToArray();

            foreach (var descritor in hosted)
                servicos.Remove(descritor);
        });
    }
}
