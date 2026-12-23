using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using StackExchange.Redis;

namespace NeaLotoBingo.Api;

public static class ConfiguracaoSignalR
{
    public static ISignalRServerBuilder Adicionar(
        IServiceCollection servicos,
        IConfiguration configuracao,
        IHostEnvironment? ambiente = null)
    {
        var modoInstancia = configuracao["NEA_API_INSTANCE_MODE"] ?? "single";
        if (modoInstancia is not ("single" or "multi"))
            throw new InvalidOperationException(
                "NEA_API_INSTANCE_MODE deve ser 'single' ou 'multi'.");

        var conexaoRedis = configuracao["NEA_SIGNALR_REDIS_CONNECTION"];
        if (modoInstancia == "multi" && string.IsNullOrWhiteSpace(conexaoRedis))
            throw new InvalidOperationException(
                "NEA_SIGNALR_REDIS_CONNECTION é obrigatório quando NEA_API_INSTANCE_MODE=multi; inicialização interrompida para evitar SignalR local sem backplane.");

        if (modoInstancia == "multi" &&
            ambiente is not null &&
            !ambiente.IsDevelopment() &&
            !ambiente.IsEnvironment("Testing"))
        {
            var opcoesRedis = ConfigurationOptions.Parse(conexaoRedis!);
            if (!opcoesRedis.Ssl)
                throw new InvalidOperationException(
                    "Redis em modo multi fora de Development/Testing exige TLS (ssl=true).");
            if (string.IsNullOrWhiteSpace(opcoesRedis.Password))
                throw new InvalidOperationException(
                    "Redis em modo multi fora de Development/Testing exige autenticação por senha/ACL.");
        }

        var prefixoCanal = configuracao["NEA_SIGNALR_REDIS_CHANNEL_PREFIX"] ?? "nea-loto-bingo";
        if (string.IsNullOrWhiteSpace(prefixoCanal))
            throw new InvalidOperationException(
                "NEA_SIGNALR_REDIS_CHANNEL_PREFIX não pode ser vazio.");

        var signalR = servicos.AddSignalR();
        if (!string.IsNullOrWhiteSpace(conexaoRedis))
        {
            signalR.AddStackExchangeRedis(conexaoRedis, opcoes =>
            {
                opcoes.Configuration.AbortOnConnectFail = false;
                opcoes.Configuration.ConnectRetry = Math.Max(opcoes.Configuration.ConnectRetry, 5);
                opcoes.Configuration.ConnectTimeout = Math.Max(opcoes.Configuration.ConnectTimeout, 5000);
                opcoes.Configuration.KeepAlive = 60;
                opcoes.Configuration.ReconnectRetryPolicy = new ExponentialRetry(5000);
                opcoes.Configuration.ChannelPrefix = RedisChannel.Literal(prefixoCanal);
            });
        }

        return signalR;
    }
}
