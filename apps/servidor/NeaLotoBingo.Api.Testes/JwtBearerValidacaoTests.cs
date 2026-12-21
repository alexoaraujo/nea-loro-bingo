using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace NeaLotoBingo.Api.Testes;

public sealed class FabricaApiJwtTeste : WebApplicationFactory<Program>
{
    public const string Emissor = "https://issuer-teste.nea.invalid/";
    public const string Audiencia = "https://api-teste.nea.invalid";
    public static readonly SymmetricSecurityKey Chave =
        new(Encoding.UTF8.GetBytes("NEA-TEST-ONLY-SIGNING-KEY-32-BYTES-MINIMUM"));

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureTestServices(servicos =>
        {
            servicos.PostConfigure<JwtBearerOptions>(
                JwtBearerDefaults.AuthenticationScheme, opcoes =>
                {
                    // Usa o middleware JwtBearer real, mas substitui descoberta/JWKS
                    // por uma chave efêmera exclusiva desta suíte de testes.
                    opcoes.Authority = null;
                    opcoes.RequireHttpsMetadata = false;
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
                        IssuerSigningKey = Chave,
                        NameClaimType = "name",
                        RoleClaimType = "role",
                        ClockSkew = TimeSpan.Zero
                    };
                });
        });
    }
}

public sealed class JwtBearerValidacaoTests : IClassFixture<FabricaApiJwtTeste>
{
    private readonly HttpClient _cliente;

    public JwtBearerValidacaoTests(FabricaApiJwtTeste fabrica)
    {
        _cliente = fabrica.CreateClient();
    }

    [Fact]
    public async Task TokenAssinadoValidoPermiteConsultarIdentidade()
    {
        using var requisicao = CriarRequisicao(
            CriarToken("oidc|jwt-jogador", "jogador"));
        using var resposta = await _cliente.SendAsync(requisicao);

        Assert.Equal(System.Net.HttpStatusCode.OK, resposta.StatusCode);
        var corpo = await resposta.Content.ReadAsStringAsync();
        Assert.Contains("oidc|jwt-jogador", corpo);
        Assert.Contains("jogador", corpo);
    }

