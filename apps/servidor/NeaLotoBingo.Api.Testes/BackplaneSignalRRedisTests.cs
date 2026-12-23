using System.Net;
using System.Net.Sockets;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;
using Xunit;

namespace NeaLotoBingo.Api.Testes;

public sealed class BackplaneSignalRRedisTests
{
    [Fact]
    public async Task EventoPublicadoNaInstanciaA_EEntregueAoClienteConectadoNaInstanciaB()
    {
        var redis = Environment.GetEnvironmentVariable("NEA_TEST_REDIS_CONNECTION")
            ?? throw new InvalidOperationException("NEA_TEST_REDIS_CONNECTION é obrigatório.");
        var prefixo = $"nea-test-{Guid.NewGuid():N}";
        var (portaA, portaB) = ObterPortasLivres();
        await using var instanciaA = await CriarInstanciaAsync(portaA, redis, prefixo);
        await using var instanciaB = await CriarInstanciaAsync(portaB, redis, prefixo);
        await using var clienteB = new HubConnectionBuilder()
            .WithUrl($"http://127.0.0.1:{portaB}/hubs/distribuicao", opcoes =>
            {
                opcoes.Transports = HttpTransportType.WebSockets;
            })
            .Build();

        var recebido = new TaskCompletionSource<string>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        clienteB.On<string>("Evento", payload => recebido.TrySetResult(payload));

        await clienteB.StartAsync();
        var hub = instanciaA.Services.GetRequiredService<IHubContext<HubDistribuicaoTeste>>();
        const string evento = "outbox-evento-redis-duas-instancias";
        await hub.Clients.All.SendAsync("Evento", evento);

        Assert.Equal(evento, await recebido.Task.WaitAsync(TimeSpan.FromSeconds(10)));
    }

    private static async Task<WebApplication> CriarInstanciaAsync(
        int porta, string redis, string prefixo)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls($"http://127.0.0.1:{porta}");
        builder.Services.AddSignalR().AddStackExchangeRedis(redis, options =>
        {
            options.Configuration.ChannelPrefix = RedisChannel.Literal(prefixo);
        });
        var app = builder.Build();
        app.MapHub<HubDistribuicaoTeste>("/hubs/distribuicao");
        await app.StartAsync();
        return app;
    }

    private static (int PortaA, int PortaB) ObterPortasLivres()
    {
        using var primeiro = new TcpListener(IPAddress.Loopback, 0);
        using var segundo = new TcpListener(IPAddress.Loopback, 0);
        primeiro.Start();
        segundo.Start();
        return (((IPEndPoint)primeiro.LocalEndpoint).Port,
            ((IPEndPoint)segundo.LocalEndpoint).Port);
    }
}

public sealed class HubDistribuicaoTeste : Hub { }
