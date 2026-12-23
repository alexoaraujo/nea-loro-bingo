using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.SignalR;
using Microsoft.IdentityModel.Tokens;
using NeaLotoBingo.Api;
using NeaLotoBingo.Api.TempoReal;
using NeaLotoBingo.Api.Rodadas;
using NeaLotoBingo.Api.Servicos;
using NeaLotoBingo.Api.Cartelas;
using NeaLotoBingo.Api.Jogadores;
using NeaLotoBingo.Api.Apuracao;
using NeaLotoBingo.Api.Auditoria;
using NeaLotoBingo.Api.Salas;
using NeaLotoBingo.Api.PainelPublico;
using NeaLotoBingo.Api.Sorteio;
using NeaLotoBingo.Api.Premiacao;
using NeaLotoBingo.Api.Operacao;
using NeaLotoBingo.Api.Seguranca;
using Microsoft.AspNetCore.Authentication;
using NeaLotoBingo.Dominio.Sorteio;
using NeaLotoBingo.Persistencia.PostgreSQL;
using NeaLotoBingo.Persistencia.PostgreSQL.Outbox;
using Npgsql;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;

var construtor = WebApplication.CreateBuilder(args);

var valorOtlpHabilitado = construtor.Configuration["NEA_OTEL_METRICS_ENABLED"];
var otlpHabilitado = string.IsNullOrWhiteSpace(valorOtlpHabilitado)
    ? false
    : bool.TryParse(valorOtlpHabilitado, out var otlpInterpretado)
        ? otlpInterpretado
        : throw new InvalidOperationException("NEA_OTEL_METRICS_ENABLED deve ser 'true' ou 'false'.");

if (otlpHabilitado)
{
    MetricasOutbox.Inicializar();
    var endpointOtlp = construtor.Configuration["OTEL_EXPORTER_OTLP_METRICS_ENDPOINT"]
        ?? construtor.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"];

    if (!Uri.TryCreate(endpointOtlp, UriKind.Absolute, out var uriOtlp) ||
        (uriOtlp.Scheme != Uri.UriSchemeHttps && uriOtlp.Scheme != Uri.UriSchemeHttp))
    {
        throw new InvalidOperationException(
            "OTLP habilitado exige OTEL_EXPORTER_OTLP_METRICS_ENDPOINT ou OTEL_EXPORTER_OTLP_ENDPOINT válido.");
    }

    if (construtor.Environment.IsProduction() && uriOtlp.Scheme != Uri.UriSchemeHttps)
    {
        throw new InvalidOperationException("OTLP em Production exige endpoint HTTPS.");
    }

    construtor.Services.AddOpenTelemetry()
        .ConfigureResource(recurso => recurso.AddService("nea-loto-bingo-api"))
        .WithMetrics(metricas => metricas
            .AddMeter(MetricasOutbox.NomeMeter)
            .AddOtlpExporter());
}

construtor.Services.AddOpenApi();

var conexaoBanco = construtor.Configuration["NEA_DATABASE_URL"];
if (!string.IsNullOrWhiteSpace(conexaoBanco))
{
    construtor.Services.AddSingleton(NpgsqlDataSource.Create(conexaoBanco));
    construtor.Services.AddSingleton<RepositorioParticipacaoRodadaPostgreSQL>();
    construtor.Services.AddSingleton<RepositorioCartelasPostgreSQL>();
    construtor.Services.AddSingleton<RepositorioJogadoresPostgreSQL>();
    construtor.Services.AddSingleton<RepositorioApuracaoPostgreSQL>();
    construtor.Services.AddSingleton<RepositorioSalasPostgreSQL>();
    construtor.Services.AddSingleton<RepositorioMarcacoesManuaisPostgreSQL>();
    construtor.Services.AddSingleton<RepositorioPainelPublicoPostgreSQL>();
    construtor.Services.AddSingleton<IValidadorRodadaPublica, ValidadorRodadaPublica>();
    construtor.Services.AddSingleton<RepositorioReivindicacoesGanhadorPostgreSQL>();
    construtor.Services.AddSingleton<RepositorioRodadaPostgreSQL>();
    construtor.Services.AddSingleton<RepositorioAgendamentoRodadaPostgreSQL>();
    construtor.Services.AddSingleton<RepositorioSorteioPostgreSQL>();
    construtor.Services.AddSingleton<IRepositorioSorteio>(provedor => provedor.GetRequiredService<RepositorioSorteioPostgreSQL>());
    construtor.Services.AddSingleton<ServicoSorteio>();
    construtor.Services.AddSingleton<RepositorioEventosRodadaPostgreSQL>();
    construtor.Services.AddSingleton<RepositorioOutboxPostgreSQL>();
    construtor.Services.AddHostedService<PublicadorOutboxSignalR>();
    if (otlpHabilitado)
        construtor.Services.AddHostedService<ColetorMetricasOutbox>();
    construtor.Services.AddHostedService<TrabalhadorAgendamentoRodadas>();
}

