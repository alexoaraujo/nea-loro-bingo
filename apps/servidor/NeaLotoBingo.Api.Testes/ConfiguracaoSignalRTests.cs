using Microsoft.Extensions.Configuration;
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

    private static IConfiguration CriarConfiguracao(
        params (string Chave, string Valor)[] valores)
    {
        var dados = valores.ToDictionary(item => item.Chave, item => (string?)item.Valor);
        return new ConfigurationBuilder().AddInMemoryCollection(dados).Build();
    }
}