    [Fact]
    public async Task TokenComEmissorIncorretoEhRejeitado()
    {
        using var requisicao = CriarRequisicao(
            CriarToken("oidc|issuer-invalido", "jogador", emissor: "https://outro-issuer.invalid/"));
        using var resposta = await _cliente.SendAsync(requisicao);

        Assert.Equal(System.Net.HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    [Fact]
    public async Task TokenComAudienciaIncorretaEhRejeitado()
    {
        using var requisicao = CriarRequisicao(
            CriarToken("oidc|audiencia-invalida", "jogador", audiencia: "https://outra-api.invalid"));
        using var resposta = await _cliente.SendAsync(requisicao);

        Assert.Equal(System.Net.HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    [Fact]
    public async Task TokenExpiradoEhRejeitado()
    {
        var agora = DateTime.UtcNow;
        using var requisicao = CriarRequisicao(
            CriarToken("oidc|expirado", "jogador", inicio: agora.AddMinutes(-10), fim: agora.AddMinutes(-5)));
        using var resposta = await _cliente.SendAsync(requisicao);

        Assert.Equal(System.Net.HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    [Fact]
    public async Task TokenComAssinaturaDeOutraChaveEhRejeitado()
    {
        var chaveInvalida = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes("OUTRA-CHAVE-DE-TESTE-32-BYTES-MINIMUM"));
        using var requisicao = CriarRequisicao(
            CriarToken("oidc|assinatura-invalida", "jogador", chave: chaveInvalida));
        using var resposta = await _cliente.SendAsync(requisicao);

        Assert.Equal(System.Net.HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    [Fact]
    public async Task TokenValidoDeJogadorNaoAutorizaCriacaoDeSala()
    {
        using var requisicao = new HttpRequestMessage(HttpMethod.Post, "/api/v1/salas")
        {
            Content = new StringContent(
                """{"nome":"Sala JWT proibida","tipoAcesso":"PUBLICA","capacidadeJogadores":10}""",
                Encoding.UTF8, "application/json")
        };
        requisicao.Headers.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue(
                "Bearer", CriarToken("oidc|jogador-sem-permissao", "jogador"));

        using var resposta = await _cliente.SendAsync(requisicao);

        Assert.Equal(System.Net.HttpStatusCode.Forbidden, resposta.StatusCode);
    }

    [Fact]
    public async Task PermissoesAuth0DeJogadorSaoMapeadasParaPapelEImpedemCriacaoDeSala()
    {
        using var identidade = CriarRequisicaoComPermissoes(
            "oidc|auth0-jogador", "mark:cards", "read:cards", "read:history",
            "read:profile", "read:rooms", "read:rounds");
        using var respostaIdentidade = await _cliente.SendAsync(identidade);

        Assert.Equal(System.Net.HttpStatusCode.OK, respostaIdentidade.StatusCode);
        var corpo = await respostaIdentidade.Content.ReadAsStringAsync();
        Assert.Contains("\"jogador\"", corpo);

        using var requisicao = new HttpRequestMessage(HttpMethod.Post, "/api/v1/salas")
        {
            Content = new StringContent(
                """{"nome":"Sala proibida","tipoAcesso":"PUBLICA","capacidadeJogadores":10}""",
                Encoding.UTF8, "application/json")
        };
        requisicao.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue(
            "Bearer", CriarTokenComPermissoes("oidc|auth0-jogador", "mark:cards", "read:cards"));

        using var resposta = await _cliente.SendAsync(requisicao);
        Assert.Equal(System.Net.HttpStatusCode.Forbidden, resposta.StatusCode);
    }

    [Fact]
    public async Task PermissoesAuth0DeOperadorAutorizamRotaProtegida()
    {
        using var requisicao = new HttpRequestMessage(HttpMethod.Post, "/api/v1/salas")
        {
            Content = new StringContent(
                """{"nome":"Sala operador","tipoAcesso":"PUBLICA","capacidadeJogadores":10}""",
                Encoding.UTF8, "application/json")
        };
        requisicao.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue(
            "Bearer", CriarTokenComPermissoes("oidc|auth0-operador", "draw:balls", "read:rooms"));

        using var resposta = await _cliente.SendAsync(requisicao);
        Assert.Equal(System.Net.HttpStatusCode.ServiceUnavailable, resposta.StatusCode);
    }

    [Fact]
    public async Task PermissoesAuth0DeAuditorNaoConcedemPapelDeOperador()
    {
        using var requisicao = new HttpRequestMessage(HttpMethod.Post, "/api/v1/salas")
        {
            Content = new StringContent(
                """{"nome":"Sala auditor","tipoAcesso":"PUBLICA","capacidadeJogadores":10}""",
                Encoding.UTF8, "application/json")
        };
        requisicao.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue(
            "Bearer", CriarTokenComPermissoes("oidc|auth0-auditor", "read:audit", "read:history"));

        using var resposta = await _cliente.SendAsync(requisicao);
        Assert.Equal(System.Net.HttpStatusCode.Forbidden, resposta.StatusCode);
    }

    private static HttpRequestMessage CriarRequisicaoComPermissoes(string sub, params string[] permissoes)
    {
        var requisicao = new HttpRequestMessage(HttpMethod.Get, "/api/v1/identidade");
        requisicao.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue(
            "Bearer", CriarTokenComPermissoes(sub, permissoes));
        return requisicao;
    }

    private static string CriarTokenComPermissoes(string sub, params string[] permissoes)
    {
        var agora = DateTime.UtcNow;
        var claims = new List<Claim>
        {
            new("sub", sub),
            new("name", "Usuário Auth0 de teste")
        };
        claims.AddRange(permissoes.Select(permissao => new Claim("permissions", permissao)));
        var token = new JwtSecurityToken(
            issuer: FabricaApiJwtTeste.Emissor,
            audience: FabricaApiJwtTeste.Audiencia,
            claims: claims,
            notBefore: agora.AddSeconds(-5),
            expires: agora.AddMinutes(5),
            signingCredentials: new SigningCredentials(
                FabricaApiJwtTeste.Chave, SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    [Fact]
    public async Task RequisicaoSemBearerContinuaNaoAutenticada()
    {
        using var resposta = await _cliente.GetAsync("/api/v1/identidade");

        Assert.Equal(System.Net.HttpStatusCode.Unauthorized, resposta.StatusCode);
    }

    private static HttpRequestMessage CriarRequisicao(string token)
    {
        var requisicao = new HttpRequestMessage(HttpMethod.Get, "/api/v1/identidade");
        requisicao.Headers.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        return requisicao;
    }

    private static string CriarToken(
        string sub,
        string papel,
        string? emissor = null,
        string? audiencia = null,
        DateTime? inicio = null,
        DateTime? fim = null,
        SecurityKey? chave = null)
    {
        var agora = DateTime.UtcNow;
        var credenciais = new SigningCredentials(
            chave ?? FabricaApiJwtTeste.Chave, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: emissor ?? FabricaApiJwtTeste.Emissor,
            audience: audiencia ?? FabricaApiJwtTeste.Audiencia,
            claims:
            [
                new Claim("sub", sub),
                new Claim("name", "Jogador JWT de teste"),
                new Claim("role", papel)
            ],
            notBefore: inicio ?? agora.AddSeconds(-5),
            expires: fim ?? agora.AddMinutes(5),
            signingCredentials: credenciais);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