var autoridadeOidc = construtor.Configuration["NEA_OIDC_AUTHORITY"];
var audienciaOidc = construtor.Configuration["NEA_OIDC_AUDIENCE"];
var tipoReivindicacaoPapel = construtor.Configuration["NEA_OIDC_ROLE_CLAIM_TYPE"] ?? "role";
var valorLkgOidc = construtor.Configuration["NEA_OIDC_USE_LAST_KNOWN_GOOD_CONFIGURATION"];
var usarLkgOidc = string.IsNullOrWhiteSpace(valorLkgOidc)
    ? true
    : bool.TryParse(valorLkgOidc, out var valorLkgInterpretado)
        ? valorLkgInterpretado
        : throw new InvalidOperationException(
            "NEA_OIDC_USE_LAST_KNOWN_GOOD_CONFIGURATION deve ser 'true' ou 'false'.");

construtor.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opcoes =>
    {
        if (!string.IsNullOrWhiteSpace(autoridadeOidc))
            opcoes.Authority = autoridadeOidc;

        if (!string.IsNullOrWhiteSpace(audienciaOidc))
            opcoes.Audience = audienciaOidc;

        opcoes.RequireHttpsMetadata = true;
        opcoes.MapInboundClaims = false;
        opcoes.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            NameClaimType = "name",
            RoleClaimType = tipoReivindicacaoPapel,
            ClockSkew = TimeSpan.FromSeconds(60)
        };
        opcoes.Events = new JwtBearerEvents
        {
            OnMessageReceived = contexto =>
            {
                var token = contexto.Request.Query["access_token"];
                if (!string.IsNullOrEmpty(token) &&
                    contexto.HttpContext.Request.Path.StartsWithSegments("/hubs/bingo"))
                {
                    contexto.Token = token;
                }

                return Task.CompletedTask;
            }
        };
    });

// Auth0 emite "permissions"; a transformação cria o claim role consumido pelas políticas legadas.
construtor.Services.AddTransient<IClaimsTransformation, Auth0PermissoesClaimsTransformation>();

construtor.Services.PostConfigure<JwtBearerOptions>(
    JwtBearerDefaults.AuthenticationScheme,
    opcoes =>
    {
        if (opcoes.ConfigurationManager is BaseConfigurationManager gerenciador)
            gerenciador.UseLastKnownGoodConfiguration = usarLkgOidc;
    });

construtor.Services.AddAuthorization(opcoes =>
{
    opcoes.FallbackPolicy = new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();

    opcoes.AddPolicy("Administrador", politica =>
        politica.RequireAuthenticatedUser().RequireRole("administrador"));
    opcoes.AddPolicy("Operador", politica =>
        politica.RequireAuthenticatedUser().RequireRole("administrador", "operador"));
    opcoes.AddPolicy("Jogador", politica =>
        politica.RequireAuthenticatedUser().RequireRole("administrador", "operador", "jogador"));
    opcoes.AddPolicy("Auditor", politica =>
        politica.RequireAuthenticatedUser().RequireRole("administrador", "auditor"));
});

ConfiguracaoSignalR.Adicionar(construtor.Services, construtor.Configuration, construtor.Environment);
construtor.Services.AddSingleton<IUserIdProvider, IdentificadorSignalRPorSub>();

var aplicacao = construtor.Build();

// Falhas não tratadas de conectividade PostgreSQL devem ser traduzidas para 503,
// sem expor detalhes internos ou transformar indisponibilidade em erro HTTP 500.
aplicacao.Use(async (contexto, proximo) =>
{
    try
    {
        await proximo();
    }
    catch (NpgsqlException) when (!contexto.Response.HasStarted)
    {
        contexto.Response.Clear();
        contexto.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
        await contexto.Response.WriteAsJsonAsync(
            new RespostaProntidao("indisponivel", "Banco de dados indisponível."),
            cancellationToken: contexto.RequestAborted);
    }
    catch (TimeoutException) when (!contexto.Response.HasStarted)
    {
        contexto.Response.Clear();
        contexto.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
        await contexto.Response.WriteAsJsonAsync(
            new RespostaProntidao("indisponivel", "Tempo limite ao acessar o banco de dados."),
            cancellationToken: contexto.RequestAborted);
    }
});

