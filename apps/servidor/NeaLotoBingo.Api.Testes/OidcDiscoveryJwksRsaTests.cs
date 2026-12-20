using Xunit;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace NeaLotoBingo.Api.Testes;

/// <summary>
/// Provedor OIDC efêmero: publica discovery e JWKS RSA/RS256 por HTTP
/// dentro do processo de testes. Não representa um tenant externo.
/// </summary>
public sealed class FabricaApiOidcRsaTeste : WebApplicationFactory<Program>
{
    private readonly bool? _usarLkg;

    public FabricaApiOidcRsaTeste()
        : this(null)
    {
    }

    public FabricaApiOidcRsaTeste(bool? usarLkg)
    {
        _usarLkg = usarLkg;
    }

    public const string Emissor = "https://oidc-local.nea.invalid/";
    public const string Audiencia = "https://api-local.nea.invalid";
    public const string Kid = "nea-oidc-rsa-test-2026";
    public const string KidRotacao = "nea-oidc-rsa-next-2026";
    public static readonly RSA ChavePrivada = RSA.Create(2048);
    public static readonly RSA ChavePrivadaRotacao = RSA.Create(2048);
    public static bool PublicarSomenteChaveAtual { get; set; }
    public static bool PublicarSomenteChaveRotacao { get; set; }
    private static int _contagemLeiturasJwks;
    public static int ContagemLeiturasJwks => Volatile.Read(ref _contagemLeiturasJwks);
    public static void ReiniciarContagemJwks() => Interlocked.Exchange(ref _contagemLeiturasJwks, 0);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        if (_usarLkg.HasValue)
        {
            builder.ConfigureAppConfiguration((_, configuracao) =>
                configuracao.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["NEA_OIDC_USE_LAST_KNOWN_GOOD_CONFIGURATION"] = _usarLkg.Value.ToString()
                }));
        }
        builder.ConfigureTestServices(servicos =>
        {
            servicos.Configure<JwtBearerOptions>(
                JwtBearerDefaults.AuthenticationScheme, opcoes =>
                {
                    opcoes.Authority = Emissor;
                    opcoes.MetadataAddress = $"{Emissor}.well-known/openid-configuration";
                    opcoes.RequireHttpsMetadata = false;
                    opcoes.RefreshOnIssuerKeyNotFound = true;
                    opcoes.Backchannel = new HttpClient(new ProvedorOidcHttpHandler());
                    opcoes.MapInboundClaims = false;
                    opcoes.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidIssuer = Emissor,
                        ValidateAudience = true,
                        ValidAudience = Audiencia,
                        ValidateLifetime = true,
                        RequireExpirationTime = true,
                        ValidateIssuerSigningKey = true,
                        NameClaimType = "name",
                        RoleClaimType = "role",
                        ClockSkew = TimeSpan.Zero
                    };
                });
        });
    }

    public static string CriarToken(
        string sub,
        string papel = "jogador",
        string? emissor = null,
        string? audiencia = null,
        DateTime? inicio = null,
        DateTime? fim = null,
        RSA? chaveAssinatura = null,
        string kid = Kid)
    {
        var agora = DateTime.UtcNow;
        var chave = new RsaSecurityKey(chaveAssinatura ?? ChavePrivada) { KeyId = kid };
        var credenciais = new SigningCredentials(chave, SecurityAlgorithms.RsaSha256);
        var token = new JwtSecurityToken(
            issuer: emissor ?? Emissor,
            audience: audiencia ?? Audiencia,
            claims:
            [
                new Claim("sub", sub),
                new Claim("name", "Jogador OIDC RSA de teste"),
                new Claim("role", papel)
            ],
            notBefore: inicio ?? agora.AddSeconds(-5),
            expires: fim ?? agora.AddMinutes(5),
            signingCredentials: credenciais);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private sealed class ProvedorOidcHttpHandler : HttpMessageHandler
    {
        private static object CriarJwk(RSA chave, string kid)
        {
            var parametros = chave.ExportParameters(false);
            return new
            {
                kty = "RSA",
                use = "sig",
                alg = "RS256",
                kid,
                n = Base64UrlEncoder.Encode(parametros.Modulus!),
                e = Base64UrlEncoder.Encode(parametros.Exponent!)
            };
        }
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage requisicao,
            CancellationToken cancelamento)
        {
            var caminho = requisicao.RequestUri?.AbsolutePath;
            string json;

            if (caminho == "/.well-known/openid-configuration")
            {
                json = $$"""
                {
                  "issuer": "{{Emissor}}",
                  "jwks_uri": "{{Emissor}}jwks.json",
                  "authorization_endpoint": "{{Emissor}}authorize",
                  "token_endpoint": "{{Emissor}}token",
                  "response_types_supported": ["code"],
                  "subject_types_supported": ["public"],
                  "id_token_signing_alg_values_supported": ["RS256"]
                }
                """;
            }
            else if (caminho == "/jwks.json")
            {
                Interlocked.Increment(ref _contagemLeiturasJwks);
                object[] chaves = PublicarSomenteChaveAtual
                    ? [CriarJwk(ChavePrivada, Kid)]
                    : PublicarSomenteChaveRotacao
                        ? [CriarJwk(ChavePrivadaRotacao, KidRotacao)]
                        : [CriarJwk(ChavePrivada, Kid), CriarJwk(ChavePrivadaRotacao, KidRotacao)];
                json = JsonSerializer.Serialize(new { keys = chaves });
            }
            else
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
            }

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            });
        }
    }
}

