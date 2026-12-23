using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using NeaLotoBingo.Api;
using Xunit;

namespace NeaLotoBingo.Api.Testes;

public sealed class ConfiguracaoSignalRTests
{
    [Fact]
    public void ModoMultiSemRedisFalhaFechado()
    {
        var configuracao = CriarConfiguracao(("NEA_API_INSTANCE_MODE", "multi"));
        var erro = Assert.Throws<InvalidOperationException>(() =>
            ConfiguracaoSignalR.Adicionar(new ServiceCollection(), configuracao));

        Assert.Contains("NEA_SIGNALR_REDIS_CONNECTION é obrigatório", erro.Message);
    }

    [Fact]
    public void ModoDesconhecidoERejeitado()
    {
        var configuracao = CriarConfiguracao(("NEA_API_INSTANCE_MODE", "cluster"));
        var erro = Assert.Throws<InvalidOperationException>(() =>
            ConfiguracaoSignalR.Adicionar(new ServiceCollection(), configuracao));

        Assert.Contains("deve ser 'single' ou 'multi'", erro.Message);
    }

    [Fact]
    public void ModoSingleSemRedisPreservaExecucaoLocal()
    {
        var configuracao = CriarConfiguracao();
        var servicos = new ServiceCollection();

        var resultado = ConfiguracaoSignalR.Adicionar(servicos, configuracao);

        Assert.NotNull(resultado);
        Assert.NotEmpty(servicos);
    }

    [Fact]
    public void ModoMultiComRedisRegistraBackplaneSemConectarDuranteConfiguracao()
    {
        var configuracao = CriarConfiguracao(
            ("NEA_API_INSTANCE_MODE", "multi"),
            ("NEA_SIGNALR_REDIS_CONNECTION", "localhost:6379"),
            ("NEA_SIGNALR_REDIS_CHANNEL_PREFIX", "nea-test-homologacao"));
        var servicos = new ServiceCollection();

        var resultado = ConfiguracaoSignalR.Adicionar(servicos, configuracao);

        Assert.NotNull(resultado);
        Assert.NotEmpty(servicos);
    }


    [Fact]
    public void ModoMultiEmProducaoRejeitaRedisSemTls()
    {
        var configuracao = CriarConfiguracao(
            ("NEA_API_INSTANCE_MODE", "multi"),
            ("NEA_SIGNALR_REDIS_CONNECTION", "localhost:6379,password=segredo"));
        var erro = Assert.Throws<InvalidOperationException>(() =>
            ConfiguracaoSignalR.Adicionar(new ServiceCollection(), configuracao, new AmbienteFake()));
        Assert.Contains("exige TLS", erro.Message);
    }

    [Fact]
    public void ModoMultiEmProducaoRejeitaRedisSemAutenticacao()
    {
        var configuracao = CriarConfiguracao(
            ("NEA_API_INSTANCE_MODE", "multi"),
            ("NEA_SIGNALR_REDIS_CONNECTION", "localhost:6379,ssl=true"));
        var erro = Assert.Throws<InvalidOperationException>(() =>
            ConfiguracaoSignalR.Adicionar(new ServiceCollection(), configuracao, new AmbienteFake()));
        Assert.Contains("exige autenticação", erro.Message);
    }

    [Fact]
    public void ModoMultiEmProducaoAceitaRedisComTlsEAutenticacao()
    {
        var configuracao = CriarConfiguracao(
            ("NEA_API_INSTANCE_MODE", "multi"),
            ("NEA_SIGNALR_REDIS_CONNECTION", "localhost:6379,ssl=true,user=nea_signalr,password=segredo"),
            ("NEA_SIGNALR_REDIS_CHANNEL_PREFIX", "nea-production-test"));
        var resultado = ConfiguracaoSignalR.Adicionar(
            new ServiceCollection(), configuracao, new AmbienteFake());
        Assert.NotNull(resultado);
    }

    [Fact]
    public void ModoMultiEmTestingPermiteRedisLocalSemTls()
    {
        var configuracao = CriarConfiguracao(
            ("NEA_API_INSTANCE_MODE", "multi"),
            ("NEA_SIGNALR_REDIS_CONNECTION", "localhost:6379"));
        var ambiente = new AmbienteFake { EnvironmentName = "Testing" };
        var resultado = ConfiguracaoSignalR.Adicionar(
            new ServiceCollection(), configuracao, ambiente);
        Assert.NotNull(resultado);
    }

    private sealed class AmbienteFake : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Production;
        public string ApplicationName { get; set; } = "NeaLotoBingo.Tests";
        public string ContentRootPath { get; set; } = Directory.GetCurrentDirectory();
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private static IConfiguration CriarConfiguracao(
        params (string Chave, string Valor)[] valores)
    {
        var dados = valores.ToDictionary(item => item.Chave, item => (string?)item.Valor);
        return new ConfigurationBuilder().AddInMemoryCollection(dados).Build();
    }
}