aplicacao.UseHttpsRedirection();
aplicacao.UseAuthentication();
aplicacao.UseAuthorization();

// Sem configuração de banco, rotas de negócio falham fechadas com 503.
// Saúde, prontidão e identidade não dependem de conexão PostgreSQL.
aplicacao.Use(async (contexto, proximo) =>
{
    var caminho = contexto.Request.Path;
    var rotaSemBanco =
        caminho.Equals("/api/v1/saude") ||
        caminho.Equals("/api/v1/prontidao") ||
        caminho.Equals("/api/v1/identidade");

    if (caminho.StartsWithSegments("/api/v1") &&
        !rotaSemBanco &&
        aplicacao.Services.GetService<NpgsqlDataSource>() is null)
    {
        contexto.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
        await contexto.Response.WriteAsJsonAsync(
            new RespostaProntidao("indisponivel", "Configuração do banco ausente."),
            cancellationToken: contexto.RequestAborted);
        return;
    }

    await proximo();
});

if (aplicacao.Environment.IsDevelopment())
{
    aplicacao.MapOpenApi();
}

aplicacao.MapGet("/api/v1/saude", () =>
    Results.Ok(new RespostaSaude("operacional", "NEA Loto Bingo Online", "1.0.0")))
    .AllowAnonymous()
    .WithName("ConsultarSaude")
    .WithTags("Operação")
    .WithSummary("Verifica se o processo HTTP está ativo.");

aplicacao.MapGet("/api/v1/prontidao", async (
    IServiceProvider servicos,
    CancellationToken cancelamento) =>
{
    var fonteDados = servicos.GetService<NpgsqlDataSource>();
    if (fonteDados is null)
    {
        return Results.Json(
            new RespostaProntidao("indisponivel", "Configuração do banco ausente."),
            statusCode: StatusCodes.Status503ServiceUnavailable);
    }

    try
    {
        await using var conexao = await fonteDados.OpenConnectionAsync(cancelamento);
        await using var comando = new NpgsqlCommand("SELECT 1", conexao);
        await comando.ExecuteScalarAsync(cancelamento);
        return Results.Ok(new RespostaProntidao("pronto", "Banco de dados acessível."));
    }
    catch (NpgsqlException)
    {
        return Results.Json(
            new RespostaProntidao("indisponivel", "Banco de dados indisponível."),
            statusCode: StatusCodes.Status503ServiceUnavailable);
    }
    catch (TimeoutException)
    {
        return Results.Json(
            new RespostaProntidao("indisponivel", "Tempo limite ao acessar o banco de dados."),
            statusCode: StatusCodes.Status503ServiceUnavailable);
    }
})
    .AllowAnonymous()
    .WithName("ConsultarProntidao")
    .WithTags("Operação")
    .WithSummary("Verifica a conectividade com o banco configurado.");

aplicacao.MapGet("/api/v1/identidade", (ClaimsPrincipal usuario) =>
{
    var identificador = usuario.FindFirst("sub")?.Value;
    if (string.IsNullOrWhiteSpace(identificador))
        return Results.Unauthorized();

    return Results.Ok(new
    {
        identificador,
        nome = usuario.FindFirst("name")?.Value,
        papeis = usuario.FindAll(tipoReivindicacaoPapel).Select(reivindicacao => reivindicacao.Value).Distinct()
    });
})
    .RequireAuthorization()
    .WithName("ConsultarIdentidade")
    .WithTags("Identidade")
    .WithSummary("Retorna a identidade autenticada e os papéis emitidos pelo provedor OIDC.");

// O Hub só é mapeado após a inclusão do tipo HubBingo no mesmo commit de validação.
aplicacao.MapHub<HubBingo>("/hubs/bingo")
    .RequireAuthorization();

aplicacao.MapHub<HubPainelPublico>("/hubs/painel-publico")
    .AllowAnonymous();

aplicacao.MapRotasCartelas();
aplicacao.MapRotasMarcacoesManuais();
aplicacao.MapRotasPainelPublico();
aplicacao.MapRotasAuditoria();
aplicacao.MapRotasOutboxOperacional();
aplicacao.MapRotasJogadores();
aplicacao.MapRotasApuracao();
aplicacao.MapRotasReivindicacoesGanhador();
aplicacao.MapRotasSalas();
aplicacao.MapRotasSorteio();
aplicacao.MapRotasAgendamentoRodadas();
aplicacao.MapRotasPremiacaoRodada();