public sealed class OidcDiscoveryJwksRsaTests : IClassFixture<FabricaApiOidcRsaTeste>
{
    private readonly HttpClient _cliente;

    public OidcDiscoveryJwksRsaTests(FabricaApiOidcRsaTeste fabrica)
    {
        _cliente = fabrica.CreateClient();
    }

    [Fact]
    public void LkgPermaneceHabilitadoPorPadraoQuandoNaoConfigurado()
    {
        using var fabrica = new FabricaApiOidcRsaTeste();
        using var cliente = fabrica.CreateClient();
        var opcoesJwt = fabrica.Services
            .GetRequiredService<IOptionsMonitor<JwtBearerOptions>>()
            .Get(JwtBearerDefaults.AuthenticationScheme);
        var gerenciador = Assert.IsAssignableFrom<BaseConfigurationManager>(
            opcoesJwt.ConfigurationManager);

        Assert.True(gerenciador.UseLastKnownGoodConfiguration);
    }

    [Fact]
    public async Task DiscoveryEJwksRS256ValidamTokenEIdentidade()
    {
        using var requisicao = CriarRequisicao(
            FabricaApiOidcRsaTeste.CriarToken("oidc|rsa-jogador"));
        using var resposta = await _cliente.SendAsync(requisicao);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var corpo = await resposta.Content.ReadAsStringAsync();
        Assert.Contains("oidc|rsa-jogador", corpo);
        Assert.Contains("jogador", corpo);
    }

    [Fact]
    public async Task ChaveSeguinteEhAceitaDuranteJanelaDeSobreposicaoJWKS()
    {
        using var requisicao = CriarRequisicao(
            FabricaApiOidcRsaTeste.CriarToken(
                "oidc|rsa-chave-seguinte",
                chaveAssinatura: FabricaApiOidcRsaTeste.ChavePrivadaRotacao,
                kid: FabricaApiOidcRsaTeste.KidRotacao));
        using var resposta = await _cliente.SendAsync(requisicao);

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var corpo = await resposta.Content.ReadAsStringAsync();
        Assert.Contains("oidc|rsa-chave-seguinte", corpo);
    }

