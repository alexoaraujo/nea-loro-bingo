using System.Net;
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

    private static async Task ExecutarAsync(NpgsqlConnection conexao, string sql)
    {
        await using var comando = new NpgsqlCommand(sql, conexao);
        await comando.ExecuteNonQueryAsync();
    }

    private static async Task<T> ScalarAsync<T>(NpgsqlConnection conexao, string sql)
    {
        await using var comando = new NpgsqlCommand(sql, conexao);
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
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureTestServices(servicos =>
        {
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