aplicacao.MapPost("/api/v1/rodadas/{rodadaId:guid}/participantes", async (
    Guid rodadaId,
    AssociarParticipanteRequest requisicao,
    ClaimsPrincipal usuario,
    IServiceProvider servicos,
    CancellationToken cancelamento) =>
{
    var ator = usuario.FindFirst("sub")?.Value;
    if (string.IsNullOrWhiteSpace(ator))
        return Results.Unauthorized();

    var participacoes = servicos.GetService<RepositorioParticipacaoRodadaPostgreSQL>();
    if (participacoes is null)
        return Results.Json(
            new RespostaProntidao("indisponivel", "Persistência não configurada."),
            statusCode: StatusCodes.Status503ServiceUnavailable);

    try
    {
        await participacoes.AssociarAsync(
            rodadaId, requisicao.UsuarioSub, ator,
            DateTimeOffset.UtcNow, cancelamento);
        return Results.NoContent();
    }
    catch (KeyNotFoundException)
    {
        return Results.NotFound();
    }
    catch (ArgumentException erro)
    {
        return Results.BadRequest(new { mensagem = erro.Message });
    }
})
    .RequireAuthorization("Operador")
    .WithName("AssociarParticipanteRodada")
    .WithTags("Rodadas")
    .WithSummary("Associa um usuário autenticado a uma rodada; somente administrador ou operador.");

aplicacao.MapPost("/api/v1/rodadas/{rodadaId:guid}/participantes/revogacoes", async (
    Guid rodadaId,
    RevogarParticipanteRequest requisicao,
    ClaimsPrincipal usuario,
    IServiceProvider servicos,
    CancellationToken cancelamento) =>
{
    var ator = usuario.FindFirst("sub")?.Value;
    if (string.IsNullOrWhiteSpace(ator))
        return Results.Unauthorized();

    var participacoes = servicos.GetService<RepositorioParticipacaoRodadaPostgreSQL>();
    if (participacoes is null)
        return Results.Json(
            new RespostaProntidao("indisponivel", "Persistência não configurada."),
            statusCode: StatusCodes.Status503ServiceUnavailable);

    try
    {
        var revogado = await participacoes.RevogarAsync(
            rodadaId, requisicao.UsuarioSub, ator,
            DateTimeOffset.UtcNow, cancelamento);
        return revogado ? Results.NoContent() : Results.NotFound();
    }
    catch (ArgumentException erro)
    {
        return Results.BadRequest(new { mensagem = erro.Message });
    }
})
    .RequireAuthorization("Operador")
    .WithName("RevogarParticipanteRodada")
    .WithTags("Rodadas")
    .WithSummary("Revoga a participação de um usuário; somente administrador ou operador.");

aplicacao.MapGet("/api/v1/rodadas/{rodadaId:guid}/eventos", async (
    Guid rodadaId,
    int? aposSequencia,
    int? limite,
    ClaimsPrincipal usuario,
    IServiceProvider servicos,
    CancellationToken cancelamento) =>
{
    var sub = usuario.FindFirst("sub")?.Value;
    if (string.IsNullOrWhiteSpace(sub))
        return Results.Unauthorized();

    var participacoes = servicos.GetService<RepositorioParticipacaoRodadaPostgreSQL>();
    var eventos = servicos.GetService<RepositorioEventosRodadaPostgreSQL>();
    if (participacoes is null || eventos is null)
        return Results.Json(
            new RespostaProntidao("indisponivel", "Persistência não configurada."),
            statusCode: StatusCodes.Status503ServiceUnavailable);

    var acessoPrivilegiado = usuario.IsInRole("administrador")
        || usuario.IsInRole("operador")
        || usuario.IsInRole("auditor");
    if (!acessoPrivilegiado &&
        !await participacoes.UsuarioParticipaAsync(rodadaId, sub, cancelamento))
        return Results.Forbid();

    try
    {
        var resultado = await eventos.ObterAposAsync(
            rodadaId, aposSequencia ?? 0, limite ?? 100, cancelamento);
        return Results.Ok(new
        {
            rodadaId,
            aposSequencia = aposSequencia ?? 0,
            quantidade = resultado.Count,
            ultimaSequencia = resultado.Count == 0 ? aposSequencia ?? 0 : resultado[^1].Sequencia,
            eventos = resultado
        });
    }
    catch (ArgumentException erro)
    {
        return Results.BadRequest(new { mensagem = erro.Message });
    }
})
    .RequireAuthorization()
    .WithName("ConsultarEventosRodada")
    .WithTags("Rodadas")
    .WithSummary("Recupera eventos persistidos após uma sequência, com autorização de participação.");





aplicacao.Run();

public partial class Program { }