    [Fact]
    public async Task ChaveNovaForcaAtualizacaoDoJwksEValidaToken()
    {
        // Uma fábrica isolada garante que o cache de metadados/JWKS comece vazio.
        using var fabricaIsolada = new FabricaApiOidcRsaTeste(usarLkg: false);
        using var clienteIsolado = fabricaIsolada.CreateClient();

        // A configuração real do Program deve aplicar a política estrita solicitada.
        var opcoesJwt = fabricaIsolada.Services
            .GetRequiredService<IOptionsMonitor<JwtBearerOptions>>()
            .Get(JwtBearerDefaults.AuthenticationScheme);
        var gerenciadorConfiguracao = Assert.IsAssignableFrom<BaseConfigurationManager>(
            opcoesJwt.ConfigurationManager);
        Assert.False(gerenciadorConfiguracao.UseLastKnownGoodConfiguration);

        FabricaApiOidcRsaTeste.ReiniciarContagemJwks();
        FabricaApiOidcRsaTeste.PublicarSomenteChaveAtual = true;
        FabricaApiOidcRsaTeste.PublicarSomenteChaveRotacao = false;
        try
        {
            using (var tokenInicial = CriarRequisicao(
                FabricaApiOidcRsaTeste.CriarToken("oidc|rsa-chave-atual")))
            using (var respostaInicial = await clienteIsolado.SendAsync(tokenInicial))
            {
                Assert.Equal(HttpStatusCode.OK, respostaInicial.StatusCode);
                Assert.Equal(1, FabricaApiOidcRsaTeste.ContagemLeiturasJwks);
            }

            // Simula a publicação da chave seguinte e a retirada da chave anterior.
            FabricaApiOidcRsaTeste.PublicarSomenteChaveAtual = false;
            FabricaApiOidcRsaTeste.PublicarSomenteChaveRotacao = true;

            using var tokenRotacionado = CriarRequisicao(
                FabricaApiOidcRsaTeste.CriarToken(
                    "oidc|rsa-token-apos-rotacao",
                    chaveAssinatura: FabricaApiOidcRsaTeste.ChavePrivadaRotacao,
                    kid: FabricaApiOidcRsaTeste.KidRotacao));
            using var respostaRotacionada = await clienteIsolado.SendAsync(tokenRotacionado);

            Assert.Equal(HttpStatusCode.OK, respostaRotacionada.StatusCode);
            var corpo = await respostaRotacionada.Content.ReadAsStringAsync();
            Assert.Contains("oidc|rsa-token-apos-rotacao", corpo);
            Assert.True(
                FabricaApiOidcRsaTeste.ContagemLeiturasJwks >= 2,
                "A validação da chave nova precisa provocar uma nova leitura do JWKS.");

            // Após o refresh, a chave anterior não deve continuar autorizando tokens.
            using var tokenChaveRetirada = CriarRequisicao(
                FabricaApiOidcRsaTeste.CriarToken("oidc|rsa-chave-retirada"));
            using var respostaChaveRetirada = await clienteIsolado.SendAsync(tokenChaveRetirada);
            Assert.Equal(HttpStatusCode.Unauthorized, respostaChaveRetirada.StatusCode);
        }
        finally
        {
            FabricaApiOidcRsaTeste.PublicarSomenteChaveAtual = false;
            FabricaApiOidcRsaTeste.PublicarSomenteChaveRotacao = false;
        }
    }

    [Fact]
    public async Task AssinaturaRS256DeOutraChaveEhRejeitadaMesmoComKidConhecido()
    {
        using var outraChave = RSA.Create(2048);
        using var requisicao = CriarRequisicao(
            FabricaApiOidcRsaTeste.CriarToken(
                "oidc|rsa-assinatura-invalida",
                chaveAssinatura: outraChave));
        using var resposta = await _cliente.SendAsync(requisicao);

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    [Fact]
    public async Task KidAusenteNoJwksComAssinaturaDesconhecidaEhRejeitado()
    {
        using var chaveNaoPublicada = RSA.Create(2048);
        using var requisicao = CriarRequisicao(
            FabricaApiOidcRsaTeste.CriarToken(
                "oidc|rsa-kid-desconhecido",
                chaveAssinatura: chaveNaoPublicada,
                kid: "kid-nao-publicado"));
        using var resposta = await _cliente.SendAsync(requisicao);

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    [Fact]
    public async Task EmissorIncorretoEhRejeitadoAposDiscovery()
    {
        using var requisicao = CriarRequisicao(
            FabricaApiOidcRsaTeste.CriarToken(
                "oidc|rsa-issuer-invalido",
                emissor: "https://outro-issuer.nea.invalid/"));
        using var resposta = await _cliente.SendAsync(requisicao);

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    [Fact]
    public async Task AudienciaIncorretaEhRejeitadaAposDiscovery()
    {
        using var requisicao = CriarRequisicao(
            FabricaApiOidcRsaTeste.CriarToken(
                "oidc|rsa-audiencia-invalida",
                audiencia: "https://outra-api.nea.invalid"));
        using var resposta = await _cliente.SendAsync(requisicao);

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    [Fact]
    public async Task TokenExpiradoEhRejeitadoAposDiscovery()
    {
        var agora = DateTime.UtcNow;
        using var requisicao = CriarRequisicao(
            FabricaApiOidcRsaTeste.CriarToken(
                "oidc|rsa-expirado",
                inicio: agora.AddMinutes(-10),
                fim: agora.AddMinutes(-5)));
        using var resposta = await _cliente.SendAsync(requisicao);

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    private static HttpRequestMessage CriarRequisicao(string token)
    {
        var requisicao = new HttpRequestMessage(HttpMethod.Get, "/api/v1/identidade");
        requisicao.Headers.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        return requisicao;
    }
}
