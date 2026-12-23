using NeaLotoBingo.Dominio.Cartelas;
using NeaLotoBingo.Dominio.Apuracao;
using NeaLotoBingo.Dominio.Sorteio;
using NeaLotoBingo.Dominio.Rodadas;
using NeaLotoBingo.Persistencia.PostgreSQL;
using NeaLotoBingo.Persistencia.PostgreSQL.Outbox;
using Npgsql;
using System.Text.Json;
using System.Collections.Concurrent;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NeaLotoBingo.Api.Servicos;
using NeaLotoBingo.Api.TempoReal;

namespace NeaLotoBingo.Persistencia.Testes;

/// <summary>
/// Testes reais de integração. Exigem NEA_TEST_DATABASE_URL apontando para
/// um PostgreSQL descartável, nunca para banco legado ou produção.
/// </summary>
public sealed class RepositorioSorteioPostgreSQLTests : IAsyncLifetime
{
    private readonly string _connectionString =
        Environment.GetEnvironmentVariable("NEA_TEST_DATABASE_URL")
        ?? throw new InvalidOperationException("Defina NEA_TEST_DATABASE_URL para executar os testes de integração.");

    private NpgsqlDataSource _fonteDados = null!;
    private RepositorioSorteioPostgreSQL _repositorio = null!;
    private RepositorioOutboxPostgreSQL _outbox = null!;
    private RepositorioRodadaPostgreSQL _rodadas = null!;
    private RepositorioAgendamentoRodadaPostgreSQL _agendamentos = null!;
    private RepositorioParticipacaoRodadaPostgreSQL _participacoes = null!;
    private RepositorioEventosRodadaPostgreSQL _eventos = null!;
    private RepositorioCartelasPostgreSQL _cartelas = null!;
    private RepositorioJogadoresPostgreSQL _jogadores = null!;
    private RepositorioApuracaoPostgreSQL _apuracao = null!;
    private RepositorioSalasPostgreSQL _salas = null!;
    private RepositorioMarcacoesManuaisPostgreSQL _marcacoesManuais = null!;
    private RepositorioPainelPublicoPostgreSQL _painelPublico = null!;
    private RepositorioReivindicacoesGanhadorPostgreSQL _reivindicacoes = null!;

    public async Task InitializeAsync()
    {
        _fonteDados = NpgsqlDataSource.Create(_connectionString);
        _repositorio = new RepositorioSorteioPostgreSQL(_fonteDados);
        _outbox = new RepositorioOutboxPostgreSQL(_fonteDados);
        _rodadas = new RepositorioRodadaPostgreSQL(_fonteDados);
        _agendamentos = new RepositorioAgendamentoRodadaPostgreSQL(_fonteDados);
        _participacoes = new RepositorioParticipacaoRodadaPostgreSQL(_fonteDados);
        _eventos = new RepositorioEventosRodadaPostgreSQL(_fonteDados);
        _cartelas = new RepositorioCartelasPostgreSQL(_fonteDados);
        _jogadores = new RepositorioJogadoresPostgreSQL(_fonteDados);
        _apuracao = new RepositorioApuracaoPostgreSQL(_fonteDados);
        _salas = new RepositorioSalasPostgreSQL(_fonteDados);
        _marcacoesManuais = new RepositorioMarcacoesManuaisPostgreSQL(_fonteDados);
        _painelPublico = new RepositorioPainelPublicoPostgreSQL(_fonteDados, _apuracao);
        _reivindicacoes = new RepositorioReivindicacoesGanhadorPostgreSQL(_fonteDados);

        var diretorioMigracoes = AppContext.BaseDirectory;
        var aplicador = new AplicadorMigracoesPostgreSQL(_fonteDados);
        var resultadoMigracoes = await aplicador.AplicarAsync(diretorioMigracoes);
        if (resultadoMigracoes.Count != 22)
            throw new InvalidOperationException($"Esperadas 22 migrations; encontradas {resultadoMigracoes.Count}.");

    }

    public async Task DisposeAsync()
    {
        await _fonteDados.DisposeAsync();
    }

    private static async Task<T> ScalarAsync<T>(NpgsqlConnection conexao, string sql)
    {
        await using var comando = new NpgsqlCommand(sql, conexao);
        var valor = await comando.ExecuteScalarAsync();
        return (T)Convert.ChangeType(valor!, typeof(T));
    }

    [Fact]
    public async Task LedgerMigrationsValidaChecksumIdempotenciaEConcorrencia()
    {
        var aplicador = new AplicadorMigracoesPostgreSQL(_fonteDados);
        var diretorio = AppContext.BaseDirectory;
        var primeira = await aplicador.AplicarAsync(diretorio);
        Assert.Equal(22, primeira.Count);
        Assert.All(primeira, item => Assert.False(item.AplicadaNestaExecucao));

        await using var conexao = await _fonteDados.OpenConnectionAsync();
        var quantidadeAntes = await ScalarAsync<long>(
            conexao, "SELECT COUNT(*) FROM public.nea_schema_migrations;");
        Assert.Equal(22L, quantidadeAntes);

        var nome = primeira[0].Identificador;
        var checksumOriginal = primeira[0].ChecksumSha256;
        await using (var adulterar = new NpgsqlCommand("""
            UPDATE public.nea_schema_migrations
               SET checksum_sha256 = repeat('0', 64)
             WHERE migration_id = @id
            """, conexao))
        {
            adulterar.Parameters.AddWithValue("id", nome);
            Assert.Equal(1, await adulterar.ExecuteNonQueryAsync());
        }

        try
        {
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => aplicador.AplicarAsync(diretorio));
        }
        finally
        {
            await using var restaurar = new NpgsqlCommand("""
                UPDATE public.nea_schema_migrations
                   SET checksum_sha256 = @checksum
                 WHERE migration_id = @id
                """, conexao);
            restaurar.Parameters.AddWithValue("checksum", checksumOriginal);
            restaurar.Parameters.AddWithValue("id", nome);
            await restaurar.ExecuteNonQueryAsync();
        }

        var execucoesConcorrentes = await Task.WhenAll(
            aplicador.AplicarAsync(diretorio),
            aplicador.AplicarAsync(diretorio));
        Assert.All(execucoesConcorrentes.SelectMany(x => x),
            item => Assert.False(item.AplicadaNestaExecucao));

        var quantidadeDepois = await ScalarAsync<long>(
            conexao, "SELECT COUNT(*) FROM public.nea_schema_migrations;");
        Assert.Equal(quantidadeAntes, quantidadeDepois);
    }

    [Fact]
    public async Task BaselineCatalogoPublicoCorrespondeAsVinteEDuasMigrations()
    {
        const string sql = """
            WITH objetos AS (
                SELECT 'column'::text AS tipo, table_name||'.'||column_name AS nome,
                       ordinal_position::text||'|'||data_type||'|'||udt_name||'|'||
                       is_nullable||'|'||COALESCE(column_default,'') AS definicao
                  FROM information_schema.columns
                 WHERE table_schema='public' AND table_name <> 'nea_schema_migrations'
                UNION ALL
                SELECT 'constraint', c.relname||'.'||con.conname,
                       con.contype::text||'|'||pg_get_constraintdef(con.oid)
                  FROM pg_constraint con
                  JOIN pg_class c ON c.oid=con.conrelid
                  JOIN pg_namespace n ON n.oid=c.relnamespace
                 WHERE n.nspname='public' AND c.relname <> 'nea_schema_migrations'
                UNION ALL
                SELECT 'index', tablename||'.'||indexname, indexdef
                  FROM pg_indexes
                 WHERE schemaname='public' AND tablename <> 'nea_schema_migrations'
                UNION ALL
                SELECT 'function', p.proname||'('||pg_get_function_identity_arguments(p.oid)||')',
                       pg_get_functiondef(p.oid)
                  FROM pg_proc p
                  JOIN pg_namespace n ON n.oid=p.pronamespace
                 WHERE n.nspname='public' AND p.prokind IN ('f','p')
                UNION ALL
                SELECT 'trigger', event_object_table||'.'||trigger_name,
                       action_timing||'|'||event_manipulation||'|'||action_statement
                  FROM information_schema.triggers
                 WHERE trigger_schema='public'
                   AND event_object_table <> 'nea_schema_migrations'
                UNION ALL
                SELECT 'view', table_name, COALESCE(view_definition,'')
                  FROM information_schema.views
                 WHERE table_schema='public'
                UNION ALL
                SELECT 'sequence', sequence_name,
                       data_type||'|'||start_value||'|'||minimum_value||'|'||
                       maximum_value||'|'||increment
                  FROM information_schema.sequences
                 WHERE sequence_schema='public'
            )
            SELECT tipo, COUNT(*)::bigint,
                   md5(string_agg(tipo||'|'||nome||'|'||definicao,
                                  E'\n' ORDER BY nome,definicao))
              FROM objetos
             GROUP BY tipo
             ORDER BY tipo
            """;

        var esperados = new Dictionary<string, (long Quantidade, string Fingerprint)>
        {
            ["column"] = (151, "ffe2ff42dd99c728128ec99072a88afe"),
            ["constraint"] = (258, "54d38e760680fb0cf70b114ec75f484b"),
            ["function"] = (7, "2f02a697b3c10f56f83143cb225795dd"),
            ["index"] = (59, "ceece70a237797ad224af0be14c86ab1"),
            ["trigger"] = (31, "5e03e0dc9b3069a303113fa7a57d8c27")
        };

        await using var conexao = await _fonteDados.OpenConnectionAsync();
        await using var comando = new NpgsqlCommand(sql, conexao);
        await using var leitor = await comando.ExecuteReaderAsync();
        var encontrados = 0;
        while (await leitor.ReadAsync())
        {
            var tipo = leitor.GetString(0);
            Assert.True(esperados.TryGetValue(tipo, out var esperado), $"Categoria inesperada: {tipo}");
            Assert.Equal(esperado.Quantidade, leitor.GetInt64(1));
            Assert.Equal(esperado.Fingerprint, leitor.GetString(2));
            encontrados++;
        }
        Assert.Equal(esperados.Count, encontrados);
    }

    [Fact]
    public async Task VerificadorBaselineEReadOnlyEReconheceLedgerCompleto()
    {
        var verificador = new VerificadorBaselinePostgreSQL(_fonteDados);
        var resultado = await verificador.VerificarAsync(AppContext.BaseDirectory);

        Assert.True(resultado.CorrespondeAoBaseline);
        Assert.Equal(22, resultado.QuantidadeMigrations);
        Assert.Equal(506L, resultado.ObjetosCatalogados);
        Assert.Equal(VerificadorBaselinePostgreSQL.FingerprintEsperado, resultado.Fingerprint);
        Assert.True(resultado.LedgerExiste);
        Assert.Equal(22L, resultado.RegistrosLedger);
        Assert.True(resultado.LedgerConsistente);
        Assert.Empty(resultado.DivergenciasLedger);
        Assert.Equal(22, resultado.Migrations.Count);
    }

    [Fact]
    public async Task VerificadorRejeitaChecksumDivergenteNoLedgerSemAlterarSchema()
    {
        const string identificador = "001_fundacao_sorteio.sql";
        var caminho = Path.Combine(AppContext.BaseDirectory, "Migrations", identificador);
        var checksumOriginal = Convert.ToHexString(
            System.Security.Cryptography.SHA256.HashData(
                await File.ReadAllBytesAsync(caminho))).ToLowerInvariant();
        var checksumIncorreto = new string('0', 64);
        Assert.NotEqual(checksumOriginal, checksumIncorreto);

        await using (var conexao = await _fonteDados.OpenConnectionAsync())
        await using (var alterar = new NpgsqlCommand("""
            UPDATE public.nea_schema_migrations
               SET checksum_sha256 = @incorreto
             WHERE migration_id = @id
            """, conexao))
        {
            alterar.Parameters.AddWithValue("incorreto", checksumIncorreto);
            alterar.Parameters.AddWithValue("id", identificador);
            Assert.Equal(1, await alterar.ExecuteNonQueryAsync());
        }

        try
        {
            var verificador = new VerificadorBaselinePostgreSQL(_fonteDados);
            var resultado = await verificador.VerificarAsync(AppContext.BaseDirectory);

            Assert.False(resultado.CorrespondeAoBaseline);
            Assert.False(resultado.LedgerConsistente);
            Assert.Contains(resultado.DivergenciasLedger,
                item => item.Contains(identificador, StringComparison.Ordinal)
                    && item.Contains("Checksum divergente", StringComparison.Ordinal));
            Assert.Equal(506L, resultado.ObjetosCatalogados);
            Assert.Equal(VerificadorBaselinePostgreSQL.FingerprintEsperado, resultado.Fingerprint);
        }
        finally
        {
            await using var conexao = await _fonteDados.OpenConnectionAsync();
            await using var restaurar = new NpgsqlCommand("""
                UPDATE public.nea_schema_migrations
                   SET checksum_sha256 = @checksum
                 WHERE migration_id = @id
                """, conexao);
            restaurar.Parameters.AddWithValue("checksum", checksumOriginal);
            restaurar.Parameters.AddWithValue("id", identificador);
            Assert.Equal(1, await restaurar.ExecuteNonQueryAsync());
        }
    }

    [Fact]
    public async Task ResumoOutboxExponeIdadeLatenciaTentativasELeases()
    {
        var rodadaId = Guid.NewGuid();
        var agora = DateTimeOffset.UtcNow;
        var reservaEm = agora.AddMinutes(1);
        await using (var conexao = await _fonteDados.OpenConnectionAsync())
        {
            await using (var rodada = new NpgsqlCommand(
                "INSERT INTO rodadas (id, estado) VALUES (@id, 'ABERTA')", conexao))
            {
                rodada.Parameters.AddWithValue("id", rodadaId);
                await rodada.ExecuteNonQueryAsync();
            }

            await using (var participantes = new NpgsqlCommand("""
                INSERT INTO participantes_rodada
                    (rodada_id, usuario_sub, associado_por, associado_em_utc)
                VALUES
                    (@id, @usuario, 'e2e|telemetria-outbox', @agora),
                    (@id, 'auth0|segundo-jogador-telemetria', 'e2e|telemetria-outbox', @agora)
                """, conexao))
            {
                participantes.Parameters.AddWithValue("id", rodadaId);
                participantes.Parameters.AddWithValue("usuario", $"auth0|telemetria-{Guid.NewGuid():N}");
                participantes.Parameters.AddWithValue("agora", agora);
                await participantes.ExecuteNonQueryAsync();
            }
        }

        var sorteio = new RepositorioSorteioPostgreSQL(_fonteDados);
        for (var numero = 68; numero <= 70; numero++)
        {
            await sorteio.PersistirProximaBolaAsync(
                rodadaId, numero, $"outbox-telemetria-{Guid.NewGuid():N}",
                agora, CancellationToken.None);
        }

        const string publicador = "worker-telemetria-resumo";
        var outbox = new RepositorioOutboxPostgreSQL(_fonteDados);
        var lote = await outbox.ReservarLoteAsync(
            publicador, 3, TimeSpan.FromMinutes(10),
            reservaEm, CancellationToken.None);
        Assert.Equal(3, lote.Count);

        Assert.True(await outbox.MarcarPublicadaAsync(
            lote[0].Id, publicador, reservaEm.AddSeconds(1), CancellationToken.None));

        Assert.True(await outbox.RegistrarFalhaAsync(
            lote[1].Id, publicador, "falha de telemetria controlada",
            CancellationToken.None, reservaEm.AddSeconds(2),
            maxTentativas: 10,
            atrasoBase: TimeSpan.FromMilliseconds(1),
            atrasoMaximo: TimeSpan.FromSeconds(1)));

        await using (var conexao = await _fonteDados.OpenConnectionAsync())
        await using (var expirar = new NpgsqlCommand("""
            UPDATE outbox_mensagens
               SET reservada_ate_utc = @expirada
             WHERE id = @id AND reservada_por = @publicador
            """, conexao))
        {
            expirar.Parameters.AddWithValue("expirada", reservaEm.AddSeconds(1));
            expirar.Parameters.AddWithValue("id", lote[2].Id);
            expirar.Parameters.AddWithValue("publicador", publicador);
            Assert.Equal(1, await expirar.ExecuteNonQueryAsync());
        }

        var resumo = await outbox.ObterResumoOperacionalAsync(
            reservaEm.AddSeconds(10), CancellationToken.None);

        Assert.True(resumo.Pendentes >= 2);
        Assert.True(resumo.ReservadasAtivas >= 0);
        Assert.True(resumo.DisponiveisParaPublicacao >= 2);
        Assert.True(resumo.FalhasPermanentes >= 0);
        Assert.True(resumo.MensagemPendenteMaisAntigaUtc.HasValue);
        Assert.True(resumo.IdadeMensagemPendenteMaisAntigaSegundos!.Value >= 0);
        Assert.NotNull(resumo.P95LatenciaPublicacaoMs24h);
        Assert.True(resumo.P95LatenciaPublicacaoMs24h!.Value >= 0);
        Assert.NotNull(resumo.MediaTentativas24h);
        // A média global das últimas 24h pode incluir mensagens ainda não tentadas (0).
        // O teste garante que a métrica existe e não produz valores negativos.
        Assert.True(resumo.MediaTentativas24h!.Value >= 0);
        Assert.True(resumo.ReservasExpiradas >= 1);
        Assert.True(resumo.FalhasComErro24h >= 1);
    }

    [Fact]
    public async Task FalhaDeMigrationReverteDDLRegistroEPermiteRetomada()
    {
        var diretorioTemporario = Path.Combine(
            Path.GetTempPath(), $"nea-migrations-{Guid.NewGuid():N}");
        Directory.CreateDirectory(diretorioTemporario);

        try
        {
            foreach (var origem in Directory.GetFiles(AppContext.BaseDirectory, "*.sql")
                         .Where(path => System.Text.RegularExpressions.Regex.IsMatch(
                             Path.GetFileName(path), @"^\d{3,}_.+\.sql$")))
            {
                File.Copy(origem, Path.Combine(diretorioTemporario, Path.GetFileName(origem)));
            }

            var migrationFalha = Path.Combine(diretorioTemporario, "023_falha_controlada.sql");
            await File.WriteAllTextAsync(migrationFalha, """
                CREATE TABLE public.nea_migration_atomicity_probe (
                    id INTEGER PRIMARY KEY
                );
                SELECT 1 / 0;
                """);

            var aplicador = new AplicadorMigracoesPostgreSQL(_fonteDados);
            await Assert.ThrowsAsync<PostgresException>(
                () => aplicador.AplicarAsync(diretorioTemporario));

            await using var conexao = await _fonteDados.OpenConnectionAsync();
            var tabelaCriada = await ScalarAsync<bool>(
                conexao,
                "SELECT to_regclass('public.nea_migration_atomicity_probe') IS NOT NULL;");
            Assert.False(tabelaCriada);

            var registroParcial = await ScalarAsync<long>(
                conexao,
                "SELECT COUNT(*) FROM public.nea_schema_migrations WHERE migration_id = '023_falha_controlada.sql';");
            Assert.Equal(0L, registroParcial);

            File.Delete(migrationFalha);
            var retomada = await aplicador.AplicarAsync(diretorioTemporario);
            Assert.Equal(22, retomada.Count);
            Assert.All(retomada, item => Assert.False(item.AplicadaNestaExecucao));
        }
        finally
        {
            Directory.Delete(diretorioTemporario, recursive: true);
        }
    }

    [Fact]
    public async Task TransicaoParaSorteandoExigeDoisJogadoresDistintosEAtivos()
    {
        var agora = DateTimeOffset.UtcNow;
        var rodadaId = await _rodadas.CriarAsync(
            "oidc|operador-minimo-transicao", agora, CancellationToken.None);

        await _rodadas.TransicionarAsync(
            rodadaId, EstadoRodada.Pronta, "Preparar.", "oidc|operador-minimo-transicao",
            false, agora.AddSeconds(1), CancellationToken.None);
        await _rodadas.TransicionarAsync(
            rodadaId, EstadoRodada.Aberta, "Abrir.", "oidc|operador-minimo-transicao",
            false, agora.AddSeconds(2), CancellationToken.None);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _rodadas.TransicionarAsync(
                rodadaId, EstadoRodada.Sorteando, "Iniciar sem jogadores.",
                "oidc|operador-minimo-transicao", false, agora.AddSeconds(3), CancellationToken.None));

        await _participacoes.AssociarAsync(
            rodadaId, "oidc|minimo-transicao-1", "oidc|operador-minimo-transicao",
            agora.AddSeconds(4), CancellationToken.None);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _rodadas.TransicionarAsync(
                rodadaId, EstadoRodada.Sorteando, "Iniciar com um jogador.",
                "oidc|operador-minimo-transicao", false, agora.AddSeconds(5), CancellationToken.None));

        await _participacoes.AssociarAsync(
            rodadaId, "oidc|minimo-transicao-2", "oidc|operador-minimo-transicao",
            agora.AddSeconds(6), CancellationToken.None);

        var transicao = await _rodadas.TransicionarAsync(
            rodadaId, EstadoRodada.Sorteando, "Iniciar com dois jogadores.",
            "oidc|operador-minimo-transicao", false, agora.AddSeconds(7), CancellationToken.None);

        Assert.Equal(EstadoRodada.Sorteando, transicao.EstadoAtual);
        Assert.Equal("SORTEANDO", await ObterEstadoAsync(rodadaId));
    }

    [Fact]
    public async Task PrimeiraBolaDiretaExigeDoisJogadoresAtivos()
    {
        var agora = DateTimeOffset.UtcNow;
        var rodadaId = await _rodadas.CriarAsync(
            "oidc|operador-sorteio-minimo-direto", agora, CancellationToken.None);

        await _rodadas.TransicionarAsync(
            rodadaId, NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Pronta,
            "Preparar rodada.", "oidc|operador-sorteio-minimo-direto", false,
            agora.AddSeconds(1), CancellationToken.None);
        await _rodadas.TransicionarAsync(
            rodadaId, NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Aberta,
            "Abrir rodada.", "oidc|operador-sorteio-minimo-direto", false,
            agora.AddSeconds(2), CancellationToken.None);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.PersistirProximaBolaAsync(
                rodadaId, 47, "sorteio-minimo-zero", agora.AddSeconds(3), CancellationToken.None));

        await _participacoes.AssociarAsync(
            rodadaId, "oidc|sorteio-minimo-jogador-1",
            "oidc|operador-sorteio-minimo-direto", agora.AddSeconds(4), CancellationToken.None);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.PersistirProximaBolaAsync(
                rodadaId, 47, "sorteio-minimo-um", agora.AddSeconds(5), CancellationToken.None));

        await _participacoes.AssociarAsync(
            rodadaId, "oidc|sorteio-minimo-jogador-2",
            "oidc|operador-sorteio-minimo-direto", agora.AddSeconds(6), CancellationToken.None);

        var bola = await _repositorio.PersistirProximaBolaAsync(
            rodadaId, 47, "sorteio-minimo-dois", agora.AddSeconds(7), CancellationToken.None);

        Assert.Equal(1, bola.Sequencia);
        Assert.Equal(47, bola.Numero);
        Assert.Equal("SORTEANDO", await ObterEstadoAsync(rodadaId));
    }

    [Fact]
    public async Task PersistenciaGravaBolaEPermiteReplayIdempotente()
    {
        var rodadaId = await CriarRodadaAsync("ABERTA");
        var chave = Guid.NewGuid().ToString("N");

        var primeiro = await _repositorio.PersistirProximaBolaAsync(
            rodadaId, 47, chave, DateTimeOffset.UtcNow, CancellationToken.None);
        var replay = await _repositorio.PersistirProximaBolaAsync(
            rodadaId, 12, chave, DateTimeOffset.UtcNow, CancellationToken.None);

        Assert.Equal(primeiro.EventoId, replay.EventoId);
        Assert.Equal(primeiro.RodadaId, replay.RodadaId);
        Assert.Equal(primeiro.Sequencia, replay.Sequencia);
        Assert.Equal(primeiro.Numero, replay.Numero);
        // PostgreSQL TIMESTAMPTZ armazena precisão de microssegundos;
        // a comparação de identidade do evento não depende dos ticks do relógio local.
        Assert.Equal(primeiro.OcorridoEmUtc.ToUnixTimeMilliseconds(), replay.OcorridoEmUtc.ToUnixTimeMilliseconds());
        Assert.Equal(1, await ContarBolasAsync(rodadaId));
        Assert.Equal(1, await ContarMensagensOutboxAsync(rodadaId));
        Assert.Equal("SORTEANDO", await ObterEstadoAsync(rodadaId));
    }

    [Fact]
    public async Task CandidatoRepetidoEsubstituidoPorNumeroDisponivel()
    {
        var rodadaId = await CriarRodadaAsync("ABERTA");

        var primeira = await _repositorio.PersistirProximaBolaAsync(
            rodadaId, 28, Guid.NewGuid().ToString("N"), DateTimeOffset.UtcNow, CancellationToken.None);
        var segunda = await _repositorio.PersistirProximaBolaAsync(
            rodadaId, 28, Guid.NewGuid().ToString("N"), DateTimeOffset.UtcNow, CancellationToken.None);

        Assert.Equal(1, primeira.Sequencia);
        Assert.Equal(2, segunda.Sequencia);
        Assert.NotEqual(primeira.Numero, segunda.Numero);
        Assert.InRange(segunda.Numero, 1, 90);
    }

    [Fact]
    public async Task RodadaPausadaNaoAceitaNovaBola()
    {
        var rodadaId = await CriarRodadaAsync("PAUSADA");

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.PersistirProximaBolaAsync(
                rodadaId, 9, Guid.NewGuid().ToString("N"), DateTimeOffset.UtcNow, CancellationToken.None));

        Assert.Equal(0, await ContarBolasAsync(rodadaId));
    }

    [Fact]
    public async Task ChamadasConcorrentesDaMesmaRodadaGeramSequenciaSemRepeticao()
    {
        var rodadaId = await CriarRodadaAsync("ABERTA");
        const int quantidade = 24;

        var tarefas = Enumerable.Range(0, quantidade)
            .Select(_ => _repositorio.PersistirProximaBolaAsync(
                rodadaId, 36, Guid.NewGuid().ToString("N"), DateTimeOffset.UtcNow, CancellationToken.None));

        var eventos = await Task.WhenAll(tarefas);

        Assert.Equal(quantidade, eventos.Select(x => x.Numero).Distinct().Count());
        Assert.Equal(Enumerable.Range(1, quantidade), eventos.Select(x => x.Sequencia).Order());
        Assert.Equal(quantidade, await ContarBolasAsync(rodadaId));
    }

    [Fact]
    public async Task RodadaRegistraTransicoesDeFormaAtomicaEOrdenada()
    {
        var agora = DateTimeOffset.UtcNow;
        var rodadaId = await _rodadas.CriarAsync("operador-teste", agora, CancellationToken.None);

        var pronta = await _rodadas.TransicionarAsync(
            rodadaId, NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Pronta,
            "Configuração concluída.", "operador-teste", false, agora.AddSeconds(1), CancellationToken.None);
        var aberta = await _rodadas.TransicionarAsync(
            rodadaId, NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Aberta,
            "Início autorizado.", "operador-teste", false, agora.AddSeconds(2), CancellationToken.None);

        Assert.Equal(NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Rascunho, pronta.EstadoAnterior);
        Assert.Equal(NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Pronta, pronta.EstadoAtual);
        Assert.Equal(NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Aberta, aberta.EstadoAtual);
        Assert.Equal(3, await ContarEventosRodadaAsync(rodadaId));
        Assert.Equal("ABERTA", await ObterEstadoAsync(rodadaId));
    }

    [Fact]
    public async Task InicioDoSorteioExigeDoisJogadoresDistintosEAtivos()
    {
        var agora = DateTimeOffset.UtcNow;
        var rodadaId = await _rodadas.CriarAsync(
            "oidc|operador-minimo", agora, CancellationToken.None);

        await _rodadas.TransicionarAsync(
            rodadaId, NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Pronta,
            "Preparada.", "oidc|operador-minimo", false,
            agora.AddSeconds(1), CancellationToken.None);
        await _rodadas.TransicionarAsync(
            rodadaId, NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Aberta,
            "Aberta.", "oidc|operador-minimo", false,
            agora.AddSeconds(2), CancellationToken.None);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _rodadas.TransicionarAsync(
                rodadaId, NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Sorteando,
                "Iniciar sem participantes.", "oidc|operador-minimo", false,
                agora.AddSeconds(3), CancellationToken.None));

        await _participacoes.AssociarAsync(
            rodadaId, "oidc|minimo-jogador-1", "oidc|operador-minimo",
            agora.AddSeconds(4), CancellationToken.None);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _rodadas.TransicionarAsync(
                rodadaId, NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Sorteando,
                "Iniciar com um participante.", "oidc|operador-minimo", false,
                agora.AddSeconds(5), CancellationToken.None));

        await _participacoes.AssociarAsync(
            rodadaId, "oidc|minimo-jogador-2", "oidc|operador-minimo",
            agora.AddSeconds(6), CancellationToken.None);

        var transicao = await _rodadas.TransicionarAsync(
            rodadaId, NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Sorteando,
            "Iniciar com dois participantes.", "oidc|operador-minimo", false,
            agora.AddSeconds(7), CancellationToken.None);

        Assert.Equal(NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Sorteando, transicao.EstadoAtual);
        Assert.Equal("SORTEANDO", await ObterEstadoAsync(rodadaId));
    }

    [Fact]
    public async Task ParticipanteRevogadoNaoContaParaMinimoDeDoisJogadores()
    {
        var agora = DateTimeOffset.UtcNow;
        var rodadaId = await _rodadas.CriarAsync(
            "oidc|operador-minimo-revogacao", agora, CancellationToken.None);
        const string primeiro = "oidc|minimo-revogacao-1";
        const string segundo = "oidc|minimo-revogacao-2";

        await _participacoes.AssociarAsync(
            rodadaId, primeiro, "oidc|operador-minimo-revogacao",
            agora, CancellationToken.None);
        await _participacoes.AssociarAsync(
            rodadaId, segundo, "oidc|operador-minimo-revogacao",
            agora.AddMilliseconds(1), CancellationToken.None);
        await _participacoes.RevogarAsync(
            rodadaId, segundo, "oidc|operador-minimo-revogacao",
            agora.AddMilliseconds(2), CancellationToken.None);

        await _rodadas.TransicionarAsync(
            rodadaId, NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Pronta,
            "Preparada.", "oidc|operador-minimo-revogacao", false,
            agora.AddSeconds(1), CancellationToken.None);
        await _rodadas.TransicionarAsync(
            rodadaId, NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Aberta,
            "Aberta.", "oidc|operador-minimo-revogacao", false,
            agora.AddSeconds(2), CancellationToken.None);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _rodadas.TransicionarAsync(
                rodadaId, NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Sorteando,
                "Iniciar com jogador revogado.", "oidc|operador-minimo-revogacao", false,
                agora.AddSeconds(3), CancellationToken.None));
    }

    [Fact]
    public async Task RodadaRejeitaSaltoDeEstadoSemRegistrarEvento()
    {
        var rodadaId = await _rodadas.CriarAsync(
            "operador-teste", DateTimeOffset.UtcNow, CancellationToken.None);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _rodadas.TransicionarAsync(
                rodadaId, NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Aberta,
                "Tentativa inválida.", "operador-teste", false,
                DateTimeOffset.UtcNow, CancellationToken.None));

        Assert.Equal(1, await ContarEventosRodadaAsync(rodadaId));
        Assert.Equal("RASCUNHO", await ObterEstadoAsync(rodadaId));
    }

    [Fact]
    public async Task OutboxReservaMensagemEConfirmaPublicacao()
    {
        var rodadaId = await CriarRodadaAsync("ABERTA");
        await _repositorio.PersistirProximaBolaAsync(
            rodadaId, 63, Guid.NewGuid().ToString("N"), DateTimeOffset.UtcNow, CancellationToken.None);

        var lote = await _outbox.ReservarLoteAsync(
            "publicador-teste-1", 200, TimeSpan.FromMinutes(1), DateTimeOffset.UtcNow, CancellationToken.None);

        var mensagem = Assert.Single(lote, x => x.AgregadoId == rodadaId);
        Assert.Equal("BOLA_SORTEADA", mensagem.TipoEvento);
        using var documento = JsonDocument.Parse(mensagem.ConteudoJson);
        Assert.Equal(63, documento.RootElement.GetProperty("numero").GetInt32());
        Assert.Equal(1, mensagem.Tentativas);

        Assert.True(await _outbox.MarcarPublicadaAsync(
            mensagem.Id, "publicador-teste-1", DateTimeOffset.UtcNow, CancellationToken.None));

        var loteSeguinte = await _outbox.ReservarLoteAsync(
            "publicador-teste-2", 200, TimeSpan.FromMinutes(1), DateTimeOffset.UtcNow, CancellationToken.None);
        Assert.DoesNotContain(loteSeguinte, x => x.Id == mensagem.Id);
    }

    [Fact]
    public async Task OutboxReservaMilMensagensEmDezPublicadoresSemDuplicidade()
    {
        const int quantidadeMensagens = 1000;
        const int quantidadePublicadores = 10;
        var agora = DateTimeOffset.UtcNow;

        await using (var conexao = await _fonteDados.OpenConnectionAsync())
        {
            await using var popular = new NpgsqlCommand(
                """
                WITH rodadas_sinteticas AS (
                    INSERT INTO rodadas (id, estado)
                    SELECT md5('aud13-rodada-' || serie::text)::uuid, 'RASCUNHO'
                      FROM generate_series(1, @quantidade) AS serie
                    RETURNING id
                )
                INSERT INTO outbox_mensagens
                    (id, agregado_id, tipo_evento, conteudo_json,
                     criada_em_utc, publicada_em_utc, tentativas)
                SELECT
                    md5('aud13-outbox-' || row_number() OVER (ORDER BY id)::text)::uuid,
                    id,
                    'EVENTO_SINTETICO',
                    jsonb_build_object('origem', 'teste-concorrencia'),
                    @criada + row_number() OVER (ORDER BY id) * INTERVAL '1 millisecond',
                    NULL,
                    0
                  FROM rodadas_sinteticas
                """, conexao);
            popular.Parameters.AddWithValue("quantidade", quantidadeMensagens);
            popular.Parameters.AddWithValue("criada", new DateTimeOffset(2000, 1, 1, 0, 0, 0, TimeSpan.Zero));
            Assert.Equal(quantidadeMensagens, await popular.ExecuteNonQueryAsync());
        }

        var reservas = await Task.WhenAll(
            Enumerable.Range(1, quantidadePublicadores).Select(indice =>
                _outbox.ReservarLoteAsync(
                    $"publicador-aud13-{indice}",
                    100,
                    TimeSpan.FromMinutes(2),
                    agora,
                    CancellationToken.None)));

        var mensagens = reservas.SelectMany(lote => lote).ToArray();
        Assert.Equal(quantidadeMensagens, mensagens.Length);
        Assert.Equal(quantidadeMensagens, mensagens.Select(mensagem => mensagem.Id).Distinct().Count());
        Assert.All(reservas, lote => Assert.Equal(100, lote.Count));

        await using var verificar = await _fonteDados.OpenConnectionAsync();
        await using var comando = new NpgsqlCommand(
            """
            SELECT COUNT(*), COUNT(DISTINCT id),
                   COUNT(*) FILTER (WHERE reservada_por IS NOT NULL)
              FROM outbox_mensagens
             WHERE tipo_evento = 'EVENTO_SINTETICO'
            """, verificar);
        await using var leitor = await comando.ExecuteReaderAsync();
        Assert.True(await leitor.ReadAsync());
        Assert.Equal(quantidadeMensagens, leitor.GetInt64(0));
        Assert.Equal(quantidadeMensagens, leitor.GetInt64(1));
        Assert.Equal(quantidadeMensagens, leitor.GetInt64(2));
    }

    [Fact]
    public async Task FalhaDePublicacaoLiberaMensagemParaNovaTentativa()
    {
        var rodadaId = await CriarRodadaAsync("ABERTA");
        var agora = DateTimeOffset.UtcNow;
        await _repositorio.PersistirProximaBolaAsync(
            rodadaId, 64, Guid.NewGuid().ToString("N"), agora, CancellationToken.None);

        var primeiraReserva = await _outbox.ReservarLoteAsync(
            "publicador-a", 200, TimeSpan.FromMinutes(1), agora, CancellationToken.None);
        var mensagem = Assert.Single(primeiraReserva, x => x.AgregadoId == rodadaId);

        Assert.True(await _outbox.RegistrarFalhaAsync(
            mensagem.Id, "publicador-a", "falha simulada no teste", CancellationToken.None,
            agora, atrasoBase: TimeSpan.FromSeconds(2), atrasoMaximo: TimeSpan.FromSeconds(8)));

        var antesDoPrazo = await _outbox.ReservarLoteAsync(
            "publicador-b", 200, TimeSpan.FromMinutes(1), agora.AddSeconds(1), CancellationToken.None);
        Assert.DoesNotContain(antesDoPrazo, x => x.Id == mensagem.Id);

        var segundaReserva = await _outbox.ReservarLoteAsync(
            "publicador-b", 200, TimeSpan.FromMinutes(1), agora.AddSeconds(2), CancellationToken.None);
        var repetida = Assert.Single(segundaReserva, x => x.Id == mensagem.Id);
        Assert.Equal(mensagem.Id, repetida.Id);
        Assert.Equal(2, repetida.Tentativas);
    }

    [Fact]
    public async Task OutboxSemDestinatariosAdiaMensagemSemConsumirTentativas()
    {
        var rodadaId = await CriarRodadaAsync("ABERTA");
        var agora = DateTimeOffset.UtcNow;
        await _repositorio.PersistirProximaBolaAsync(
            rodadaId, 69, Guid.NewGuid().ToString("N"), agora, CancellationToken.None);

        await _participacoes.RevogarAsync(
            rodadaId, "oidc|teste-jogador-1", "oidc|teste-fixture",
            agora.AddMilliseconds(1), CancellationToken.None);
        await _participacoes.RevogarAsync(
            rodadaId, "oidc|teste-jogador-2", "oidc|teste-fixture",
            agora.AddMilliseconds(2), CancellationToken.None);

        var lote = await _outbox.ReservarLoteAsync(
            "publicador-aud21", 200, TimeSpan.FromMinutes(1), agora, CancellationToken.None);
        var mensagem = Assert.Single(lote, item => item.AgregadoId == rodadaId);
        Assert.Equal(1, mensagem.Tentativas);

        Assert.True(await _outbox.AdiarSemDestinatariosAsync(
            mensagem.Id, "publicador-aud21", agora,
            TimeSpan.FromSeconds(5), CancellationToken.None));

        await using (var conexao = await _fonteDados.OpenConnectionAsync())
        await using (var comando = new NpgsqlCommand(
            """
            SELECT tentativas, tentativas_ciclo, reservada_por,
                   falha_permanente_em_utc IS NULL,
                   disponivel_em_utc
              FROM outbox_mensagens
             WHERE id = @id
            """, conexao))
        {
            comando.Parameters.AddWithValue("id", mensagem.Id);
            await using var leitor = await comando.ExecuteReaderAsync();
            Assert.True(await leitor.ReadAsync());
            Assert.Equal(0, leitor.GetInt32(0));
            Assert.Equal(0, leitor.GetInt32(1));
            Assert.True(leitor.IsDBNull(2));
            Assert.True(leitor.GetBoolean(3));
            Assert.Equal(agora.AddSeconds(5).ToUnixTimeMilliseconds(), leitor.GetFieldValue<DateTimeOffset>(4).ToUnixTimeMilliseconds());
        }

        var antesDoPrazo = await _outbox.ReservarLoteAsync(
            "publicador-aud21-b", 200, TimeSpan.FromMinutes(1),
            agora.AddSeconds(4), CancellationToken.None);
        Assert.DoesNotContain(antesDoPrazo, item => item.Id == mensagem.Id);

        var aposPrazo = await _outbox.ReservarLoteAsync(
            "publicador-aud21-b", 200, TimeSpan.FromMinutes(1),
            agora.AddSeconds(5), CancellationToken.None);
        var recuperada = Assert.Single(aposPrazo, item => item.Id == mensagem.Id);
        Assert.Equal(1, recuperada.Tentativas);
    }


    [Fact]
    public async Task OutboxAplicaRetentativaExponencialELimiteDeFalhasPermanentes()
    {
        var rodadaId = await CriarRodadaAsync("ABERTA");
        var agora = DateTimeOffset.UtcNow;
        await _repositorio.PersistirProximaBolaAsync(
            rodadaId, 66, Guid.NewGuid().ToString("N"), agora, CancellationToken.None);

        var atual = await _outbox.ReservarLoteAsync(
            "publicador-aud17", 200, TimeSpan.FromMinutes(1), agora, CancellationToken.None);
        var mensagem = Assert.Single(atual, x => x.AgregadoId == rodadaId);

        Assert.True(await _outbox.RegistrarFalhaAsync(
            mensagem.Id, "publicador-aud17", "falha tentativa 1", CancellationToken.None,
            agora, maxTentativas: 3, atrasoBase: TimeSpan.FromSeconds(2),
            atrasoMaximo: TimeSpan.FromSeconds(8)));

        var bloqueadaAntesDoPrazo = await _outbox.ReservarLoteAsync(
            "publicador-aud17-b", 200, TimeSpan.FromMinutes(1),
            agora.AddSeconds(1), CancellationToken.None);
        Assert.DoesNotContain(bloqueadaAntesDoPrazo, x => x.Id == mensagem.Id);

        atual = await _outbox.ReservarLoteAsync(
            "publicador-aud17-b", 200, TimeSpan.FromMinutes(1),
            agora.AddSeconds(2), CancellationToken.None);
        mensagem = Assert.Single(atual, x => x.AgregadoId == rodadaId);
        Assert.Equal(2, mensagem.Tentativas);
        Assert.True(await _outbox.RegistrarFalhaAsync(
            mensagem.Id, "publicador-aud17-b", "falha tentativa 2", CancellationToken.None,
            agora.AddSeconds(2), maxTentativas: 3, atrasoBase: TimeSpan.FromSeconds(2),
            atrasoMaximo: TimeSpan.FromSeconds(8)));

        var bloqueadaEntreTentativas = await _outbox.ReservarLoteAsync(
            "publicador-aud17-c", 200, TimeSpan.FromMinutes(1),
            agora.AddSeconds(5), CancellationToken.None);
        Assert.DoesNotContain(bloqueadaEntreTentativas, x => x.Id == mensagem.Id);

        atual = await _outbox.ReservarLoteAsync(
            "publicador-aud17-c", 200, TimeSpan.FromMinutes(1),
            agora.AddSeconds(6), CancellationToken.None);
        mensagem = Assert.Single(atual, x => x.AgregadoId == rodadaId);
        Assert.Equal(3, mensagem.Tentativas);
        Assert.True(await _outbox.RegistrarFalhaAsync(
            mensagem.Id, "publicador-aud17-c", "falha tentativa 3", CancellationToken.None,
            agora.AddSeconds(6), maxTentativas: 3, atrasoBase: TimeSpan.FromSeconds(2),
            atrasoMaximo: TimeSpan.FromSeconds(8)));

        var aposLimite = await _outbox.ReservarLoteAsync(
            "publicador-aud17-d", 200, TimeSpan.FromMinutes(1),
            agora.AddHours(1), CancellationToken.None);
        Assert.DoesNotContain(aposLimite, x => x.Id == mensagem.Id);

        await using var conexao = await _fonteDados.OpenConnectionAsync();
        await using var comando = new NpgsqlCommand(
            """
            SELECT tentativas, falha_permanente_em_utc IS NOT NULL,
                   ultimo_erro, reservada_por
              FROM outbox_mensagens
             WHERE id = @id
            """, conexao);
        comando.Parameters.AddWithValue("id", mensagem.Id);
        await using var leitor = await comando.ExecuteReaderAsync();
        Assert.True(await leitor.ReadAsync());
        Assert.Equal(3, leitor.GetInt32(0));
        Assert.True(leitor.GetBoolean(1));
        Assert.Equal("falha tentativa 3", leitor.GetString(2));
        Assert.True(leitor.IsDBNull(3));
    }

    [Fact]
    public async Task OutboxResumoEConsultaOperacionalExibemFalhaPermanente()
    {
        var rodadaId = await CriarRodadaAsync("ABERTA");
        var agora = DateTimeOffset.UtcNow;
        await _repositorio.PersistirProximaBolaAsync(
            rodadaId, 67, Guid.NewGuid().ToString("N"), agora, CancellationToken.None);

        var lote = await _outbox.ReservarLoteAsync(
            "publicador-aud18", 200, TimeSpan.FromMinutes(1), agora, CancellationToken.None);
        var mensagem = Assert.Single(lote, item => item.AgregadoId == rodadaId);

        Assert.True(await _outbox.RegistrarFalhaAsync(
            mensagem.Id, "publicador-aud18", "falha terminal de teste", CancellationToken.None,
            agora, maxTentativas: 1, atrasoBase: TimeSpan.FromSeconds(1),
            atrasoMaximo: TimeSpan.FromSeconds(2)));

        var resumo = await _outbox.ObterResumoOperacionalAsync(
            agora.AddSeconds(1), CancellationToken.None);
        Assert.True(resumo.FalhasPermanentes >= 1);

        var falhas = await _outbox.ListarFalhasPermanentesAsync(100, CancellationToken.None);
        var falha = Assert.Single(falhas, item => item.Id == mensagem.Id);
        Assert.Equal(rodadaId, falha.AgregadoId);
        Assert.Equal("BOLA_SORTEADA", falha.TipoEvento);
        Assert.Equal(1, falha.Tentativas);
        Assert.Equal("falha terminal de teste", falha.UltimoErro);
    }


    [Fact]
    public async Task ReativacaoOutboxPreservaTentativasTotaisERegistraAuditoriaImutavel()
    {
        var rodadaId = await CriarRodadaAsync("ABERTA");
        var agora = DateTimeOffset.UtcNow;
        await _repositorio.PersistirProximaBolaAsync(
            rodadaId, 68, Guid.NewGuid().ToString("N"), agora, CancellationToken.None);

        var lote = await _outbox.ReservarLoteAsync(
            "publicador-aud19", 200, TimeSpan.FromMinutes(1), agora, CancellationToken.None);
        var mensagem = Assert.Single(lote, item => item.AgregadoId == rodadaId);

        Assert.True(await _outbox.RegistrarFalhaAsync(
            mensagem.Id, "publicador-aud19", "falha que exige análise", CancellationToken.None,
            agora, maxTentativas: 1, atrasoBase: TimeSpan.FromSeconds(1),
            atrasoMaximo: TimeSpan.FromSeconds(2)));

        Assert.True(await _outbox.ReativarFalhaPermanenteAsync(
            mensagem.Id, "oidc|administrador-aud19",
            "Correção da integração externa confirmada.", agora.AddSeconds(1),
            CancellationToken.None));

        await using (var conexao = await _fonteDados.OpenConnectionAsync())
        await using (var comando = new NpgsqlCommand(
            """
            SELECT tentativas, tentativas_ciclo, falha_permanente_em_utc IS NULL
              FROM outbox_mensagens
             WHERE id = @id
            """, conexao))
        {
            comando.Parameters.AddWithValue("id", mensagem.Id);
            await using var leitor = await comando.ExecuteReaderAsync();
            Assert.True(await leitor.ReadAsync());
            Assert.Equal(1, leitor.GetInt32(0));
            Assert.Equal(0, leitor.GetInt32(1));
            Assert.True(leitor.GetBoolean(2));
        }

        var registros = await _outbox.ListarReprocessamentosAsync(
            mensagem.Id, CancellationToken.None);
        var auditoria = Assert.Single(registros);
        Assert.Equal("oidc|administrador-aud19", auditoria.AtorSub);
        Assert.Equal("Correção da integração externa confirmada.", auditoria.Motivo);
        Assert.Equal(1, auditoria.TentativasAnteriores);

        var novaReserva = await _outbox.ReservarLoteAsync(
            "publicador-aud19-retry", 200, TimeSpan.FromMinutes(1),
            agora.AddSeconds(2), CancellationToken.None);
        var recuperada = Assert.Single(novaReserva, item => item.Id == mensagem.Id);
        Assert.Equal(2, recuperada.Tentativas);

        Assert.False(await _outbox.ReativarFalhaPermanenteAsync(
            mensagem.Id, "oidc|administrador-aud19",
            "Tentativa repetida sem falha terminal.", agora.AddSeconds(3),
            CancellationToken.None));
    }


    [Fact]
    public async Task ReservaExpiradaPermiteRecuperacaoEImpedeConfirmacaoDoPublicadorAntigo()
    {
        var rodadaId = await CriarRodadaAsync("ABERTA");
        await _repositorio.PersistirProximaBolaAsync(
            rodadaId, 65, Guid.NewGuid().ToString("N"), DateTimeOffset.UtcNow, CancellationToken.None);

        var inicio = DateTimeOffset.UtcNow;
        var primeiraReserva = await _outbox.ReservarLoteAsync(
            "publicador-interrompido", 200, TimeSpan.FromSeconds(30),
            inicio, CancellationToken.None);
        var mensagem = Assert.Single(primeiraReserva, x => x.AgregadoId == rodadaId);
        Assert.Equal(1, mensagem.Tentativas);

        var antesDaExpiracao = await _outbox.ReservarLoteAsync(
            "publicador-recuperacao", 200, TimeSpan.FromMinutes(1),
            inicio.AddSeconds(29), CancellationToken.None);
        Assert.DoesNotContain(antesDaExpiracao, x => x.Id == mensagem.Id);

        var aposExpiracao = await _outbox.ReservarLoteAsync(
            "publicador-recuperacao", 200, TimeSpan.FromMinutes(1),
            inicio.AddSeconds(31), CancellationToken.None);
        var recuperada = Assert.Single(aposExpiracao, x => x.Id == mensagem.Id);
        Assert.Equal(2, recuperada.Tentativas);

        Assert.False(await _outbox.MarcarPublicadaAsync(
            mensagem.Id, "publicador-interrompido", inicio.AddSeconds(32), CancellationToken.None));
        Assert.False(await _outbox.RegistrarFalhaAsync(
            mensagem.Id, "publicador-interrompido", "tentativa obsoleta", CancellationToken.None));
        Assert.True(await _outbox.MarcarPublicadaAsync(
            mensagem.Id, "publicador-recuperacao", inicio.AddSeconds(33), CancellationToken.None));

        var aposConfirmacao = await _outbox.ReservarLoteAsync(
            "publicador-final", 200, TimeSpan.FromMinutes(1),
            inicio.AddSeconds(34), CancellationToken.None);
        Assert.DoesNotContain(aposConfirmacao, x => x.Id == mensagem.Id);
    }

    [Fact]
    public async Task TrilhaUnificadaRecuperaTransicoesEBolasEmSequencia()
    {
        var agora = DateTimeOffset.UtcNow;
        var rodadaId = await _rodadas.CriarAsync(
            "oidc|operador", agora, CancellationToken.None);
        await _participacoes.AssociarAsync(
            rodadaId, "oidc|trilha-jogador-1", "oidc|operador", agora.AddMilliseconds(10), CancellationToken.None);
        await _participacoes.AssociarAsync(
            rodadaId, "oidc|trilha-jogador-2", "oidc|operador", agora.AddMilliseconds(1), CancellationToken.None);
        await _rodadas.TransicionarAsync(
            rodadaId, NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Pronta,
            "Configuração concluída.", "oidc|operador", false,
            agora.AddSeconds(1), CancellationToken.None);
        await _rodadas.TransicionarAsync(
            rodadaId, NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Aberta,
            "Rodada aberta.", "oidc|operador", false,
            agora.AddSeconds(2), CancellationToken.None);

        var bola = await _repositorio.PersistirProximaBolaAsync(
            rodadaId, 72, Guid.NewGuid().ToString("N"),
            agora.AddSeconds(3), CancellationToken.None);

        var todos = await _eventos.ObterAposAsync(
            rodadaId, 0, 100, CancellationToken.None);
        Assert.Equal(4, todos.Count);
        Assert.Equal(Enumerable.Range(1, 4), todos.Select(x => x.Sequencia));
        var eventoBola = Assert.Single(todos, x => x.TipoEvento == "BOLA_SORTEADA");
        Assert.Equal(bola.EventoId, eventoBola.EventoId);
        Assert.Equal(72, eventoBola.NumeroBola);
        Assert.Equal(1, eventoBola.SequenciaBola);
        Assert.Equal("SORTEANDO", eventoBola.EstadoNovo);

        var posteriores = await _eventos.ObterAposAsync(
            rodadaId, 2, 2, CancellationToken.None);
        Assert.Equal(2, posteriores.Count);
        Assert.Equal(3, posteriores[0].Sequencia);
        Assert.Equal(4, posteriores[1].Sequencia);
    }

    [Fact]
    public async Task RecuperacaoDeEventosEmPaginasNaoPerdeNemDuplicaEventos()
    {
        var agora = DateTimeOffset.UtcNow;
        var rodadaId = await _rodadas.CriarAsync(
            "oidc|operador-aud20", agora, CancellationToken.None);
        await _participacoes.AssociarAsync(
            rodadaId, "oidc|aud20-jogador-1", "oidc|operador-aud20", agora.AddMilliseconds(10), CancellationToken.None);
        await _participacoes.AssociarAsync(
            rodadaId, "oidc|aud20-jogador-2", "oidc|operador-aud20", agora.AddMilliseconds(1), CancellationToken.None);
        await _rodadas.TransicionarAsync(
            rodadaId, NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Pronta,
            "Preparada para teste de reconexão.", "oidc|operador-aud20", false,
            agora.AddSeconds(1), CancellationToken.None);
        await _rodadas.TransicionarAsync(
            rodadaId, NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Aberta,
            "Aberta para teste de reconexão.", "oidc|operador-aud20", false,
            agora.AddSeconds(2), CancellationToken.None);

        for (var indice = 0; indice < 20; indice++)
        {
            await _repositorio.PersistirProximaBolaAsync(
                rodadaId, 41, $"aud20-evento-{indice}",
                agora.AddSeconds(3 + indice), CancellationToken.None);
        }

        const int tamanhoPagina = 7;
        var cursor = 0;
        var recuperados = new List<EventoRodadaConsulta>();
        while (true)
        {
            var pagina = await _eventos.ObterAposAsync(
                rodadaId, cursor, tamanhoPagina, CancellationToken.None);
            if (pagina.Count == 0)
                break;

            Assert.True(pagina.Count <= tamanhoPagina);
            Assert.All(pagina, evento => Assert.True(evento.Sequencia > cursor));
            recuperados.AddRange(pagina);
            cursor = pagina[^1].Sequencia;
        }

        Assert.Equal(23, recuperados.Count);
        Assert.Equal(Enumerable.Range(1, 23), recuperados.Select(item => item.Sequencia));
        Assert.Equal(23, recuperados.Select(item => item.EventoId).Distinct().Count());

        var semNovosEventos = await _eventos.ObterAposAsync(
            rodadaId, cursor, tamanhoPagina, CancellationToken.None);
        Assert.Empty(semNovosEventos);
    }


    [Fact]
    public async Task ParticipanteAssociadoPodeEntrarNaRodada()
    {
        var rodadaId = await CriarRodadaAsync("ABERTA", incluirDoisJogadores: false);
        const string jogadorSub = "oidc|jogador-teste";
        const string operadorSub = "oidc|operador-teste";

        Assert.False(await _participacoes.UsuarioParticipaAsync(
            rodadaId, jogadorSub, CancellationToken.None));

        await _participacoes.AssociarAsync(
            rodadaId, jogadorSub, operadorSub, DateTimeOffset.UtcNow, CancellationToken.None);

        Assert.True(await _participacoes.UsuarioParticipaAsync(
            rodadaId, jogadorSub, CancellationToken.None));
    }

    [Fact]
    public async Task ParticipacaoRevogadaNaoAutorizaMaisAEntrada()
    {
        var rodadaId = await CriarRodadaAsync("ABERTA", incluirDoisJogadores: false);
        const string jogadorSub = "oidc|jogador-revogado";
        const string operadorSub = "oidc|operador-teste";
        var agora = DateTimeOffset.UtcNow;

        await _participacoes.AssociarAsync(
            rodadaId, jogadorSub, operadorSub, agora, CancellationToken.None);

        Assert.True(await _participacoes.RevogarAsync(
            rodadaId, jogadorSub, operadorSub, agora.AddMinutes(1), CancellationToken.None));

        Assert.False(await _participacoes.UsuarioParticipaAsync(
            rodadaId, jogadorSub, CancellationToken.None));
        Assert.False(await _participacoes.RevogarAsync(
            rodadaId, jogadorSub, operadorSub, agora.AddMinutes(2), CancellationToken.None));
    }

    [Fact]
    public async Task ListaDeDestinatariosExcluiParticipantesRevogados()
    {
        var rodadaId = await CriarRodadaAsync("ABERTA", incluirDoisJogadores: false);
        var agora = DateTimeOffset.UtcNow;

        await _participacoes.AssociarAsync(
            rodadaId, "oidc|jogador-ativo", "oidc|operador",
            agora, CancellationToken.None);
        await _participacoes.AssociarAsync(
            rodadaId, "oidc|jogador-revogado", "oidc|operador",
            agora, CancellationToken.None);
        await _participacoes.RevogarAsync(
            rodadaId, "oidc|jogador-revogado", "oidc|operador",
            agora.AddSeconds(1), CancellationToken.None);

        var destinatarios = await _participacoes.ObterUsuariosAtivosAsync(
            rodadaId, CancellationToken.None);

        Assert.Equal(new[] { "oidc|jogador-ativo" }, destinatarios);
    }

    [Fact]
    public async Task AssociacaoRejeitaRodadaInexistente()
    {
        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            _participacoes.AssociarAsync(
                Guid.NewGuid(), "oidc|jogador", "oidc|operador",
                DateTimeOffset.UtcNow, CancellationToken.None));
    }


    [Fact]
    public async Task CartelaDistribuidaSoPodeSerConsultadaPeloJogadorDono()
    {
        var rodadaId = await CriarRodadaAsync("RASCUNHO");
        const string jogadorSub = "oidc|jogador-cartela";
        await _participacoes.AssociarAsync(
            rodadaId, jogadorSub, "oidc|operador",
            DateTimeOffset.UtcNow, CancellationToken.None);

        var cartela = CartelaDistribuida.Criar(
            Guid.NewGuid(), rodadaId, jogadorSub, 1,
            GeradorCartela15.GerarCartela90(), DateTimeOffset.UtcNow);
        await _cartelas.DistribuirAsync(cartela, CancellationToken.None);

        var doDono = await _cartelas.ListarDoUsuarioAsync(
            rodadaId, jogadorSub, CancellationToken.None);
        var deOutroUsuario = await _cartelas.ListarDoUsuarioAsync(
            rodadaId, "oidc|outro-jogador", CancellationToken.None);

        var recuperada = Assert.Single(doDono);
        Assert.Equal(cartela.Id, recuperada.Id);
        Assert.Equal(15, recuperada.Cartela.Numeros.Count);
        Assert.Empty(deOutroUsuario);
    }

    [Fact]
    public async Task CartelaNaoPodeSerDistribuidaAParticipanteRevogado()
    {
        var rodadaId = await CriarRodadaAsync("RASCUNHO");
        const string jogadorSub = "oidc|jogador-revogado-cartela";
        var agora = DateTimeOffset.UtcNow;
        await _participacoes.AssociarAsync(
            rodadaId, jogadorSub, "oidc|operador", agora, CancellationToken.None);
        await _participacoes.RevogarAsync(
            rodadaId, jogadorSub, "oidc|operador", agora.AddSeconds(1), CancellationToken.None);

        var cartela = CartelaDistribuida.Criar(
            Guid.NewGuid(), rodadaId, jogadorSub, 1,
            GeradorCartela15.GerarCartela90(), agora.AddSeconds(2));

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            _cartelas.DistribuirAsync(cartela, CancellationToken.None));
    }

    [Fact]
    public async Task CartelaNaoPodeSerDistribuidaAposAberturaDaRodada()
    {
        var rodadaId = await CriarRodadaAsync("ABERTA");
        const string jogadorSub = "oidc|jogador-rodada-aberta";
        await _participacoes.AssociarAsync(
            rodadaId, jogadorSub, "oidc|operador",
            DateTimeOffset.UtcNow, CancellationToken.None);

        var cartela = CartelaDistribuida.Criar(
            Guid.NewGuid(), rodadaId, jogadorSub, 1,
            GeradorCartela15.GerarCartela90(), DateTimeOffset.UtcNow);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _cartelas.DistribuirAsync(cartela, CancellationToken.None));
    }


    [Fact]
    public async Task PerfilJogadorAtualizaNomeSemAlterarIdentidadeOuExporOutroPerfil()
    {
        const string jogadorSub = "oidc|perfil-jogador";
        var criado = await _jogadores.SalvarPerfilAsync(
            jogadorSub, "Jogador Um", DateTimeOffset.UtcNow, CancellationToken.None);
        var atualizado = await _jogadores.SalvarPerfilAsync(
            jogadorSub, "Jogador Atualizado", DateTimeOffset.UtcNow.AddMinutes(1), CancellationToken.None);

        Assert.Equal(jogadorSub, atualizado.UsuarioSub);
        Assert.Equal("Jogador Atualizado", atualizado.NomeExibicao);
        Assert.Equal(criado.CriadoEmUtc, atualizado.CriadoEmUtc);
        Assert.NotNull(await _jogadores.ObterPerfilAsync(jogadorSub, CancellationToken.None));
        Assert.Null(await _jogadores.ObterPerfilAsync("oidc|outro-jogador", CancellationToken.None));
    }


    [Fact]
    public async Task MarcaCartelaAutomaticamenteComBaseNasBolasPersistidas()
    {
        var agora = DateTimeOffset.UtcNow;
        var rodadaId = await _rodadas.CriarAsync("oidc|operador", agora, CancellationToken.None);
        const string jogadorSub = "oidc|jogador-marcacao";
        await _participacoes.AssociarAsync(
            rodadaId, jogadorSub, "oidc|operador", agora, CancellationToken.None);

        await _participacoes.AssociarAsync(
            rodadaId, "oidc|marcacao-auto-jogador-2", "oidc|operador", agora.AddMilliseconds(10), CancellationToken.None);
        var cartela = CartelaDistribuida.Criar(
            Guid.NewGuid(), rodadaId, jogadorSub, 1,
            GeradorCartela15.GerarCartela90(), agora);
        await _cartelas.DistribuirAsync(cartela, CancellationToken.None);

        await _rodadas.TransicionarAsync(
            rodadaId, NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Pronta,
            "Preparada.", "oidc|operador", false, agora.AddSeconds(1), CancellationToken.None);
        await _rodadas.TransicionarAsync(
            rodadaId, NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Aberta,
            "Aberta.", "oidc|operador", false, agora.AddSeconds(2), CancellationToken.None);

        var numeroSorteado = cartela.Cartela.Numeros[0];
        await _repositorio.PersistirProximaBolaAsync(
            rodadaId, numeroSorteado, Guid.NewGuid().ToString("N"),
            agora.AddSeconds(3), CancellationToken.None);

        var visoes = await _cartelas.ListarDoUsuarioComMarcacoesAsync(
            rodadaId, jogadorSub, CancellationToken.None);
        var visao = Assert.Single(visoes);

        Assert.Contains(numeroSorteado, visao.NumerosMarcados);
        Assert.Contains(0, visao.PosicoesMarcadas);
        var posicaoMatriz = cartela.Matriz.Posicoes.Single(posicao => posicao.Numero == numeroSorteado);
        Assert.Contains(posicaoMatriz, visao.PosicoesMarcadas3x9);
        Assert.Single(visao.NumerosMarcados);
    }


    [Fact]
    public async Task MarcacaoManualRejeitaReferenciaDeBolaDeOutraRodada()
    {
        var agora = DateTimeOffset.UtcNow;
        var rodadaCartela = await _rodadas.CriarAsync("oidc|operador", agora, CancellationToken.None);
        var rodadaBola = await _rodadas.CriarAsync("oidc|operador", agora, CancellationToken.None);
        await _participacoes.AssociarAsync(
            rodadaBola, "oidc|bola-outra-rodada-1", "oidc|operador", agora.AddMilliseconds(10), CancellationToken.None);
        await _participacoes.AssociarAsync(
            rodadaBola, "oidc|bola-outra-rodada-2", "oidc|operador", agora.AddMilliseconds(1), CancellationToken.None);
        const string jogadorSub = "oidc|jogador-integridade-bola";

        await _participacoes.AssociarAsync(
            rodadaCartela, jogadorSub, "oidc|operador", agora, CancellationToken.None);
        var cartela = CartelaDistribuida.Criar(
            Guid.NewGuid(), rodadaCartela, jogadorSub, 1,
            GeradorCartela15.GerarCartela90(), agora);
        await _cartelas.DistribuirAsync(cartela, CancellationToken.None);

        await _rodadas.TransicionarAsync(
            rodadaBola, NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Pronta,
            "Preparada.", "oidc|operador", false, agora.AddSeconds(1), CancellationToken.None);
        await _rodadas.TransicionarAsync(
            rodadaBola, NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Aberta,
            "Aberta.", "oidc|operador", false, agora.AddSeconds(2), CancellationToken.None);

        var numero = cartela.Cartela.Numeros[0];
        var bolaOutraRodada = await _repositorio.PersistirProximaBolaAsync(
            rodadaBola, numero, "bola-de-outra-rodada",
            agora.AddSeconds(3), CancellationToken.None);

        await using var conexao = await _fonteDados.OpenConnectionAsync();
        await using var comando = new NpgsqlCommand(
            """
            INSERT INTO solicitacoes_marcacao_manual
                (id, rodada_id, cartela_id, usuario_sub, numero, resultado,
                 motivo, bola_id, sequencia_bola, chave_idempotencia, criada_em_utc)
            VALUES
                (@id, @rodada, @cartela, @usuario, @numero, 'ACEITA',
                 'NUMERO_JA_SORTEADO', @bola, @sequencia, @chave, @criada)
            """, conexao);
        comando.Parameters.AddWithValue("id", Guid.NewGuid());
        comando.Parameters.AddWithValue("rodada", rodadaCartela);
        comando.Parameters.AddWithValue("cartela", cartela.Id);
        comando.Parameters.AddWithValue("usuario", jogadorSub);
        comando.Parameters.AddWithValue("numero", checked((short)numero));
        comando.Parameters.AddWithValue("bola", bolaOutraRodada.EventoId);
        comando.Parameters.AddWithValue("sequencia", checked((short)bolaOutraRodada.Sequencia));
        comando.Parameters.AddWithValue("chave", "bola-de-outra-rodada-chave");
        comando.Parameters.AddWithValue("criada", agora.AddSeconds(4));

        var erro = await Assert.ThrowsAsync<PostgresException>(
            () => comando.ExecuteNonQueryAsync());
        Assert.Equal("23503", erro.SqlState);
    }


    [Fact]
    public async Task ApuracaoPersisteTodosOsGanhadoresSimultaneosNaMesmaBola()
    {
        var agora = DateTimeOffset.UtcNow;
        var rodadaId = await _rodadas.CriarAsync("oidc|operador", agora, CancellationToken.None);
        const string jogadorUm = "oidc|ganhador-um";
        const string jogadorDois = "oidc|ganhador-dois";
        await _participacoes.AssociarAsync(
            rodadaId, jogadorUm, "oidc|operador", agora, CancellationToken.None);
        await _participacoes.AssociarAsync(
            rodadaId, jogadorDois, "oidc|operador", agora, CancellationToken.None);

        await _jogadores.SalvarPerfilAsync(jogadorUm, "Jogador Um", agora, CancellationToken.None);
        await _jogadores.SalvarPerfilAsync(jogadorDois, "Jogador Dois", agora, CancellationToken.None);

        var matriz = GeradorCartela15.GerarCartela90();
        var cartelaUm = CartelaDistribuida.Criar(
            Guid.NewGuid(), rodadaId, jogadorUm, 1, matriz, agora);
        var cartelaDois = CartelaDistribuida.Criar(
            Guid.NewGuid(), rodadaId, jogadorDois, 1, matriz, agora);
        await _cartelas.DistribuirAsync(cartelaUm, CancellationToken.None);
        await _cartelas.DistribuirAsync(cartelaDois, CancellationToken.None);

        await _rodadas.TransicionarAsync(
            rodadaId, NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Pronta,
            "Preparada.", "oidc|operador", false, agora.AddSeconds(1), CancellationToken.None);
        await _rodadas.TransicionarAsync(
            rodadaId, NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Aberta,
            "Aberta.", "oidc|operador", false, agora.AddSeconds(2), CancellationToken.None);

        EventoBolaSorteada? ultimaBola = null;
        var numerosLinha = matriz.Compacta3x5.ObterGrupo(0);
        for (var indice = 0; indice < numerosLinha.Count; indice++)
        {
            var chave = $"apuracao-{indice}";
            ultimaBola = await _repositorio.PersistirProximaBolaAsync(
                rodadaId, numerosLinha[indice], chave,
                agora.AddSeconds(3 + indice), CancellationToken.None);
        }

        await using var conexao = await _fonteDados.OpenConnectionAsync();
        await using (var comando = new NpgsqlCommand(
            """
            SELECT COUNT(*)
              FROM ganhadores
             WHERE rodada_id = @rodada_id
               AND etapa_codigo = 'UMA_LINHA'
            """, conexao))
        {
            comando.Parameters.AddWithValue("rodada_id", rodadaId);
            Assert.Equal(2, Convert.ToInt32(await comando.ExecuteScalarAsync()));
        }

        await using (var comando = new NpgsqlCommand(
            """
            SELECT estado, sequencia_bola
              FROM etapas_premiacao_rodada
             WHERE rodada_id = @rodada_id
               AND etapa_codigo = 'UMA_LINHA'
            """, conexao))
        {
            comando.Parameters.AddWithValue("rodada_id", rodadaId);
            await using var leitor = await comando.ExecuteReaderAsync();
            Assert.True(await leitor.ReadAsync());
            Assert.Equal("ENCERRADA", leitor.GetString(0));
            Assert.Equal((short)5, leitor.GetInt16(1));
        }

        await using (var comando = new NpgsqlCommand(
            """
            SELECT
                (SELECT criada_em_utc FROM outbox_mensagens
                  WHERE agregado_id = @rodada_id AND tipo_evento = 'BOLA_SORTEADA'
                  ORDER BY criada_em_utc DESC LIMIT 1),
                (SELECT criada_em_utc FROM outbox_mensagens
                  WHERE agregado_id = @rodada_id AND tipo_evento = 'ETAPA_PREMIACAO_CONCLUIDA'
                  ORDER BY criada_em_utc LIMIT 1)
            """, conexao))
        {
            comando.Parameters.AddWithValue("rodada_id", rodadaId);
            await using var leitor = await comando.ExecuteReaderAsync();
            Assert.True(await leitor.ReadAsync());
            var criadaBola = leitor.GetFieldValue<DateTimeOffset>(0);
            var criadaEtapa = leitor.GetFieldValue<DateTimeOffset>(1);
            Assert.True(criadaEtapa > criadaBola);
        }

        var resumo = await _apuracao.ObterResumoAsync(rodadaId, CancellationToken.None);
        var etapaLinha = Assert.Single(resumo, etapa => etapa.Codigo == "UMA_LINHA");
        Assert.Equal("ENCERRADA", etapaLinha.Estado);
        Assert.Equal(2, etapaLinha.Ganhadores.Count);
        Assert.Equal(
            new[] { "Jogador Dois", "Jogador Um" },
            etapaLinha.Ganhadores.Select(ganhador => ganhador.NomeExibicao).Order().ToArray());

        var eventoFinal = ultimaBola ?? throw new InvalidOperationException("A sequência não produziu a última bola esperada.");
        var replay = await _repositorio.PersistirProximaBolaAsync(
            rodadaId, 90, "apuracao-4", agora.AddMinutes(1), CancellationToken.None);
        Assert.Equal(eventoFinal.EventoId, replay.EventoId);
    }


    [Fact]
    public async Task ApuracaoTradicionalConcluiUmaLinhaDuasLinhasECartelaCheiaEmSequencia()
    {
        var agora = DateTimeOffset.UtcNow;
        var rodadaId = await _rodadas.CriarAsync("oidc|operador", agora, CancellationToken.None);
        const string jogadorSub = "oidc|jogador-etapas";
        await _participacoes.AssociarAsync(
            rodadaId, jogadorSub, "oidc|operador", agora, CancellationToken.None);

        await _participacoes.AssociarAsync(
            rodadaId, "oidc|etapas-jogador-2", "oidc|operador", agora.AddMilliseconds(10), CancellationToken.None);
        var matriz = GeradorCartela15.GerarCartela90();
        var cartela = CartelaDistribuida.Criar(
            Guid.NewGuid(), rodadaId, jogadorSub, 1, matriz, agora);
        await _cartelas.DistribuirAsync(cartela, CancellationToken.None);
        await _rodadas.ConfigurarPremiacaoAsync(
            rodadaId, new ConfiguracaoPremiacaoRodada(duplaLinhaHabilitada: true),
            "oidc|operador", agora.AddMilliseconds(1), CancellationToken.None);

        await _rodadas.TransicionarAsync(
            rodadaId, NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Pronta,
            "Preparada.", "oidc|operador", false, agora.AddSeconds(1), CancellationToken.None);
        await _rodadas.TransicionarAsync(
            rodadaId, NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Aberta,
            "Aberta.", "oidc|operador", false, agora.AddSeconds(2), CancellationToken.None);

        var sequencia = 0;
        for (var linha = 0; linha < 3; linha++)
        {
            foreach (var numero in matriz.Compacta3x5.ObterGrupo(linha))
            {
                await _repositorio.PersistirProximaBolaAsync(
                    rodadaId, numero, $"etapas-{sequencia}",
                    agora.AddSeconds(3 + sequencia), CancellationToken.None);
                sequencia++;
            }
        }

        await using var conexao = await _fonteDados.OpenConnectionAsync();
        await using var comando = new NpgsqlCommand(
            """
            SELECT etapa_codigo, estado, sequencia_bola
              FROM etapas_premiacao_rodada
             WHERE rodada_id = @rodada_id
             ORDER BY ordem
            """, conexao);
        comando.Parameters.AddWithValue("rodada_id", rodadaId);

        var resultados = new List<(string Codigo, string Estado, short Sequencia)>();
        await using (var leitor = await comando.ExecuteReaderAsync())
        {
            while (await leitor.ReadAsync())
                resultados.Add((leitor.GetString(0), leitor.GetString(1), leitor.GetInt16(2)));
        }

        Assert.Equal(3, resultados.Count);
        Assert.Equal(("UMA_LINHA", "ENCERRADA", (short)5), resultados[0]);
        Assert.Equal(("DUAS_LINHAS", "ENCERRADA", (short)10), resultados[1]);
        Assert.Equal(("CARTELA_CHEIA", "ENCERRADA", (short)15), resultados[2]);

        await using var comandoContagem = new NpgsqlCommand(
            """
            SELECT etapa_codigo, COUNT(*)
              FROM ganhadores
             WHERE rodada_id = @rodada_id
             GROUP BY etapa_codigo
            """, conexao);
        comandoContagem.Parameters.AddWithValue("rodada_id", rodadaId);
        var contagens = new Dictionary<string, int>();
        await using (var leitor = await comandoContagem.ExecuteReaderAsync())
        {
            while (await leitor.ReadAsync())
                contagens[leitor.GetString(0)] = Convert.ToInt32(leitor.GetInt64(1));
        }

        Assert.Equal(1, contagens["UMA_LINHA"]);
        Assert.Equal(1, contagens["DUAS_LINHAS"]);
        Assert.Equal(1, contagens["CARTELA_CHEIA"]);
    }


    [Fact]
    public async Task CargaConcorrenteDeApuracaoMarcacoesEReivindicacoesPreservaTodosOsGanhadores()
    {
        const int quantidadeJogadores = 20;
        var agora = DateTimeOffset.UtcNow;
        var rodadaId = await _rodadas.CriarAsync("oidc|operador-aud16", agora, CancellationToken.None);
        var matriz = GeradorCartela15.GerarCartela90();
        var cartelas = new List<(string UsuarioSub, CartelaDistribuida Cartela)>();

        for (var indice = 0; indice < quantidadeJogadores; indice++)
        {
            var usuarioSub = $"oidc|aud16-jogador-{indice:D2}";
            await _participacoes.AssociarAsync(
                rodadaId, usuarioSub, "oidc|operador-aud16",
                agora.AddMilliseconds(indice), CancellationToken.None);
            await _jogadores.SalvarPerfilAsync(
                usuarioSub, $"Jogador AUD16 {indice:D2}", agora, CancellationToken.None);
            var cartela = CartelaDistribuida.Criar(
                Guid.NewGuid(), rodadaId, usuarioSub, 1, matriz, agora);
            await _cartelas.DistribuirAsync(cartela, CancellationToken.None);
            cartelas.Add((usuarioSub, cartela));
        }

        await _rodadas.TransicionarAsync(
            rodadaId, NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Pronta,
            "Preparada para ensaio concorrente.", "oidc|operador-aud16", false,
            agora.AddSeconds(1), CancellationToken.None);
        await _rodadas.TransicionarAsync(
            rodadaId, NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Aberta,
            "Aberta para ensaio concorrente.", "oidc|operador-aud16", false,
            agora.AddSeconds(2), CancellationToken.None);

        var primeiraLinha = matriz.Compacta3x5.ObterGrupo(0);
        for (var indice = 0; indice < primeiraLinha.Count; indice++)
        {
            await _repositorio.PersistirProximaBolaAsync(
                rodadaId, primeiraLinha[indice], $"aud16-bola-{indice}",
                agora.AddSeconds(3 + indice), CancellationToken.None);
        }

        var marcacoes = await Task.WhenAll(cartelas.Select((item, indice) =>
            _marcacoesManuais.SolicitarAsync(
                rodadaId, item.Cartela.Id, item.UsuarioSub, primeiraLinha[0],
                $"aud16-marcacao-{indice:D2}", agora.AddMinutes(1), CancellationToken.None)));

        Assert.Equal(quantidadeJogadores, marcacoes.Length);
        Assert.All(marcacoes, marcacao => Assert.Equal("ACEITA", marcacao.Resultado));
        Assert.Equal(quantidadeJogadores, marcacoes.Select(x => x.Id).Distinct().Count());

        var reivindicacoes = await Task.WhenAll(cartelas.Select((item, indice) =>
            _reivindicacoes.SolicitarAsync(
                rodadaId, item.Cartela.Id, item.UsuarioSub, "UMA_LINHA",
                $"aud16-reivindicacao-{indice:D2}", agora.AddMinutes(2), CancellationToken.None)));

        Assert.Equal(quantidadeJogadores, reivindicacoes.Length);
        Assert.All(reivindicacoes, reivindicacao =>
        {
            Assert.Equal("CONFIRMADA", reivindicacao.Resultado);
            Assert.Equal((short?)5, reivindicacao.SequenciaBola);
        });
        Assert.Equal(quantidadeJogadores, reivindicacoes.Select(x => x.Id).Distinct().Count());

        await using var conexao = await _fonteDados.OpenConnectionAsync();
        await using var comando = new NpgsqlCommand(
            """
            SELECT
                (SELECT COUNT(*) FROM ganhadores
                  WHERE rodada_id = @rodada AND etapa_codigo = 'UMA_LINHA'),
                (SELECT COUNT(*) FROM solicitacoes_marcacao_manual
                  WHERE rodada_id = @rodada AND resultado = 'ACEITA'),
                (SELECT COUNT(*) FROM reivindicacoes_ganhador
                  WHERE rodada_id = @rodada AND resultado = 'CONFIRMADA')
            """, conexao);
        comando.Parameters.AddWithValue("rodada", rodadaId);
        await using var leitor = await comando.ExecuteReaderAsync();
        Assert.True(await leitor.ReadAsync());
        Assert.Equal((long)quantidadeJogadores, leitor.GetInt64(0));
        Assert.Equal((long)quantidadeJogadores, leitor.GetInt64(1));
        Assert.Equal((long)quantidadeJogadores, leitor.GetInt64(2));

        var resumo = await _apuracao.ObterResumoAsync(rodadaId, CancellationToken.None);
        var etapa = Assert.Single(resumo, item => item.Codigo == "UMA_LINHA");
        Assert.Equal(quantidadeJogadores, etapa.Ganhadores.Count);
    }


    [Fact]
    public async Task ParticipanteRevogadoNaoConsultaCartelaNemRecebePremiacao()
    {
        var agora = DateTimeOffset.UtcNow;
        var rodadaId = await _rodadas.CriarAsync("oidc|operador", agora, CancellationToken.None);
        const string jogadorAtivo = "oidc|jogador-ativo-premio";
        const string jogadorRevogado = "oidc|jogador-revogado-premio";
        await _participacoes.AssociarAsync(
            rodadaId, jogadorAtivo, "oidc|operador", agora, CancellationToken.None);
        await _participacoes.AssociarAsync(
            rodadaId, jogadorRevogado, "oidc|operador", agora, CancellationToken.None);

        await _participacoes.AssociarAsync(
            rodadaId, "oidc|jogador-ativo-premio-2", "oidc|operador", agora.AddMilliseconds(10), CancellationToken.None);
        var matriz = GeradorCartela15.GerarCartela90();
        await _cartelas.DistribuirAsync(
            CartelaDistribuida.Criar(Guid.NewGuid(), rodadaId, jogadorAtivo, 1, matriz, agora),
            CancellationToken.None);
        await _cartelas.DistribuirAsync(
            CartelaDistribuida.Criar(Guid.NewGuid(), rodadaId, jogadorRevogado, 1, matriz, agora),
            CancellationToken.None);
        await _participacoes.RevogarAsync(
            rodadaId, jogadorRevogado, "oidc|operador", agora.AddSeconds(1), CancellationToken.None);

        await _rodadas.TransicionarAsync(
            rodadaId, NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Pronta,
            "Preparada.", "oidc|operador", false, agora.AddSeconds(2), CancellationToken.None);
        await _rodadas.TransicionarAsync(
            rodadaId, NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Aberta,
            "Aberta.", "oidc|operador", false, agora.AddSeconds(3), CancellationToken.None);

        var sequencia = 0;
        foreach (var numero in matriz.Compacta3x5.ObterGrupo(0))
        {
            await _repositorio.PersistirProximaBolaAsync(
                rodadaId, numero, $"revogacao-{sequencia}",
                agora.AddSeconds(4 + sequencia), CancellationToken.None);
            sequencia++;
        }

        var visaoAtivo = await _cartelas.ListarDoUsuarioComMarcacoesAsync(
            rodadaId, jogadorAtivo, CancellationToken.None);
        var visaoRevogado = await _cartelas.ListarDoUsuarioComMarcacoesAsync(
            rodadaId, jogadorRevogado, CancellationToken.None);
        Assert.Single(visaoAtivo);
        Assert.Empty(visaoRevogado);

        await using var conexao = await _fonteDados.OpenConnectionAsync();
        await using var comando = new NpgsqlCommand(
            """
            SELECT usuario_sub
              FROM ganhadores
             WHERE rodada_id = @rodada_id
               AND etapa_codigo = 'UMA_LINHA'
            """, conexao);
        comando.Parameters.AddWithValue("rodada_id", rodadaId);
        var ganhadores = new List<string>();
        await using var leitor = await comando.ExecuteReaderAsync();
        while (await leitor.ReadAsync())
            ganhadores.Add(leitor.GetString(0));

        Assert.Equal(new[] { jogadorAtivo }, ganhadores);
    }


    [Fact]
    public async Task OrdemDeCartelaDuplicadaParaMesmoJogadorEhRejeitada()
    {
        var rodadaId = await CriarRodadaAsync("RASCUNHO");
        const string jogadorSub = "oidc|jogador-ordem-duplicada";
        await _participacoes.AssociarAsync(
            rodadaId, jogadorSub, "oidc|operador",
            DateTimeOffset.UtcNow, CancellationToken.None);

        var primeira = CartelaDistribuida.Criar(
            Guid.NewGuid(), rodadaId, jogadorSub, 1,
            GeradorCartela15.GerarCartela90(), DateTimeOffset.UtcNow);
        var segunda = CartelaDistribuida.Criar(
            Guid.NewGuid(), rodadaId, jogadorSub, 1,
            GeradorCartela15.GerarCartela90(), DateTimeOffset.UtcNow);

        await _cartelas.DistribuirAsync(primeira, CancellationToken.None);
        await Assert.ThrowsAsync<PostgresException>(() =>
            _cartelas.DistribuirAsync(segunda, CancellationToken.None));

        var cartelas = await _cartelas.ListarDoUsuarioAsync(
            rodadaId, jogadorSub, CancellationToken.None);
        Assert.Single(cartelas);
    }


    [Fact]
    public async Task SalasPublicasEPrivadasRespeitamVisibilidadeERecebemRodadas()
    {
        var agora = DateTimeOffset.UtcNow;
        var publica = await _salas.CriarAsync(
            "Sala Aberta", "Sala para jogadores", "PUBLICA", 50,
            "oidc|operador", agora, CancellationToken.None);
        var privada = await _salas.CriarAsync(
            "Sala Reservada", null, "PRIVADA", 20,
            "oidc|operador", agora, CancellationToken.None);

        var visiveisAoJogador = await _salas.ListarAsync(
            incluirPrivadas: false, incluirInativas: false, CancellationToken.None);
        Assert.Contains(visiveisAoJogador, sala => sala.Id == publica.Id);
        Assert.DoesNotContain(visiveisAoJogador, sala => sala.Id == privada.Id);

        var visiveisAoOperador = await _salas.ListarAsync(
            incluirPrivadas: true, incluirInativas: false, CancellationToken.None);
        Assert.Contains(visiveisAoOperador, sala => sala.Id == publica.Id);
        Assert.Contains(visiveisAoOperador, sala => sala.Id == privada.Id);

        var rodadaPublica = await _rodadas.CriarNaSalaAsync(
            publica.Id, "oidc|operador", agora.AddSeconds(1), CancellationToken.None);
        var rodadaPrivada = await _rodadas.CriarNaSalaAsync(
            privada.Id, "oidc|operador", agora.AddSeconds(2), CancellationToken.None);

        var rodadasPublicas = await _salas.ListarRodadasAsync(
            publica.Id, incluirPrivadas: false, CancellationToken.None);
        var rodadasPrivadasParaJogador = await _salas.ListarRodadasAsync(
            privada.Id, incluirPrivadas: false, CancellationToken.None);
        var rodadasPrivadasParaOperador = await _salas.ListarRodadasAsync(
            privada.Id, incluirPrivadas: true, CancellationToken.None);

        Assert.Contains(rodadasPublicas, rodada => rodada.Id == rodadaPublica);
        Assert.Empty(rodadasPrivadasParaJogador);
        Assert.Contains(rodadasPrivadasParaOperador, rodada => rodada.Id == rodadaPrivada);
    }


    [Fact]
    public async Task SalaNaoPodeSerInativadaEnquantoPossuirRodadaEmAndamento()
    {
        var agora = DateTimeOffset.UtcNow;
        var sala = await _salas.CriarAsync(
            "Sala em uso", null, "PUBLICA", 30,
            "oidc|operador", agora, CancellationToken.None);
        await _rodadas.CriarNaSalaAsync(
            sala.Id, "oidc|operador", agora.AddSeconds(1), CancellationToken.None);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _salas.AlterarEstadoAsync(
                sala.Id, "INATIVA", "oidc|operador", agora.AddSeconds(2), CancellationToken.None));

        await using var conexao = await _fonteDados.OpenConnectionAsync();
        await using var comando = new NpgsqlCommand(
            "SELECT COUNT(*) FROM eventos_sala WHERE sala_id = @sala",
            conexao);
        comando.Parameters.AddWithValue("sala", sala.Id);
        Assert.Equal(0L, Convert.ToInt64(await comando.ExecuteScalarAsync()));
    }

    [Fact]
    public async Task SalaPodeSerInativadaDepoisQueRodadaForCancelada()
    {
        var agora = DateTimeOffset.UtcNow;
        var sala = await _salas.CriarAsync(
            "Sala encerrada", null, "PUBLICA", 30,
            "oidc|operador", agora, CancellationToken.None);
        var rodadaId = await _rodadas.CriarNaSalaAsync(
            sala.Id, "oidc|operador", agora.AddSeconds(1), CancellationToken.None);
        await _rodadas.TransicionarAsync(
            rodadaId, NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Pronta,
            "Preparada.", "oidc|operador", false,
            agora.AddSeconds(2), CancellationToken.None);
        await _rodadas.TransicionarAsync(
            rodadaId, NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Cancelada,
            "Cancelamento autorizado.", "oidc|operador", true,
            agora.AddSeconds(3), CancellationToken.None);

        var atualizada = await _salas.AlterarEstadoAsync(
            sala.Id, "INATIVA", "oidc|operador", agora.AddSeconds(3), CancellationToken.None);
        Assert.Equal("INATIVA", atualizada.Estado);

        await using (var conexao = await _fonteDados.OpenConnectionAsync())
        await using (var comando = new NpgsqlCommand(
            """
            SELECT estado_anterior, estado_novo, ator_sub
              FROM eventos_sala
             WHERE sala_id = @sala
            """, conexao))
        {
            comando.Parameters.AddWithValue("sala", sala.Id);
            await using var leitor = await comando.ExecuteReaderAsync();
            Assert.True(await leitor.ReadAsync());
            Assert.Equal("ATIVA", leitor.GetString(0));
            Assert.Equal("INATIVA", leitor.GetString(1));
            Assert.Equal("oidc|operador", leitor.GetString(2));
            Assert.False(await leitor.ReadAsync());
        }

        var eventosAuditoria = await _salas.ListarAuditoriaAsync(
            sala.Id, 200, CancellationToken.None);
        var eventoAuditoria = Assert.Single(eventosAuditoria);
        Assert.Equal("oidc|operador", eventoAuditoria.AtorSub);
        Assert.Equal("ATIVA", eventoAuditoria.EstadoAnterior);
        Assert.Equal("INATIVA", eventoAuditoria.EstadoNovo);

        await _salas.AlterarEstadoAsync(
            sala.Id, "INATIVA", "oidc|operador",
            agora.AddSeconds(4), CancellationToken.None);
        Assert.Single(await _salas.ListarAuditoriaAsync(
            sala.Id, 200, CancellationToken.None));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _rodadas.CriarNaSalaAsync(
                sala.Id, "oidc|operador", agora.AddSeconds(4), CancellationToken.None));
    }


    [Fact]
    public async Task AssociacaoRespeitaCapacidadeMaximaDaSala()
    {
        var agora = DateTimeOffset.UtcNow;
        var sala = await _salas.CriarAsync(
            "Sala pequena", null, "PUBLICA", 1,
            "oidc|operador", agora, CancellationToken.None);
        var rodadaId = await _rodadas.CriarNaSalaAsync(
            sala.Id, "oidc|operador", agora.AddSeconds(1), CancellationToken.None);
        var outraRodadaId = await _rodadas.CriarNaSalaAsync(
            sala.Id, "oidc|operador", agora.AddSeconds(2), CancellationToken.None);

        await _participacoes.AssociarAsync(
            rodadaId, "oidc|primeiro-jogador", "oidc|operador",
            agora.AddSeconds(3), CancellationToken.None);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _participacoes.AssociarAsync(
                outraRodadaId, "oidc|segundo-jogador", "oidc|operador",
                agora.AddSeconds(4), CancellationToken.None));
    }


    [Fact]
    public async Task EntradaVoluntariaExigeSalaPublicaEAntecedeAbertura()
    {
        var agora = DateTimeOffset.UtcNow;
        var salaPublica = await _salas.CriarAsync(
            "Sala de entrada", null, "PUBLICA", 5,
            "oidc|operador", agora, CancellationToken.None);
        var salaPrivada = await _salas.CriarAsync(
            "Sala fechada", null, "PRIVADA", 5,
            "oidc|operador", agora, CancellationToken.None);
        var rodadaPublica = await _rodadas.CriarNaSalaAsync(
            salaPublica.Id, "oidc|operador", agora.AddSeconds(1), CancellationToken.None);
        var rodadaPrivada = await _rodadas.CriarNaSalaAsync(
            salaPrivada.Id, "oidc|operador", agora.AddSeconds(2), CancellationToken.None);

        await _participacoes.AssociarAsync(
            rodadaPublica, "oidc|jogador-publico", "oidc|jogador-publico",
            agora.AddSeconds(3), CancellationToken.None, exigirSalaPublica: true);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _participacoes.AssociarAsync(
                rodadaPrivada, "oidc|jogador-privado", "oidc|jogador-privado",
                agora.AddSeconds(4), CancellationToken.None, exigirSalaPublica: true));

        await _rodadas.TransicionarAsync(
            rodadaPublica, NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Pronta,
            "Preparada.", "oidc|operador", false, agora.AddSeconds(5), CancellationToken.None);
        await _rodadas.TransicionarAsync(
            rodadaPublica, NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Aberta,
            "Aberta.", "oidc|operador", false, agora.AddSeconds(6), CancellationToken.None);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _participacoes.AssociarAsync(
                rodadaPublica, "oidc|novo-jogador", "oidc|novo-jogador",
                agora.AddSeconds(7), CancellationToken.None, exigirSalaPublica: true));
    }


    [Fact]
    public async Task MarcacaoManualAceitaSomenteNumeroDaCartelaJaSorteadoEIdempotente()
    {
        var agora = DateTimeOffset.UtcNow;
        var rodadaId = await _rodadas.CriarAsync("oidc|operador", agora, CancellationToken.None);
        const string jogadorSub = "oidc|jogador-marcacao-manual";
        await _participacoes.AssociarAsync(
            rodadaId, jogadorSub, "oidc|operador", agora, CancellationToken.None);

        await _participacoes.AssociarAsync(
            rodadaId, "oidc|marcacao-manual-jogador-2", "oidc|operador", agora.AddMilliseconds(10), CancellationToken.None);
        var cartela = CartelaDistribuida.Criar(
            Guid.NewGuid(), rodadaId, jogadorSub, 1,
            GeradorCartela15.GerarCartela90(), agora);
        await _cartelas.DistribuirAsync(cartela, CancellationToken.None);
        await _rodadas.TransicionarAsync(
            rodadaId, NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Pronta,
            "Preparada.", "oidc|operador", false, agora.AddSeconds(1), CancellationToken.None);
        await _rodadas.TransicionarAsync(
            rodadaId, NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Aberta,
            "Aberta.", "oidc|operador", false, agora.AddSeconds(2), CancellationToken.None);

        var numeroSorteado = cartela.Cartela.Numeros[0];
        await _repositorio.PersistirProximaBolaAsync(
            rodadaId, numeroSorteado, "marcacao-bola-1",
            agora.AddSeconds(3), CancellationToken.None);

        var aceita = await _marcacoesManuais.SolicitarAsync(
            rodadaId, cartela.Id, jogadorSub, numeroSorteado,
            "marcacao-chave-1", agora.AddSeconds(4), CancellationToken.None);
        Assert.Equal("ACEITA", aceita.Resultado);
        Assert.Equal("NUMERO_JA_SORTEADO", aceita.Motivo);
        Assert.NotNull(aceita.BolaId);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            _marcacoesManuais.SolicitarAsync(
                rodadaId, cartela.Id, "oidc|outro-jogador", numeroSorteado,
                "marcacao-intruso", agora.AddSeconds(4), CancellationToken.None));

        var repetida = await _marcacoesManuais.SolicitarAsync(
            rodadaId, cartela.Id, jogadorSub, 90,
            "marcacao-chave-1", agora.AddSeconds(5), CancellationToken.None);
        Assert.Equal(aceita.Id, repetida.Id);
        Assert.Equal(aceita.Numero, repetida.Numero);

        var numeroAindaNaoSorteado = cartela.Cartela.Numeros.First(numero => numero != numeroSorteado);
        var rejeitadaPorNaoSorteio = await _marcacoesManuais.SolicitarAsync(
            rodadaId, cartela.Id, jogadorSub, numeroAindaNaoSorteado,
            "marcacao-chave-2", agora.AddSeconds(6), CancellationToken.None);
        Assert.Equal("REJEITADA", rejeitadaPorNaoSorteio.Resultado);
        Assert.Equal("NUMERO_AINDA_NAO_SORTEADO", rejeitadaPorNaoSorteio.Motivo);

        var numeroForaDaCartela = Enumerable.Range(1, 90)
            .First(numero => !cartela.Cartela.Numeros.Contains(numero));
        await _repositorio.PersistirProximaBolaAsync(
            rodadaId, numeroForaDaCartela, "marcacao-bola-2",
            agora.AddSeconds(7), CancellationToken.None);
        var rejeitadaFora = await _marcacoesManuais.SolicitarAsync(
            rodadaId, cartela.Id, jogadorSub, numeroForaDaCartela,
            "marcacao-chave-3", agora.AddSeconds(8), CancellationToken.None);
        Assert.Equal("REJEITADA", rejeitadaFora.Resultado);
        Assert.Equal("NUMERO_FORA_CARTELA", rejeitadaFora.Motivo);

        var auditoria = await _marcacoesManuais.ListarAuditoriaAsync(
            rodadaId, 100, CancellationToken.None);
        Assert.Equal(3, auditoria.Count);
        Assert.Contains(auditoria, registro => registro.Resultado == "ACEITA");
        Assert.Equal(2, auditoria.Count(registro => registro.Resultado == "REJEITADA"));
    }


    [Fact]
    public async Task PainelPublicoExibeSomenteDadosDeSalaPublica()
    {
        var agora = DateTimeOffset.UtcNow;
        var salaPublica = await _salas.CriarAsync(
            "Painel aberto", null, "PUBLICA", 20,
            "oidc|operador", agora, CancellationToken.None);
        var salaPrivada = await _salas.CriarAsync(
            "Painel reservado", null, "PRIVADA", 20,
            "oidc|operador", agora, CancellationToken.None);
        var rodadaPublica = await _rodadas.CriarNaSalaAsync(
            salaPublica.Id, "oidc|operador", agora.AddSeconds(1), CancellationToken.None);
        var rodadaPrivada = await _rodadas.CriarNaSalaAsync(
            salaPrivada.Id, "oidc|operador", agora.AddSeconds(2), CancellationToken.None);

        var jogadorSub = "oidc|jogador-painel-publico";
        await _participacoes.AssociarAsync(
            rodadaPublica, jogadorSub, "oidc|operador", agora.AddSeconds(3), CancellationToken.None);
        await _participacoes.AssociarAsync(
            rodadaPublica, "oidc|jogador-painel-publico-2", "oidc|operador", agora.AddMilliseconds(10), CancellationToken.None);
        var cartela = CartelaDistribuida.Criar(
            Guid.NewGuid(), rodadaPublica, jogadorSub, 1,
            GeradorCartela15.GerarCartela90(), agora.AddSeconds(4));
        await _cartelas.DistribuirAsync(cartela, CancellationToken.None);
        await _rodadas.TransicionarAsync(
            rodadaPublica, NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Pronta,
            "Preparada.", "oidc|operador", false, agora.AddSeconds(5), CancellationToken.None);
        await _rodadas.TransicionarAsync(
            rodadaPublica, NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Aberta,
            "Aberta.", "oidc|operador", false, agora.AddSeconds(6), CancellationToken.None);
        await _repositorio.PersistirProximaBolaAsync(
            rodadaPublica, cartela.Cartela.Numeros[0], "painel-publico-bola",
            agora.AddSeconds(7), CancellationToken.None);

        var painel = await _painelPublico.ObterAsync(rodadaPublica, CancellationToken.None);
        Assert.Equal(salaPublica.Nome, painel.NomeSala);
        Assert.Equal("SORTEANDO", painel.EstadoRodada);
        Assert.Single(painel.Bolas);
        Assert.Equal(2, painel.Etapas.Count);
        Assert.Null(painel.Acumulado);
        Assert.DoesNotContain(jogadorSub, System.Text.Json.JsonSerializer.Serialize(painel));

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            _painelPublico.ObterAsync(rodadaPrivada, CancellationToken.None));
    }


    [Fact]
    public async Task CapacidadeDaSalaPermaneceIntegraSobAssociacoesConcorrentesEmRodadasDiferentes()
    {
        var agora = DateTimeOffset.UtcNow;
        var sala = await _salas.CriarAsync(
            "Sala concorrente", null, "PUBLICA", 5,
            "oidc|operador", agora, CancellationToken.None);

        var rodadas = new List<Guid>();
        for (var indice = 0; indice < 10; indice++)
        {
            rodadas.Add(await _rodadas.CriarNaSalaAsync(
                sala.Id, "oidc|operador", agora.AddMilliseconds(indice + 1), CancellationToken.None));
        }

        var tarefas = rodadas.Select(async rodadaId =>
        {
            try
            {
                await _participacoes.AssociarAsync(
                    rodadaId, $"oidc|concorrente-{Guid.NewGuid():N}",
                    "oidc|operador", agora.AddSeconds(1), CancellationToken.None);
                return true;
            }
            catch (InvalidOperationException)
            {
                return false;
            }
        });

        var resultados = await Task.WhenAll(tarefas);
        Assert.Equal(5, resultados.Count(resultado => resultado));
        Assert.Equal(5, resultados.Count(resultado => !resultado));
    }


    [Fact]
    public async Task ReivindicacaoManualConfirmaSomenteGanhadorJaValidadoPeloMotor()
    {
        var agora = DateTimeOffset.UtcNow;
        var rodadaId = await _rodadas.CriarAsync("oidc|operador", agora, CancellationToken.None);
        const string jogadorSub = "oidc|jogador-reivindicacao";
        await _participacoes.AssociarAsync(
            rodadaId, jogadorSub, "oidc|operador", agora, CancellationToken.None);
        await _participacoes.AssociarAsync(
            rodadaId, "oidc|reivindicacao-jogador-2", "oidc|operador", agora.AddMilliseconds(10), CancellationToken.None);
        var cartela = CartelaDistribuida.Criar(
            Guid.NewGuid(), rodadaId, jogadorSub, 1,
            GeradorCartela15.GerarCartela90(), agora);
        await _cartelas.DistribuirAsync(cartela, CancellationToken.None);
        await _rodadas.TransicionarAsync(
            rodadaId, NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Pronta,
            "Preparada.", "oidc|operador", false, agora.AddSeconds(1), CancellationToken.None);
        await _rodadas.TransicionarAsync(
            rodadaId, NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Aberta,
            "Aberta.", "oidc|operador", false, agora.AddSeconds(2), CancellationToken.None);

        var primeiraLinha = cartela.Matriz.Matriz3x9[0]
            .Where(numero => numero.HasValue)
            .Select(numero => numero!.Value)
            .ToArray();
        for (var indice = 0; indice < primeiraLinha.Length; indice++)
        {
            await _repositorio.PersistirProximaBolaAsync(
                rodadaId, primeiraLinha[indice], $"reivindicacao-bola-{indice}",
                agora.AddSeconds(indice + 3), CancellationToken.None);
        }

        var confirmada = await _reivindicacoes.SolicitarAsync(
            rodadaId, cartela.Id, jogadorSub, "UMA_LINHA",
            "reivindicacao-chave-1", agora.AddSeconds(10), CancellationToken.None);
        Assert.Equal("CONFIRMADA", confirmada.Resultado);
        Assert.Equal("GANHADOR_VALIDADO_AUTOMATICAMENTE", confirmada.Motivo);
        Assert.Equal((short?)5, confirmada.SequenciaBola);

        var repetida = await _reivindicacoes.SolicitarAsync(
            rodadaId, cartela.Id, jogadorSub, "DUAS_LINHAS",
            "reivindicacao-chave-1", agora.AddSeconds(11), CancellationToken.None);
        Assert.Equal(confirmada.Id, repetida.Id);
        Assert.Equal("UMA_LINHA", repetida.EtapaCodigo);

        var rejeitada = await _reivindicacoes.SolicitarAsync(
            rodadaId, cartela.Id, jogadorSub, "DUAS_LINHAS",
            "reivindicacao-chave-2", agora.AddSeconds(12), CancellationToken.None);
        Assert.Equal("REJEITADA", rejeitada.Resultado);
        Assert.Equal("ETAPA_AINDA_NAO_INICIADA", rejeitada.Motivo);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            _reivindicacoes.SolicitarAsync(
                rodadaId, cartela.Id, "oidc|outro-jogador", "UMA_LINHA",
                "reivindicacao-intruso", agora.AddSeconds(13), CancellationToken.None));

        var auditoria = await _reivindicacoes.ListarAuditoriaAsync(
            rodadaId, 100, CancellationToken.None);
        Assert.Equal(2, auditoria.Count);
        Assert.Contains(auditoria, item => item.Resultado == "CONFIRMADA");
        Assert.Contains(auditoria, item => item.Resultado == "REJEITADA");
    }


    [Fact]
    public async Task ParticipanteRevogadoNaoPodeReivindicarPremiacao()
    {
        var agora = DateTimeOffset.UtcNow;
        var rodadaId = await _rodadas.CriarAsync("oidc|operador", agora, CancellationToken.None);
        const string jogadorSub = "oidc|jogador-revogado-reivindicacao";
        await _participacoes.AssociarAsync(
            rodadaId, jogadorSub, "oidc|operador", agora, CancellationToken.None);

        var cartela = CartelaDistribuida.Criar(
            Guid.NewGuid(), rodadaId, jogadorSub, 1,
            GeradorCartela15.GerarCartela90(), agora);
        await _cartelas.DistribuirAsync(cartela, CancellationToken.None);

        await _participacoes.RevogarAsync(
            rodadaId, jogadorSub, "oidc|operador", agora.AddSeconds(1), CancellationToken.None);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            _reivindicacoes.SolicitarAsync(
                rodadaId, cartela.Id, jogadorSub, "UMA_LINHA",
                "reivindicacao-participante-revogado",
                agora.AddSeconds(2), CancellationToken.None));

        var auditoria = await _reivindicacoes.ListarAuditoriaAsync(
            rodadaId, 100, CancellationToken.None);
        Assert.Empty(auditoria);
    }


    [Fact]
    public async Task CartelaCheiaConcluiRodadaAutomaticamenteNaMesmaTransacaoDaBola()
    {
        var agora = DateTimeOffset.UtcNow;
        var rodadaId = await _rodadas.CriarAsync("oidc|operador", agora, CancellationToken.None);
        const string jogadorSub = "oidc|jogador-cartela-cheia";
        await _participacoes.AssociarAsync(
            rodadaId, jogadorSub, "oidc|operador", agora, CancellationToken.None);
        await _participacoes.AssociarAsync(
            rodadaId, "oidc|cartela-cheia-jogador-2", "oidc|operador", agora.AddMilliseconds(10), CancellationToken.None);
        var cartela = CartelaDistribuida.Criar(
            Guid.NewGuid(), rodadaId, jogadorSub, 1,
            GeradorCartela15.GerarCartela90(), agora);
        await _cartelas.DistribuirAsync(cartela, CancellationToken.None);
        await _rodadas.TransicionarAsync(
            rodadaId, NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Pronta,
            "Preparada.", "oidc|operador", false, agora.AddSeconds(1), CancellationToken.None);
        await _rodadas.TransicionarAsync(
            rodadaId, NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Aberta,
            "Aberta.", "oidc|operador", false, agora.AddSeconds(2), CancellationToken.None);

        for (var indice = 0; indice < cartela.Cartela.Numeros.Count; indice++)
        {
            await _repositorio.PersistirProximaBolaAsync(
                rodadaId, cartela.Cartela.Numeros[indice],
                $"cartela-cheia-bola-{indice}",
                agora.AddSeconds(indice + 3), CancellationToken.None);
        }

        await using var conexao = await _fonteDados.OpenConnectionAsync();
        await using (var estado = new NpgsqlCommand(
            "SELECT estado FROM rodadas WHERE id = @rodada", conexao))
        {
            estado.Parameters.AddWithValue("rodada", rodadaId);
            Assert.Equal("CONCLUIDA", (string?)await estado.ExecuteScalarAsync());
        }

        await using (var eventos = new NpgsqlCommand(
            """
            SELECT COUNT(*)
              FROM eventos_rodada
             WHERE rodada_id = @rodada
               AND tipo_evento IN ('RODADA_FINALIZANDO', 'RODADA_CONCLUIDA')
            """, conexao))
        {
            eventos.Parameters.AddWithValue("rodada", rodadaId);
            Assert.Equal(2L, Convert.ToInt64(await eventos.ExecuteScalarAsync()));
        }

        await using (var ganhadores = new NpgsqlCommand(
            """
            SELECT COUNT(*)
              FROM ganhadores
             WHERE rodada_id = @rodada
               AND etapa_codigo = 'CARTELA_CHEIA'
            """, conexao))
        {
            ganhadores.Parameters.AddWithValue("rodada", rodadaId);
            Assert.Equal(1L, Convert.ToInt64(await ganhadores.ExecuteScalarAsync()));
        }

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.PersistirProximaBolaAsync(
                rodadaId, 90, "cartela-cheia-depois-do-fim",
                agora.AddMinutes(1), CancellationToken.None));
    }


    [Fact]
    public async Task NoventaBolasSemCartelaCheiaConcluemRodadaSemGanhador()
    {
        var agora = DateTimeOffset.UtcNow;
        var rodadaId = await _rodadas.CriarAsync("oidc|operador", agora, CancellationToken.None);
        await _participacoes.AssociarAsync(
            rodadaId, "oidc|sem-bingo-jogador-1", "oidc|operador", agora.AddMilliseconds(10), CancellationToken.None);
        await _participacoes.AssociarAsync(
            rodadaId, "oidc|sem-bingo-jogador-2", "oidc|operador", agora.AddMilliseconds(1), CancellationToken.None);
        await _rodadas.TransicionarAsync(
            rodadaId, NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Pronta,
            "Preparada.", "oidc|operador", false, agora.AddSeconds(1), CancellationToken.None);
        await _rodadas.TransicionarAsync(
            rodadaId, NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Aberta,
            "Aberta.", "oidc|operador", false, agora.AddSeconds(2), CancellationToken.None);

        for (var numero = 1; numero <= 90; numero++)
        {
            await _repositorio.PersistirProximaBolaAsync(
                rodadaId, numero, $"sem-ganhador-{numero}",
                agora.AddSeconds(numero + 2), CancellationToken.None);
        }

        await using var conexao = await _fonteDados.OpenConnectionAsync();
        await using (var estado = new NpgsqlCommand(
            "SELECT estado FROM rodadas WHERE id = @rodada", conexao))
        {
            estado.Parameters.AddWithValue("rodada", rodadaId);
            Assert.Equal("CONCLUIDA", (string?)await estado.ExecuteScalarAsync());
        }

        await using (var bolas = new NpgsqlCommand(
            "SELECT COUNT(*) FROM bolas_sorteadas WHERE rodada_id = @rodada", conexao))
        {
            bolas.Parameters.AddWithValue("rodada", rodadaId);
            Assert.Equal(90L, Convert.ToInt64(await bolas.ExecuteScalarAsync()));
        }

        await using (var ganhadores = new NpgsqlCommand(
            "SELECT COUNT(*) FROM ganhadores WHERE rodada_id = @rodada", conexao))
        {
            ganhadores.Parameters.AddWithValue("rodada", rodadaId);
            Assert.Equal(0L, Convert.ToInt64(await ganhadores.ExecuteScalarAsync()));
        }

        await using (var acumulado = new NpgsqlCommand(
            "SELECT resultado_codigo FROM resultados_acumulado_rodada WHERE rodada_id = @rodada",
            conexao))
        {
            acumulado.Parameters.AddWithValue("rodada", rodadaId);
            Assert.Equal("SEM_BINGO", (string?)await acumulado.ExecuteScalarAsync());
        }

        await using (var etapas = new NpgsqlCommand(
            """
            SELECT COUNT(*)
              FROM etapas_premiacao_rodada e
              JOIN bolas_sorteadas b
                ON b.rodada_id = e.rodada_id
               AND b.id = e.bola_id
             WHERE e.rodada_id = @rodada
               AND e.estado = 'ENCERRADA'
               AND e.sequencia_bola = 90
               AND b.sequencia = 90
               AND e.encerrada_em_utc IS NOT NULL
            """, conexao))
        {
            etapas.Parameters.AddWithValue("rodada", rodadaId);
            Assert.Equal(2L, Convert.ToInt64(await etapas.ExecuteScalarAsync()));
        }

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _repositorio.PersistirProximaBolaAsync(
                rodadaId, 1, "sem-ganhador-bola-91",
                agora.AddMinutes(2), CancellationToken.None));
    }


    [Theory]
    [InlineData(39, "ELEGIVEL")]
    [InlineData(40, "ELEGIVEL")]
    [InlineData(41, "PRESERVADO")]
    public async Task AcumuladoTopBolaRespeitaLimiteDeQuarentaBolas(
        int bolaAlvo,
        string resultadoEsperado)
    {
        var agora = DateTimeOffset.UtcNow;
        var rodadaId = await _rodadas.CriarAsync("oidc|operador-top-bola", agora, CancellationToken.None);
        const string jogadorPrincipal = "oidc|jogador-top-bola-principal";
        const string jogadorSecundario = "oidc|jogador-top-bola-secundario";
        await _participacoes.AssociarAsync(rodadaId, jogadorPrincipal, "oidc|operador-top-bola", agora, CancellationToken.None);
        await _participacoes.AssociarAsync(rodadaId, jogadorSecundario, "oidc|operador-top-bola", agora, CancellationToken.None);
        await _jogadores.SalvarPerfilAsync(jogadorPrincipal, "Top Bola Principal", agora, CancellationToken.None);
        await _jogadores.SalvarPerfilAsync(jogadorSecundario, "Top Bola Secundário", agora, CancellationToken.None);

        var cartelaPrincipal = GeradorCartela15.GerarCartela90();
        var cartelaSecundaria = GeradorCartela15.GerarCartela90();
        await _cartelas.DistribuirAsync(
            CartelaDistribuida.Criar(Guid.NewGuid(), rodadaId, jogadorPrincipal, 1, cartelaPrincipal, agora),
            CancellationToken.None);
        await _cartelas.DistribuirAsync(
            CartelaDistribuida.Criar(Guid.NewGuid(), rodadaId, jogadorSecundario, 1, cartelaSecundaria, agora),
            CancellationToken.None);

        await _rodadas.ConfigurarPremiacaoAsync(
            rodadaId,
            new ConfiguracaoPremiacaoRodada(),
            "oidc|operador-top-bola", agora.AddMilliseconds(1), CancellationToken.None);
        await _rodadas.TransicionarAsync(
            rodadaId, NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Pronta,
            "Preparada.", "oidc|operador-top-bola", false, agora.AddSeconds(1), CancellationToken.None);
        await _rodadas.TransicionarAsync(
            rodadaId, NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Aberta,
            "Aberta.", "oidc|operador-top-bola", false, agora.AddSeconds(2), CancellationToken.None);

        var numerosPrincipal = cartelaPrincipal.Compacta3x5.Numeros;
        var numerosSecundaria = cartelaSecundaria.Compacta3x5.Numeros.ToHashSet();
        var complementares = Enumerable.Range(1, 90)
            .Where(numero => !numerosPrincipal.Contains(numero)
                && !numerosSecundaria.Contains(numero))
            .Take(bolaAlvo - 15)
            .ToArray();
        Assert.Equal(bolaAlvo - 15, complementares.Length);

        var sequencia = numerosPrincipal.Take(14)
            .Concat(complementares)
            .Append(numerosPrincipal[14])
            .ToArray();
        Assert.Equal(bolaAlvo, sequencia.Length);

        for (var indice = 0; indice < sequencia.Length; indice++)
        {
            await _repositorio.PersistirProximaBolaAsync(
                rodadaId, sequencia[indice], $"top-bola-{bolaAlvo}-{indice}",
                agora.AddSeconds(3 + indice), CancellationToken.None);
        }

        await using var conexao = await _fonteDados.OpenConnectionAsync();
        await using var comando = new NpgsqlCommand(
            """
            SELECT resultado_codigo, sequencia_bola, limite_bolas,
                   cartelas_vencedoras, jogadores_distintos
              FROM resultados_acumulado_rodada
             WHERE rodada_id = @rodada
            """, conexao);
        comando.Parameters.AddWithValue("rodada", rodadaId);
        await using var leitor = await comando.ExecuteReaderAsync();
        Assert.True(await leitor.ReadAsync());
        Assert.Equal(resultadoEsperado, leitor.GetString(0));
        Assert.Equal(bolaAlvo, Convert.ToInt32(leitor.GetInt16(1)));
        Assert.Equal(40, Convert.ToInt32(leitor.GetInt16(2)));
        Assert.Equal(1, leitor.GetInt32(3));
        Assert.Equal(1, leitor.GetInt32(4));

        var resumo = await new RepositorioApuracaoPostgreSQL(_fonteDados)
            .ObterResultadoAcumuladoAsync(rodadaId, CancellationToken.None);
        Assert.NotNull(resumo);
        Assert.Equal(resultadoEsperado, resumo.ResultadoCodigo);
        Assert.Equal(40, resumo.LimiteBolas);
        Assert.Equal(1, resumo.CartelasVencedoras);
        Assert.Equal(1, resumo.JogadoresDistintos);
    }

    [Fact]
    public async Task EmpateNoBingoPrincipalRegistraTodasAsCartelasEJogadoresNoTopBola()
    {
        var agora = DateTimeOffset.UtcNow;
        var rodadaId = await _rodadas.CriarAsync("oidc|operador-top-bola-empate", agora, CancellationToken.None);
        const string jogadorUm = "oidc|top-bola-empate-um";
        const string jogadorDois = "oidc|top-bola-empate-dois";
        await _participacoes.AssociarAsync(rodadaId, jogadorUm, "oidc|operador-top-bola-empate", agora, CancellationToken.None);
        await _participacoes.AssociarAsync(rodadaId, jogadorDois, "oidc|operador-top-bola-empate", agora, CancellationToken.None);
        await _jogadores.SalvarPerfilAsync(jogadorUm, "Top Bola Empate Um", agora, CancellationToken.None);
        await _jogadores.SalvarPerfilAsync(jogadorDois, "Top Bola Empate Dois", agora, CancellationToken.None);

        Cartela90 cartelaUm;
        Cartela90 cartelaDois;
        int numeroFinal;
        int[] numerosEmpatados;
        for (var tentativa = 0; ; tentativa++)
        {
            if (tentativa >= 100)
                throw new InvalidOperationException("Não foi possível gerar cartelas distintas com número comum.");
            cartelaUm = GeradorCartela15.GerarCartela90();
            cartelaDois = GeradorCartela15.GerarCartela90();
            var comuns = cartelaUm.Compacta3x5.Numeros
                .Intersect(cartelaDois.Compacta3x5.Numeros)
                .ToArray();
            if (comuns.Length is < 1 or >= 15)
                continue;
            numeroFinal = comuns[0];
            numerosEmpatados = cartelaUm.Compacta3x5.Numeros
                .Concat(cartelaDois.Compacta3x5.Numeros)
                .Distinct()
                .Where(numero => numero != numeroFinal)
                .Order()
                .Append(numeroFinal)
                .ToArray();
            break;
        }

        await _cartelas.DistribuirAsync(
            CartelaDistribuida.Criar(Guid.NewGuid(), rodadaId, jogadorUm, 1, cartelaUm, agora),
            CancellationToken.None);
        await _cartelas.DistribuirAsync(
            CartelaDistribuida.Criar(Guid.NewGuid(), rodadaId, jogadorDois, 1, cartelaDois, agora),
            CancellationToken.None);
        await _rodadas.TransicionarAsync(
            rodadaId, NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Pronta,
            "Preparada.", "oidc|operador-top-bola-empate", false, agora.AddSeconds(1), CancellationToken.None);
        await _rodadas.TransicionarAsync(
            rodadaId, NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Aberta,
            "Aberta.", "oidc|operador-top-bola-empate", false, agora.AddSeconds(2), CancellationToken.None);

        for (var indice = 0; indice < numerosEmpatados.Length; indice++)
        {
            await _repositorio.PersistirProximaBolaAsync(
                rodadaId, numerosEmpatados[indice], $"top-bola-empate-{indice}",
                agora.AddSeconds(3 + indice), CancellationToken.None);
        }

        await using var conexao = await _fonteDados.OpenConnectionAsync();
        await using var comando = new NpgsqlCommand(
            """
            SELECT resultado_codigo, sequencia_bola,
                   cartelas_vencedoras, jogadores_distintos
              FROM resultados_acumulado_rodada
             WHERE rodada_id = @rodada
            """, conexao);
        comando.Parameters.AddWithValue("rodada", rodadaId);
        await using var leitor = await comando.ExecuteReaderAsync();
        Assert.True(await leitor.ReadAsync());
        Assert.Equal("ELEGIVEL", leitor.GetString(0));
        Assert.Equal(numerosEmpatados.Length, Convert.ToInt32(leitor.GetInt16(1)));
        Assert.Equal(2, leitor.GetInt32(2));
        Assert.Equal(2, leitor.GetInt32(3));
    }

    [Fact]
    public async Task ChaveDeIdempotenciaNaoPodeApontarParaBolaDeOutraRodada()
    {
        var rodadaDaChave = Guid.NewGuid();
        var rodadaDaBola = Guid.NewGuid();
        var bolaId = Guid.NewGuid();

        await using var conexao = await _fonteDados.OpenConnectionAsync();
        await using (var comando = new NpgsqlCommand(
            "INSERT INTO rodadas (id, estado) VALUES (@a, 'ABERTA'), (@b, 'ABERTA')", conexao))
        {
            comando.Parameters.AddWithValue("a", rodadaDaChave);
            comando.Parameters.AddWithValue("b", rodadaDaBola);
            await comando.ExecuteNonQueryAsync();
        }

        await using (var bola = new NpgsqlCommand(
            """
            INSERT INTO bolas_sorteadas
                (id, rodada_id, sequencia, numero, ocorrido_em_utc)
            VALUES (@id, @rodada, 1, 41, @agora)
            """, conexao))
        {
            bola.Parameters.AddWithValue("id", bolaId);
            bola.Parameters.AddWithValue("rodada", rodadaDaBola);
            bola.Parameters.AddWithValue("agora", DateTimeOffset.UtcNow);
            await bola.ExecuteNonQueryAsync();
        }

        await using var chave = new NpgsqlCommand(
            """
            INSERT INTO chaves_idempotencia (rodada_id, chave, evento_id, criada_em_utc)
            VALUES (@rodada, 'chave-cruzada', @evento, @agora)
            """, conexao);
        chave.Parameters.AddWithValue("rodada", rodadaDaChave);
        chave.Parameters.AddWithValue("evento", bolaId);
        chave.Parameters.AddWithValue("agora", DateTimeOffset.UtcNow);

        var erro = await Assert.ThrowsAsync<PostgresException>(() => chave.ExecuteNonQueryAsync());
        Assert.Equal("23503", erro.SqlState);
    }

    [Fact]
    public async Task PosicaoDeCartelaDistribuidaNaoPodeSerMovida()
    {
        var rodadaId = Guid.NewGuid();
        var cartelaOrigem = Guid.NewGuid();
        var cartelaDestino = Guid.NewGuid();

        await using var conexao = await _fonteDados.OpenConnectionAsync();
        await using (var comando = new NpgsqlCommand(
            "INSERT INTO rodadas (id, estado) VALUES (@id, 'RASCUNHO')", conexao))
        {
            comando.Parameters.AddWithValue("id", rodadaId);
            await comando.ExecuteNonQueryAsync();
        }

        foreach (var jogador in new[] { "jogador-origem-aud013", "jogador-destino-aud013" })
        {
            await using var participante = new NpgsqlCommand(
                """
                INSERT INTO participantes_rodada
                    (rodada_id, usuario_sub, associado_por, associado_em_utc)
                VALUES (@rodada, @usuario, 'operador-aud013', @agora)
                """, conexao);
            participante.Parameters.AddWithValue("rodada", rodadaId);
            participante.Parameters.AddWithValue("usuario", jogador);
            participante.Parameters.AddWithValue("agora", DateTimeOffset.UtcNow);
            await participante.ExecuteNonQueryAsync();
        }

        await InserirCartelaCompletaAuditoriaAsync(
            conexao, rodadaId, cartelaOrigem, "jogador-origem-aud013");
        await InserirCartelaCompletaAuditoriaAsync(
            conexao, rodadaId, cartelaDestino, "jogador-destino-aud013");

        await using var mover = new NpgsqlCommand(
            """
            UPDATE cartela_numeros
               SET cartela_id = @destino
             WHERE cartela_id = @origem
               AND posicao = 0
            """, conexao);
        mover.Parameters.AddWithValue("destino", cartelaDestino);
        mover.Parameters.AddWithValue("origem", cartelaOrigem);
        var erro = await Assert.ThrowsAsync<PostgresException>(
            () => mover.ExecuteNonQueryAsync());
        Assert.Equal("55000", erro.SqlState);

        await using var conferir = new NpgsqlCommand(
            """
            SELECT
                (SELECT COUNT(*) FROM cartela_numeros WHERE cartela_id = @origem),
                (SELECT COUNT(*) FROM cartela_numeros WHERE cartela_id = @destino)
            """, conexao);
        conferir.Parameters.AddWithValue("origem", cartelaOrigem);
        conferir.Parameters.AddWithValue("destino", cartelaDestino);
        await using var leitor = await conferir.ExecuteReaderAsync();
        Assert.True(await leitor.ReadAsync());
        Assert.Equal(15, leitor.GetInt64(0));
        Assert.Equal(15, leitor.GetInt64(1));
    }

    private static async Task InserirCartelaCompletaAuditoriaAsync(
        NpgsqlConnection conexao,
        Guid rodadaId,
        Guid cartelaId,
        string jogadorSub)
    {
        await using var transacao = await conexao.BeginTransactionAsync();
        await using (var cartela = new NpgsqlCommand(
            """
            INSERT INTO cartelas
                (id, rodada_id, usuario_sub, ordem, estado, criada_em_utc)
            VALUES (@id, @rodada, @usuario, 1, 'ATIVA', @agora)
            """, conexao, transacao))
        {
            cartela.Parameters.AddWithValue("id", cartelaId);
            cartela.Parameters.AddWithValue("rodada", rodadaId);
            cartela.Parameters.AddWithValue("usuario", jogadorSub);
            cartela.Parameters.AddWithValue("agora", DateTimeOffset.UtcNow);
            await cartela.ExecuteNonQueryAsync();
        }

        var colunasPorLinha = new[]
        {
            new[] { 0, 2, 4, 6, 8 },
            new[] { 1, 3, 5, 7, 8 },
            new[] { 0, 2, 4, 6, 8 }
        };

        for (short linha = 0; linha < 3; linha++)
        {
            for (short indice = 0; indice < 5; indice++)
            {
                var coluna = colunasPorLinha[linha][indice];
                var numero = coluna == 8 ? 81 + linha : coluna * 10 + 1 + linha;
                await using var posicao = new NpgsqlCommand(
                    """
                    INSERT INTO cartela_numeros
                        (cartela_id, posicao, linha, coluna, numero)
                    VALUES (@cartela, @posicao, @linha, @coluna, @numero)
                    """, conexao, transacao);
                posicao.Parameters.AddWithValue("cartela", cartelaId);
                posicao.Parameters.AddWithValue("posicao", linha * 5 + indice);
                posicao.Parameters.AddWithValue("linha", linha);
                posicao.Parameters.AddWithValue("coluna", coluna);
                posicao.Parameters.AddWithValue("numero", numero);
                await posicao.ExecuteNonQueryAsync();
            }
        }

        await transacao.CommitAsync();
    }


    [Fact]
    public async Task MarcacaoEReivindicacaoNaoPodemUsarCartelaDeOutroJogador()
    {
        var agora = DateTimeOffset.UtcNow;
        var rodadaId = await _rodadas.CriarAsync(
            "oidc|operador-aud014", agora, CancellationToken.None);
        const string dono = "oidc|dono-cartela-aud014";
        const string intruso = "oidc|outro-jogador-aud014";

        await _participacoes.AssociarAsync(
            rodadaId, dono, "oidc|operador-aud014", agora, CancellationToken.None);
        await _participacoes.AssociarAsync(
            rodadaId, intruso, "oidc|operador-aud014", agora, CancellationToken.None);

        var cartela = CartelaDistribuida.Criar(
            Guid.NewGuid(), rodadaId, dono, 1,
            GeradorCartela15.GerarCartela90(), agora);
        await _cartelas.DistribuirAsync(cartela, CancellationToken.None);

        await using var conexao = await _fonteDados.OpenConnectionAsync();

        await using (var marcacao = new NpgsqlCommand(
            """
            INSERT INTO solicitacoes_marcacao_manual
                (id, rodada_id, cartela_id, usuario_sub, numero, resultado,
                 motivo, bola_id, sequencia_bola, chave_idempotencia, criada_em_utc)
            VALUES
                (@id, @rodada, @cartela, @usuario, 1, 'REJEITADA',
                 'TESTE_INTEGRIDADE', NULL, NULL, 'chave-aud014', @agora)
            """, conexao))
        {
            marcacao.Parameters.AddWithValue("id", Guid.NewGuid());
            marcacao.Parameters.AddWithValue("rodada", rodadaId);
            marcacao.Parameters.AddWithValue("cartela", cartela.Id);
            marcacao.Parameters.AddWithValue("usuario", intruso);
            marcacao.Parameters.AddWithValue("agora", agora);
            var erro = await Assert.ThrowsAsync<PostgresException>(
                () => marcacao.ExecuteNonQueryAsync());
            Assert.Equal("23503", erro.SqlState);
        }

        await using (var reivindicacao = new NpgsqlCommand(
            """
            INSERT INTO reivindicacoes_ganhador
                (id, rodada_id, cartela_id, usuario_sub, etapa_codigo,
                 resultado, motivo, sequencia_bola, chave_idempotencia, criada_em_utc)
            VALUES
                (@id, @rodada, @cartela, @usuario, 'UMA_LINHA',
                 'REJEITADA', 'TESTE_INTEGRIDADE', NULL, 'chave-aud014', @agora)
            """, conexao))
        {
            reivindicacao.Parameters.AddWithValue("id", Guid.NewGuid());
            reivindicacao.Parameters.AddWithValue("rodada", rodadaId);
            reivindicacao.Parameters.AddWithValue("cartela", cartela.Id);
            reivindicacao.Parameters.AddWithValue("usuario", intruso);
            reivindicacao.Parameters.AddWithValue("agora", agora);
            var erro = await Assert.ThrowsAsync<PostgresException>(
                () => reivindicacao.ExecuteNonQueryAsync());
            Assert.Equal("23503", erro.SqlState);
        }

        var bolaId = Guid.NewGuid();
        await using (var bola = new NpgsqlCommand(
            """
            INSERT INTO bolas_sorteadas
                (id, rodada_id, sequencia, numero, ocorrido_em_utc)
            VALUES (@id, @rodada, 1, 1, @agora)
            """, conexao))
        {
            bola.Parameters.AddWithValue("id", bolaId);
            bola.Parameters.AddWithValue("rodada", rodadaId);
            bola.Parameters.AddWithValue("agora", agora);
            await bola.ExecuteNonQueryAsync();
        }

        await using (var etapa = new NpgsqlCommand(
            """
            INSERT INTO etapas_premiacao_rodada (rodada_id, etapa_codigo, ordem)
            VALUES (@rodada, 'UMA_LINHA', 1)
            """, conexao))
        {
            etapa.Parameters.AddWithValue("rodada", rodadaId);
            await etapa.ExecuteNonQueryAsync();
        }

        await using (var ganhador = new NpgsqlCommand(
            """
            INSERT INTO ganhadores
                (id, rodada_id, etapa_codigo, cartela_id, usuario_sub,
                 bola_id, sequencia_bola, validado_em_utc)
            VALUES
                (@id, @rodada, 'UMA_LINHA', @cartela, @usuario,
                 @bola, 1, @agora)
            """, conexao))
        {
            ganhador.Parameters.AddWithValue("id", Guid.NewGuid());
            ganhador.Parameters.AddWithValue("rodada", rodadaId);
            ganhador.Parameters.AddWithValue("cartela", cartela.Id);
            ganhador.Parameters.AddWithValue("usuario", intruso);
            ganhador.Parameters.AddWithValue("bola", bolaId);
            ganhador.Parameters.AddWithValue("agora", agora);
            var erro = await Assert.ThrowsAsync<PostgresException>(
                () => ganhador.ExecuteNonQueryAsync());
            Assert.Equal("23503", erro.SqlState);
        }
    }


    [Fact]
    public async Task RegistrosDeApuracaoExigemNumeroESequenciaExatosDaBola()
    {
        var agora = DateTimeOffset.UtcNow;
        var rodadaId = await _rodadas.CriarAsync(
            "oidc|operador-aud015", agora, CancellationToken.None);
        const string dono = "oidc|dono-cartela-aud015";
        await _participacoes.AssociarAsync(
            rodadaId, dono, "oidc|operador-aud015", agora, CancellationToken.None);
        var cartela = CartelaDistribuida.Criar(
            Guid.NewGuid(), rodadaId, dono, 1,
            GeradorCartela15.GerarCartela90(), agora);
        await _cartelas.DistribuirAsync(cartela, CancellationToken.None);

        var bolaId = Guid.NewGuid();
        await using var conexao = await _fonteDados.OpenConnectionAsync();
        await using (var bola = new NpgsqlCommand(
            """
            INSERT INTO bolas_sorteadas
                (id, rodada_id, sequencia, numero, ocorrido_em_utc)
            VALUES (@id, @rodada, 1, 1, @agora)
            """, conexao))
        {
            bola.Parameters.AddWithValue("id", bolaId);
            bola.Parameters.AddWithValue("rodada", rodadaId);
            bola.Parameters.AddWithValue("agora", agora);
            await bola.ExecuteNonQueryAsync();
        }

        await using (var marcacao = new NpgsqlCommand(
            """
            INSERT INTO solicitacoes_marcacao_manual
                (id, rodada_id, cartela_id, usuario_sub, numero, resultado,
                 motivo, bola_id, sequencia_bola, chave_idempotencia, criada_em_utc)
            VALUES
                (@id, @rodada, @cartela, @usuario, 2, 'ACEITA',
                 'TESTE_BOLA_DIVERGENTE', @bola, 1, 'chave-aud015-m', @agora)
            """, conexao))
        {
            marcacao.Parameters.AddWithValue("id", Guid.NewGuid());
            marcacao.Parameters.AddWithValue("rodada", rodadaId);
            marcacao.Parameters.AddWithValue("cartela", cartela.Id);
            marcacao.Parameters.AddWithValue("usuario", dono);
            marcacao.Parameters.AddWithValue("bola", bolaId);
            marcacao.Parameters.AddWithValue("agora", agora);
            var erro = await Assert.ThrowsAsync<PostgresException>(
                () => marcacao.ExecuteNonQueryAsync());
            Assert.Equal("23503", erro.SqlState);
        }

        await using (var etapaAberta = new NpgsqlCommand(
            """
            INSERT INTO etapas_premiacao_rodada (rodada_id, etapa_codigo, ordem)
            VALUES (@rodada, 'UMA_LINHA', 1)
            """, conexao))
        {
            etapaAberta.Parameters.AddWithValue("rodada", rodadaId);
            await etapaAberta.ExecuteNonQueryAsync();
        }

        await using (var etapa = new NpgsqlCommand(
            """
            UPDATE etapas_premiacao_rodada
               SET estado = 'ENCERRADA',
                   bola_id = @bola,
                   sequencia_bola = 2,
                   encerrada_em_utc = @agora
             WHERE rodada_id = @rodada
               AND etapa_codigo = 'UMA_LINHA'
            """, conexao))
        {
            etapa.Parameters.AddWithValue("rodada", rodadaId);
            etapa.Parameters.AddWithValue("bola", bolaId);
            etapa.Parameters.AddWithValue("agora", agora);
            var erro = await Assert.ThrowsAsync<PostgresException>(
                () => etapa.ExecuteNonQueryAsync());
            Assert.Equal("23503", erro.SqlState);
        }

        await using (var ganhador = new NpgsqlCommand(
            """
            INSERT INTO ganhadores
                (id, rodada_id, etapa_codigo, cartela_id, usuario_sub,
                 bola_id, sequencia_bola, validado_em_utc)
            VALUES
                (@id, @rodada, 'UMA_LINHA', @cartela, @usuario,
                 @bola, 2, @agora)
            """, conexao))
        {
            ganhador.Parameters.AddWithValue("id", Guid.NewGuid());
            ganhador.Parameters.AddWithValue("rodada", rodadaId);
            ganhador.Parameters.AddWithValue("cartela", cartela.Id);
            ganhador.Parameters.AddWithValue("usuario", dono);
            ganhador.Parameters.AddWithValue("bola", bolaId);
            ganhador.Parameters.AddWithValue("agora", agora);
            var erro = await Assert.ThrowsAsync<PostgresException>(
                () => ganhador.ExecuteNonQueryAsync());
            Assert.Equal("23503", erro.SqlState);
        }
    }


    [Fact]
    public async Task RegistrosDeSorteioEAuditoriaSaoImutaveis()
    {
        var agora = DateTimeOffset.UtcNow;
        var rodadaId = await _rodadas.CriarAsync(
            "oidc|operador-aud016", agora, CancellationToken.None);
        await _participacoes.AssociarAsync(
            rodadaId, "oidc|aud016-jogador-1", "oidc|operador-aud016", agora.AddMilliseconds(10), CancellationToken.None);
        await _participacoes.AssociarAsync(
            rodadaId, "oidc|aud016-jogador-2", "oidc|operador-aud016", agora.AddMilliseconds(1), CancellationToken.None);
        await _rodadas.TransicionarAsync(
            rodadaId, NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Pronta,
            "Preparada.", "oidc|operador-aud016", false,
            agora.AddSeconds(1), CancellationToken.None);
        await _rodadas.TransicionarAsync(
            rodadaId, NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Aberta,
            "Aberta.", "oidc|operador-aud016", false,
            agora.AddSeconds(2), CancellationToken.None);

        var bola = await _repositorio.PersistirProximaBolaAsync(
            rodadaId, 37, "imutabilidade-bola-aud016",
            agora.AddSeconds(3), CancellationToken.None);

        await using var conexao = await _fonteDados.OpenConnectionAsync();

        await using (var alterarBola = new NpgsqlCommand(
            "UPDATE bolas_sorteadas SET numero = numero WHERE id = @id", conexao))
        {
            alterarBola.Parameters.AddWithValue("id", bola.EventoId);
            var erro = await Assert.ThrowsAsync<PostgresException>(
                () => alterarBola.ExecuteNonQueryAsync());
            Assert.Equal("55000", erro.SqlState);
        }

        await using (var alterarEvento = new NpgsqlCommand(
            "UPDATE eventos_rodada SET motivo = motivo WHERE id = @id", conexao))
        {
            alterarEvento.Parameters.AddWithValue("id", bola.EventoId);
            var erro = await Assert.ThrowsAsync<PostgresException>(
                () => alterarEvento.ExecuteNonQueryAsync());
            Assert.Equal("55000", erro.SqlState);
        }

        await using (var excluirChave = new NpgsqlCommand(
            "DELETE FROM chaves_idempotencia WHERE rodada_id = @rodada AND chave = @chave",
            conexao))
        {
            excluirChave.Parameters.AddWithValue("rodada", rodadaId);
            excluirChave.Parameters.AddWithValue("chave", "imutabilidade-bola-aud016");
            var erro = await Assert.ThrowsAsync<PostgresException>(
                () => excluirChave.ExecuteNonQueryAsync());
            Assert.Equal("55000", erro.SqlState);
        }
    }

    [Fact]
    public async Task EtapaEncerradaNaoPodeSerReabertaNemAlterada()
    {
        var agora = DateTimeOffset.UtcNow;
        var rodadaId = await _rodadas.CriarAsync(
            "oidc|operador-etapa-aud016", agora, CancellationToken.None);
        await _participacoes.AssociarAsync(
            rodadaId, "oidc|aud016-etapa-jogador-1", "oidc|operador-etapa-aud016", agora.AddMilliseconds(10), CancellationToken.None);
        await _participacoes.AssociarAsync(
            rodadaId, "oidc|aud016-etapa-jogador-2", "oidc|operador-etapa-aud016", agora.AddMilliseconds(1), CancellationToken.None);
        await _rodadas.TransicionarAsync(
            rodadaId, NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Pronta,
            "Preparada.", "oidc|operador-etapa-aud016", false,
            agora.AddSeconds(1), CancellationToken.None);
        await _rodadas.TransicionarAsync(
            rodadaId, NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Aberta,
            "Aberta.", "oidc|operador-etapa-aud016", false,
            agora.AddSeconds(2), CancellationToken.None);
        var bola = await _repositorio.PersistirProximaBolaAsync(
            rodadaId, 38, "imutabilidade-etapa-aud016",
            agora.AddSeconds(3), CancellationToken.None);

        await using var conexao = await _fonteDados.OpenConnectionAsync();
        await using (var encerrar = new NpgsqlCommand(
            """
            UPDATE etapas_premiacao_rodada
               SET estado = 'ENCERRADA',
                   bola_id = @bola,
                   sequencia_bola = @sequencia,
                   encerrada_em_utc = @agora
             WHERE rodada_id = @rodada
               AND etapa_codigo = 'UMA_LINHA'
            """, conexao))
        {
            encerrar.Parameters.AddWithValue("bola", bola.EventoId);
            encerrar.Parameters.AddWithValue("sequencia", bola.Sequencia);
            encerrar.Parameters.AddWithValue("agora", agora.AddSeconds(4));
            encerrar.Parameters.AddWithValue("rodada", rodadaId);
            Assert.Equal(1, await encerrar.ExecuteNonQueryAsync());
        }

        await using (var reabrir = new NpgsqlCommand(
            """
            UPDATE etapas_premiacao_rodada
               SET estado = 'ABERTA',
                   bola_id = NULL,
                   sequencia_bola = NULL,
                   encerrada_em_utc = NULL
             WHERE rodada_id = @rodada
               AND etapa_codigo = 'UMA_LINHA'
            """, conexao))
        {
            reabrir.Parameters.AddWithValue("rodada", rodadaId);
            var erro = await Assert.ThrowsAsync<PostgresException>(
                () => reabrir.ExecuteNonQueryAsync());
            Assert.Equal("55000", erro.SqlState);
        }

        await using (var alterarFechamento = new NpgsqlCommand(
            """
            UPDATE etapas_premiacao_rodada
               SET encerrada_em_utc = encerrada_em_utc + INTERVAL '1 second'
             WHERE rodada_id = @rodada
               AND etapa_codigo = 'UMA_LINHA'
            """, conexao))
        {
            alterarFechamento.Parameters.AddWithValue("rodada", rodadaId);
            var erro = await Assert.ThrowsAsync<PostgresException>(
                () => alterarFechamento.ExecuteNonQueryAsync());
            Assert.Equal("55000", erro.SqlState);
        }
    }


    [Fact]
    public async Task HistoricoDeRodadaComAltaCardinalidadeUsaIndiceOrdenado()
    {
        var rodadaId = await CriarRodadaAsync("RASCUNHO");
        await using var conexao = await _fonteDados.OpenConnectionAsync();

        // Massa sintética isolada: 50 mil eventos em uma única rodada.
        // O teste mede o plano real do PostgreSQL, sem depender de um limite
        // de milissegundos sujeito à variação do executor de CI.
        await using (var popular = new NpgsqlCommand(
            """
            INSERT INTO eventos_rodada
                (id, rodada_id, sequencia, tipo_evento, estado_anterior,
                 estado_novo, motivo, ator_referencia, ocorrido_em_utc)
            SELECT
                md5(@rodada::text || ':' || serie::text)::uuid,
                @rodada,
                serie,
                'BENCHMARK',
                NULL,
                'RASCUNHO',
                'Evento sintético de teste de desempenho',
                'teste-desempenho',
                TIMESTAMPTZ '2026-01-01 00:00:00+00' + serie * INTERVAL '1 millisecond'
              FROM generate_series(1, 50000) AS serie
            """, conexao))
        {
            popular.Parameters.AddWithValue("rodada", rodadaId);
            Assert.Equal(50000, await popular.ExecuteNonQueryAsync());
        }

        await using (var analisar = new NpgsqlCommand(
            "ANALYZE eventos_rodada", conexao))
            await analisar.ExecuteNonQueryAsync();

        await using var plano = new NpgsqlCommand(
            """
            EXPLAIN (ANALYZE, BUFFERS, COSTS, FORMAT TEXT)
            SELECT id, sequencia, tipo_evento, ocorrido_em_utc
              FROM eventos_rodada
             WHERE rodada_id = @rodada
             ORDER BY sequencia DESC
             LIMIT 50
            """, conexao);
        plano.Parameters.AddWithValue("rodada", rodadaId);
        await using var leitorPlano = await plano.ExecuteReaderAsync();
        var linhasPlano = new List<string>();
        while (await leitorPlano.ReadAsync())
            linhasPlano.Add(leitorPlano.GetString(0));
        var textoPlano = string.Join(Environment.NewLine, linhasPlano);

        Assert.Contains("Index Scan", textoPlano, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("uq_eventos_rodada_sequencia", textoPlano, StringComparison.Ordinal);
        Assert.Contains("Buffers:", textoPlano, StringComparison.Ordinal);
    }

    [Fact]
    public async Task IndicesDeAuditoriaCobremListagensPorRodadaEOrdemCronologica()
    {
        var esperados = new[]
        {
            "ix_marcacao_manual_rodada_data",
            "ix_reivindicacoes_rodada_data",
            "ix_eventos_sala_sala_data_id"
        };
        var removidos = new[]
        {
            "ix_eventos_rodada_historico",
            "ix_eventos_sala_sala_data"
        };

        await using var conexao = await _fonteDados.OpenConnectionAsync();
        await using var comando = new NpgsqlCommand(
            """
            SELECT indexname
              FROM pg_indexes
             WHERE schemaname = 'public'
               AND indexname = ANY(@nomes)
            """, conexao);
        comando.Parameters.AddWithValue("nomes", esperados.Concat(removidos).ToArray());
        await using var leitor = await comando.ExecuteReaderAsync();
        var encontrados = new HashSet<string>(StringComparer.Ordinal);
        while (await leitor.ReadAsync())
            encontrados.Add(leitor.GetString(0));

        foreach (var indice in esperados)
            Assert.Contains(indice, encontrados);
        foreach (var indice in removidos)
            Assert.DoesNotContain(indice, encontrados);
    }

    [Fact]
    public async Task ConfiguracaoPadraoPersisteLinhaEBingoSemAtivarPremiacoesEspeciais()
    {
        var rodadaId = await CriarRodadaAsync("ABERTA");
        await _repositorio.PersistirProximaBolaAsync(
            rodadaId, 11, "config-padrao-primeira-bola", DateTimeOffset.UtcNow,
            CancellationToken.None);

        await using var conexao = await _fonteDados.OpenConnectionAsync();
        await using var comando = new NpgsqlCommand(
            """
            SELECT etapa_codigo
              FROM etapas_premiacao_rodada
             WHERE rodada_id = @rodada
             ORDER BY ordem
            """, conexao);
        comando.Parameters.AddWithValue("rodada", rodadaId);
        var etapas = new List<string>();
        await using (var leitor = await comando.ExecuteReaderAsync())
        {
            while (await leitor.ReadAsync())
                etapas.Add(leitor.GetString(0));
        }

        Assert.Contains("UMA_LINHA", etapas);
        Assert.Contains("CARTELA_CHEIA", etapas);
        Assert.DoesNotContain("QUADRA", etapas);
        Assert.DoesNotContain("DUAS_LINHAS", etapas);
        Assert.DoesNotContain("BINGO_CONSOLACAO", etapas);

        await using var congelamento = new NpgsqlCommand(
            """
            SELECT congelada_em_utc IS NOT NULL
              FROM configuracoes_premiacao_rodada
             WHERE rodada_id = @rodada
            """, conexao);
        congelamento.Parameters.AddWithValue("rodada", rodadaId);
        Assert.True((bool)(await congelamento.ExecuteScalarAsync())!);
    }

    [Fact]
    public async Task ConfiguracaoEspecialHabilitaQuadraEDuplaLinhaAntesDaPrimeiraBola()
    {
        var agora = DateTimeOffset.UtcNow;
        var rodadaId = await CriarRodadaAsync("ABERTA");
        await _rodadas.ConfigurarPremiacaoAsync(
            rodadaId,
            new ConfiguracaoPremiacaoRodada(quadraHabilitada: true, duplaLinhaHabilitada: true),
            "oidc|operador-config", agora, CancellationToken.None);

        await _repositorio.PersistirProximaBolaAsync(
            rodadaId, 12, "config-especial-primeira-bola", agora.AddSeconds(1),
            CancellationToken.None);

        await using var conexao = await _fonteDados.OpenConnectionAsync();
        await using var comando = new NpgsqlCommand(
            """
            SELECT etapa_codigo
              FROM etapas_premiacao_rodada
             WHERE rodada_id = @rodada
             ORDER BY ordem
            """, conexao);
        comando.Parameters.AddWithValue("rodada", rodadaId);
        var etapas = new List<string>();
        await using (var leitor = await comando.ExecuteReaderAsync())
        {
            while (await leitor.ReadAsync())
                etapas.Add(leitor.GetString(0));
        }

        Assert.Contains("UMA_LINHA", etapas);
        Assert.Contains("QUADRA", etapas);
        Assert.Contains("DUAS_LINHAS", etapas);
        Assert.Contains("CARTELA_CHEIA", etapas);
        Assert.DoesNotContain("BINGO_CONSOLACAO", etapas);
    }

    [Fact]
    public async Task ConfiguracaoDePremiacaoNaoPodeSerAlteradaDepoisDaPrimeiraBola()
    {
        var agora = DateTimeOffset.UtcNow;
        var rodadaId = await CriarRodadaAsync("ABERTA");
        await _rodadas.ConfigurarPremiacaoAsync(
            rodadaId, ConfiguracaoPremiacaoRodada.Padrao,
            "oidc|operador-config", agora, CancellationToken.None);
        var antes = await _rodadas.ObterConfiguracaoPremiacaoAsync(rodadaId, CancellationToken.None);
        Assert.NotNull(antes);
        Assert.False(antes.Congelada);
        Assert.Equal(40, antes.LimiteAcumuladoEmBolas);

        await _repositorio.PersistirProximaBolaAsync(
            rodadaId, 13, "config-congelada-primeira-bola", agora.AddSeconds(1),
            CancellationToken.None);

        var depois = await _rodadas.ObterConfiguracaoPremiacaoAsync(rodadaId, CancellationToken.None);
        Assert.NotNull(depois);
        Assert.True(depois.Congelada);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _rodadas.ConfigurarPremiacaoAsync(
                rodadaId,
                new ConfiguracaoPremiacaoRodada(quadraHabilitada: true),
                "oidc|operador-config", agora.AddSeconds(2), CancellationToken.None));
    }

    [Fact]
    public async Task QuadraPersisteTodosOsGanhadoresSimultaneosDosQuatroCantos()
    {
        var agora = DateTimeOffset.UtcNow;
        var rodadaId = await _rodadas.CriarAsync("oidc|operador-quadra", agora, CancellationToken.None);
        const string jogadorUm = "oidc|quadra-jogador-um";
        const string jogadorDois = "oidc|quadra-jogador-dois";
        await _participacoes.AssociarAsync(rodadaId, jogadorUm, "oidc|operador-quadra", agora, CancellationToken.None);
        await _participacoes.AssociarAsync(rodadaId, jogadorDois, "oidc|operador-quadra", agora, CancellationToken.None);
        await _jogadores.SalvarPerfilAsync(jogadorUm, "Quadra Um", agora, CancellationToken.None);
        await _jogadores.SalvarPerfilAsync(jogadorDois, "Quadra Dois", agora, CancellationToken.None);

        var cartela = GeradorCartela15.GerarCartela90();
        var primeira = CartelaDistribuida.Criar(Guid.NewGuid(), rodadaId, jogadorUm, 1, cartela, agora);
        var segunda = CartelaDistribuida.Criar(Guid.NewGuid(), rodadaId, jogadorDois, 1, cartela, agora);
        await _cartelas.DistribuirAsync(primeira, CancellationToken.None);
        await _cartelas.DistribuirAsync(segunda, CancellationToken.None);
        await _rodadas.ConfigurarPremiacaoAsync(
            rodadaId, new ConfiguracaoPremiacaoRodada(quadraHabilitada: true),
            "oidc|operador-quadra", agora.AddMilliseconds(1), CancellationToken.None);

        await _rodadas.TransicionarAsync(
            rodadaId, NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Pronta,
            "Preparada.", "oidc|operador-quadra", false, agora.AddSeconds(1), CancellationToken.None);
        await _rodadas.TransicionarAsync(
            rodadaId, NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Aberta,
            "Aberta.", "oidc|operador-quadra", false, agora.AddSeconds(2), CancellationToken.None);

        var cantos = new[]
        {
            cartela.Compacta3x5.Numeros[0],
            cartela.Compacta3x5.Numeros[4],
            cartela.Compacta3x5.Numeros[10],
            cartela.Compacta3x5.Numeros[14]
        };
        for (var indice = 0; indice < cantos.Length; indice++)
        {
            await _repositorio.PersistirProximaBolaAsync(
                rodadaId, cantos[indice], $"quadra-canto-{indice}",
                agora.AddSeconds(3 + indice), CancellationToken.None);
        }

        await using var conexao = await _fonteDados.OpenConnectionAsync();
        await using var comando = new NpgsqlCommand(
            """
            SELECT COUNT(*), COUNT(DISTINCT usuario_sub)
              FROM ganhadores
             WHERE rodada_id = @rodada
               AND etapa_codigo = 'QUADRA'
            """, conexao);
        comando.Parameters.AddWithValue("rodada", rodadaId);
        await using var leitor = await comando.ExecuteReaderAsync();
        Assert.True(await leitor.ReadAsync());
        Assert.Equal(2, leitor.GetInt64(0));
        Assert.Equal(2, leitor.GetInt64(1));
    }

    [Fact]
    public async Task BingoConsolacaoAguardaUmaBolaEExcluiSomenteCartelasDoBingoPrincipal()
    {
        var agora = DateTimeOffset.UtcNow;
        var rodadaId = await _rodadas.CriarAsync("oidc|operador-consolacao", agora, CancellationToken.None);
        const string jogadorPrincipal = "oidc|jogador-bingo-principal";
        const string jogadorConsolacao = "oidc|jogador-bingo-consolacao";
        await _participacoes.AssociarAsync(rodadaId, jogadorPrincipal, "oidc|operador-consolacao", agora, CancellationToken.None);
        await _participacoes.AssociarAsync(rodadaId, jogadorConsolacao, "oidc|operador-consolacao", agora, CancellationToken.None);
        await _jogadores.SalvarPerfilAsync(jogadorPrincipal, "Bingo Principal", agora, CancellationToken.None);
        await _jogadores.SalvarPerfilAsync(jogadorConsolacao, "Bingo Consolação", agora, CancellationToken.None);

        var cartelaPrincipal = GeradorCartela15.GerarCartela90();
        var (cartelaConsolacao, numeroFinalConsolacao) = CriarCartelaComUmNumeroDiferente(cartelaPrincipal);
        await _cartelas.DistribuirAsync(
            CartelaDistribuida.Criar(Guid.NewGuid(), rodadaId, jogadorPrincipal, 1, cartelaPrincipal, agora),
            CancellationToken.None);
        await _cartelas.DistribuirAsync(
            CartelaDistribuida.Criar(Guid.NewGuid(), rodadaId, jogadorConsolacao, 1, cartelaConsolacao, agora),
            CancellationToken.None);

        await _rodadas.ConfigurarPremiacaoAsync(
            rodadaId, new ConfiguracaoPremiacaoRodada(bingoConsolacaoHabilitado: true),
            "oidc|operador-consolacao", agora.AddMilliseconds(1), CancellationToken.None);
        await _rodadas.TransicionarAsync(
            rodadaId, NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Pronta,
            "Preparada.", "oidc|operador-consolacao", false, agora.AddSeconds(1), CancellationToken.None);
        await _rodadas.TransicionarAsync(
            rodadaId, NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Aberta,
            "Aberta.", "oidc|operador-consolacao", false, agora.AddSeconds(2), CancellationToken.None);

        var numerosPrincipais = cartelaPrincipal.Compacta3x5.Numeros;
        for (var indice = 0; indice < numerosPrincipais.Count; indice++)
        {
            await _repositorio.PersistirProximaBolaAsync(
                rodadaId, numerosPrincipais[indice], $"bingo-principal-{indice}",
                agora.AddSeconds(3 + indice), CancellationToken.None);
        }

        Assert.Equal("SORTEANDO", await ObterEstadoAsync(rodadaId));
        await using (var conexao = await _fonteDados.OpenConnectionAsync())
        await using (var comando = new NpgsqlCommand(
            """
            SELECT estado
              FROM etapas_premiacao_rodada
             WHERE rodada_id = @rodada
               AND etapa_codigo = 'BINGO_CONSOLACAO'
            """, conexao))
        {
            comando.Parameters.AddWithValue("rodada", rodadaId);
            Assert.Equal("AGUARDANDO", (string)(await comando.ExecuteScalarAsync())!);
        }

        // Simula reinício: uma nova instância retoma exclusivamente pelo estado persistido.
        var repositorioReiniciado = new RepositorioSorteioPostgreSQL(_fonteDados);
        await repositorioReiniciado.PersistirProximaBolaAsync(
            rodadaId, numeroFinalConsolacao, "bingo-consolacao-proxima-bola",
            agora.AddSeconds(20), CancellationToken.None);

        // Repetição após timeout deve retornar a mesma bola, sem duplicar apuração.
        await repositorioReiniciado.PersistirProximaBolaAsync(
            rodadaId, numeroFinalConsolacao, "bingo-consolacao-proxima-bola",
            agora.AddSeconds(21), CancellationToken.None);

        Assert.Equal("CONCLUIDA", await ObterEstadoAsync(rodadaId));
        await using (var conexao = await _fonteDados.OpenConnectionAsync())
        await using (var comando = new NpgsqlCommand(
            """
            SELECT usuario_sub
              FROM ganhadores
             WHERE rodada_id = @rodada
               AND etapa_codigo = 'BINGO_CONSOLACAO'
            """, conexao))
        {
            comando.Parameters.AddWithValue("rodada", rodadaId);
            Assert.Equal(jogadorConsolacao, (string)(await comando.ExecuteScalarAsync())!);
        }

        await using (var conexao = await _fonteDados.OpenConnectionAsync())
        await using (var comando = new NpgsqlCommand(
            """
            SELECT COUNT(*)
              FROM ganhadores
             WHERE rodada_id = @rodada
               AND etapa_codigo = 'BINGO_CONSOLACAO'
            """, conexao))
        {
            comando.Parameters.AddWithValue("rodada", rodadaId);
            Assert.Equal(1L, Convert.ToInt64(await comando.ExecuteScalarAsync()));
        }

        await using (var conexao = await _fonteDados.OpenConnectionAsync())
        await using (var comando = new NpgsqlCommand(
            """
            SELECT resultado_codigo, sequencia_bola,
                   cartelas_vencedoras, jogadores_distintos
              FROM resultados_acumulado_rodada
             WHERE rodada_id = @rodada
            """, conexao))
        {
            comando.Parameters.AddWithValue("rodada", rodadaId);
            await using var leitor = await comando.ExecuteReaderAsync();
            Assert.True(await leitor.ReadAsync());
            Assert.Equal("ELEGIVEL", leitor.GetString(0));
            Assert.Equal(15, Convert.ToInt32(leitor.GetInt16(1)));
            Assert.Equal(1, leitor.GetInt32(2));
            Assert.Equal(1, leitor.GetInt32(3));
        }
    }

    [Fact]
    public async Task BingoPrincipalNaBolaNoventaEncerraConsolacaoSemGanhador()
    {
        var agora = DateTimeOffset.UtcNow;
        var rodadaId = await _rodadas.CriarAsync("oidc|operador-bingo-90", agora, CancellationToken.None);
        const string jogadorPrincipal = "oidc|jogador-bingo-90";
        const string segundoJogador = "oidc|jogador-bingo-90-dois";
        await _participacoes.AssociarAsync(rodadaId, jogadorPrincipal, "oidc|operador-bingo-90", agora, CancellationToken.None);
        await _participacoes.AssociarAsync(rodadaId, segundoJogador, "oidc|operador-bingo-90", agora, CancellationToken.None);
        await _jogadores.SalvarPerfilAsync(jogadorPrincipal, "Bingo na bola 90", agora, CancellationToken.None);
        await _jogadores.SalvarPerfilAsync(segundoJogador, "Participante 2", agora, CancellationToken.None);

        var cartela = GeradorCartela15.GerarCartela90();
        await _cartelas.DistribuirAsync(
            CartelaDistribuida.Criar(Guid.NewGuid(), rodadaId, jogadorPrincipal, 1, cartela, agora),
            CancellationToken.None);
        await _rodadas.ConfigurarPremiacaoAsync(
            rodadaId, new ConfiguracaoPremiacaoRodada(bingoConsolacaoHabilitado: true),
            "oidc|operador-bingo-90", agora.AddMilliseconds(1), CancellationToken.None);
        await _rodadas.TransicionarAsync(
            rodadaId, NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Pronta,
            "Preparada.", "oidc|operador-bingo-90", false, agora.AddSeconds(1), CancellationToken.None);
        await _rodadas.TransicionarAsync(
            rodadaId, NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Aberta,
            "Aberta.", "oidc|operador-bingo-90", false, agora.AddSeconds(2), CancellationToken.None);

        var numerosCartela = cartela.Compacta3x5.Numeros;
        var numerosComplementares = Enumerable.Range(1, 90)
            .Where(numero => !numerosCartela.Contains(numero))
            .ToArray();
        Assert.Equal(75, numerosComplementares.Length);

        var sequencia = numerosCartela.Take(14)
            .Concat(numerosComplementares)
            .Append(numerosCartela[14])
            .ToArray();
        Assert.Equal(90, sequencia.Length);

        for (var indice = 0; indice < sequencia.Length; indice++)
        {
            await _repositorio.PersistirProximaBolaAsync(
                rodadaId, sequencia[indice], $"bingo-90-{indice}",
                agora.AddSeconds(3 + indice), CancellationToken.None);
        }

        Assert.Equal("CONCLUIDA", await ObterEstadoAsync(rodadaId));
        await using var conexao = await _fonteDados.OpenConnectionAsync();
        await using (var etapa = new NpgsqlCommand(
            """
            SELECT estado, sequencia_bola
              FROM etapas_premiacao_rodada
             WHERE rodada_id = @rodada
               AND etapa_codigo = 'BINGO_CONSOLACAO'
            """, conexao))
        {
            etapa.Parameters.AddWithValue("rodada", rodadaId);
            await using var leitor = await etapa.ExecuteReaderAsync();
            Assert.True(await leitor.ReadAsync());
            Assert.Equal("SEM_GANHADOR", leitor.GetString(0));
            Assert.Equal(90, Convert.ToInt32(leitor.GetInt16(1)));
        }

        await using (var resultado = new NpgsqlCommand(
            """
            SELECT resultado_codigo, sequencia_bola
              FROM resultados_acumulado_rodada
             WHERE rodada_id = @rodada
            """, conexao))
        {
            resultado.Parameters.AddWithValue("rodada", rodadaId);
            await using var leitor = await resultado.ExecuteReaderAsync();
            Assert.True(await leitor.ReadAsync());
            Assert.Equal("PRESERVADO", leitor.GetString(0));
            Assert.Equal(90, Convert.ToInt32(leitor.GetInt16(1)));
        }
    }

    [Fact]
    public async Task OutboxPublicaBolaSorteadaNoGrupoSignalRDaRodadaPublica()
    {
        var agora = DateTimeOffset.UtcNow;
        const string operador = "oidc|operador-outbox-e2e";
        const string jogadorUm = "oidc|jogador-outbox-e2e-um";
        const string jogadorDois = "oidc|jogador-outbox-e2e-dois";

        var sala = await _salas.CriarAsync(
            "Sala pública Outbox E2E", null, "PUBLICA", 10,
            operador, agora, CancellationToken.None);
        var rodadaId = await _rodadas.CriarNaSalaAsync(
            sala.Id, operador, agora, CancellationToken.None);
        await _participacoes.AssociarAsync(rodadaId, jogadorUm, operador, agora, CancellationToken.None);
        await _participacoes.AssociarAsync(rodadaId, jogadorDois, operador, agora, CancellationToken.None);
        await _rodadas.TransicionarAsync(
            rodadaId, NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Pronta,
            "Preparada.", operador, false, agora.AddSeconds(1), CancellationToken.None);
        await _rodadas.TransicionarAsync(
            rodadaId, NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Aberta,
            "Aberta.", operador, false, agora.AddSeconds(2), CancellationToken.None);

        // O banco é descartável. Limpa somente a fila de testes anterior para
        // que a mensagem criada por este cenário seja processada sem backlog.
        await using (var conexaoLimpeza = await _fonteDados.OpenConnectionAsync())
        await using (var limpar = new NpgsqlCommand(
            """
            UPDATE outbox_mensagens
               SET publicada_em_utc = @agora,
                   reservada_por = NULL,
                   reservada_ate_utc = NULL
             WHERE publicada_em_utc IS NULL
            """, conexaoLimpeza))
        {
            limpar.Parameters.AddWithValue("agora", agora);
            await limpar.ExecuteNonQueryAsync();
        }

        var construtor = WebApplication.CreateBuilder();
        construtor.WebHost.UseUrls("http://127.0.0.1:0");
        construtor.Services.AddSignalR();
        construtor.Services.AddSingleton(_fonteDados);
        construtor.Services.AddSingleton<RepositorioParticipacaoRodadaPostgreSQL>();
        construtor.Services.AddSingleton<RepositorioApuracaoPostgreSQL>();
        construtor.Services.AddSingleton<RepositorioPainelPublicoPostgreSQL>();
        construtor.Services.AddSingleton<IValidadorRodadaPublica, ValidadorRodadaPublica>();
        construtor.Services.AddSingleton<PublicadorOutboxSignalR>();

        await using var aplicacao = construtor.Build();
        aplicacao.MapHub<HubPainelPublico>("/hubs/painel-publico").AllowAnonymous();
        await aplicacao.StartAsync();

        var publicador = aplicacao.Services.GetRequiredService<PublicadorOutboxSignalR>();

        try
        {
            var servidor = aplicacao.Services.GetRequiredService<Microsoft.AspNetCore.Hosting.Server.IServer>();
            var endereco = servidor.Features
                .Get<Microsoft.AspNetCore.Hosting.Server.Features.IServerAddressesFeature>()!
                .Addresses.Single();

            await using var conexaoSignalR = new HubConnectionBuilder()
                .WithUrl($"{endereco}/hubs/painel-publico", opcoes =>
                {
                    // Long Polling mantém ConnectionId negociado para que o teste
                    // possa simular uma associação indevida ao grupo privado.
                    opcoes.Transports = HttpTransportType.LongPolling;
                })
                .Build();

            var recebido = new TaskCompletionSource<JsonElement>(
                TaskCreationOptions.RunContinuationsAsynchronously);
            var notificacoes = new ConcurrentQueue<JsonElement>();
            conexaoSignalR.On<JsonElement>("PainelAtualizado", payload =>
            {
                var copia = payload.Clone();
                notificacoes.Enqueue(copia);
                recebido.TrySetResult(copia);
            });

            await conexaoSignalR.StartAsync();
            await conexaoSignalR.InvokeAsync("InscreverRodada", rodadaId);

            await _repositorio.PersistirProximaBolaAsync(
                rodadaId, 47, "outbox-signalr-e2e-bola",
                agora.AddSeconds(3), CancellationToken.None);

            // Simula a queda do publicador antigo depois de reservar a mensagem,
            // mas antes de enviá-la/confirmá-la. A reserva expira e o novo
            // publicador deve recuperá-la sem depender de intervenção manual.
            var reservaAbandonada = await _outbox.ReservarLoteAsync(
                "publicador-interrompido-e2e",
                limite: 1,
                duracaoReserva: TimeSpan.FromMinutes(10),
                DateTimeOffset.UtcNow,
                CancellationToken.None);
            var mensagemAbandonada = Assert.Single(reservaAbandonada);

            await using (var conexaoExpiracao = await _fonteDados.OpenConnectionAsync())
            await using (var expirar = new NpgsqlCommand(
                """
                UPDATE outbox_mensagens
                   SET reservada_ate_utc = @expirada
                 WHERE id = @id
                   AND reservada_por = @publicador
                """, conexaoExpiracao))
            {
                expirar.Parameters.AddWithValue("expirada", DateTimeOffset.UtcNow.AddSeconds(-1));
                expirar.Parameters.AddWithValue("id", mensagemAbandonada.Id);
                expirar.Parameters.AddWithValue("publicador", "publicador-interrompido-e2e");
                Assert.Equal(1, await expirar.ExecuteNonQueryAsync());
            }

            // O publicador reiniciado deve reservar a mensagem cujo lease expirou.
            await publicador.StartAsync(CancellationToken.None);

            var notificacao = await recebido.Task.WaitAsync(TimeSpan.FromSeconds(15));
            Assert.Equal(rodadaId, notificacao.GetProperty("rodadaId").GetGuid());
            Assert.Equal("BOLA_SORTEADA", notificacao.GetProperty("tipoEvento").GetString());
            Assert.False(notificacao.TryGetProperty("usuarioSub", out _));
            Assert.False(notificacao.TryGetProperty("conteudo", out _));

            await using var conexaoVerificacao = await _fonteDados.OpenConnectionAsync();
            await using var publicada = new NpgsqlCommand(
                """
                SELECT publicada_em_utc IS NOT NULL
                  FROM outbox_mensagens
                 WHERE agregado_id = @rodada
                   AND tipo_evento = 'BOLA_SORTEADA'
                """, conexaoVerificacao);
            publicada.Parameters.AddWithValue("rodada", rodadaId);
            Assert.True((bool)(await publicada.ExecuteScalarAsync() ?? false));
            Assert.False(await _outbox.MarcarPublicadaAsync(
                mensagemAbandonada.Id,
                "publicador-interrompido-e2e",
                DateTimeOffset.UtcNow,
                CancellationToken.None));

            // Simula o pior caso de isolamento: o cliente público é inserido
            // diretamente no grupo com nome da rodada privada. O publicador
            // ainda deve impedir o envio porque a sala não é PUBLICA.
            var salaPrivada = await _salas.CriarAsync(
                "Sala privada Outbox E2E", null, "PRIVADA", 10,
                operador, agora.AddSeconds(4), CancellationToken.None);
            var rodadaPrivadaId = await _rodadas.CriarNaSalaAsync(
                salaPrivada.Id, operador, agora.AddSeconds(4), CancellationToken.None);
            await _participacoes.AssociarAsync(
                rodadaPrivadaId, jogadorUm, operador, agora.AddSeconds(4), CancellationToken.None);
            await _participacoes.AssociarAsync(
                rodadaPrivadaId, jogadorDois, operador, agora.AddSeconds(4), CancellationToken.None);
            await _rodadas.TransicionarAsync(
                rodadaPrivadaId, NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Pronta,
                "Preparada.", operador, false, agora.AddSeconds(5), CancellationToken.None);
            await _rodadas.TransicionarAsync(
                rodadaPrivadaId, NeaLotoBingo.Dominio.Rodadas.EstadoRodada.Aberta,
                "Aberta.", operador, false, agora.AddSeconds(6), CancellationToken.None);

            Assert.False(await new RepositorioPainelPublicoPostgreSQL(
                _fonteDados, new RepositorioApuracaoPostgreSQL(_fonteDados))
                .EhRodadaPublicaAsync(rodadaPrivadaId, CancellationToken.None));

            Assert.False(string.IsNullOrWhiteSpace(conexaoSignalR.ConnectionId));
            var hubPublico = aplicacao.Services.GetRequiredService<IHubContext<HubPainelPublico>>();
            await hubPublico.Groups.AddToGroupAsync(
                conexaoSignalR.ConnectionId!,
                HubPainelPublico.Grupo(rodadaPrivadaId));

            await _repositorio.PersistirProximaBolaAsync(
                rodadaPrivadaId, 48, "outbox-sala-privada-bola",
                agora.AddSeconds(7), CancellationToken.None);

            var privadaPublicada = false;
            for (var tentativa = 0; tentativa < 100; tentativa++)
            {
                await using var conexaoOutbox = await _fonteDados.OpenConnectionAsync();
                await using var verificar = new NpgsqlCommand(
                    """
                    SELECT publicada_em_utc IS NOT NULL
                      FROM outbox_mensagens
                     WHERE agregado_id = @rodada
                       AND tipo_evento = 'BOLA_SORTEADA'
                    """, conexaoOutbox);
                verificar.Parameters.AddWithValue("rodada", rodadaPrivadaId);
                privadaPublicada = (bool)(await verificar.ExecuteScalarAsync() ?? false);
                if (privadaPublicada)
                    break;
                await Task.Delay(100);
            }

            Assert.True(privadaPublicada);
            await Task.Delay(250);
            Assert.DoesNotContain(
                notificacoes,
                item => item.GetProperty("rodadaId").GetGuid() == rodadaPrivadaId);
        }
        finally
        {
            await publicador.StopAsync(CancellationToken.None);
            await aplicacao.StopAsync();
        }
    }

    private static (Cartela90 Cartela, int NumeroDiferente) CriarCartelaComUmNumeroDiferente(
        Cartela90 original)
    {
        foreach (var posicao in original.Posicoes)
        {
            var faixa = Cartela90.ObterFaixaColuna(posicao.Coluna);
            for (var numero = faixa.Inicio; numero <= faixa.Fim; numero++)
            {
                if (numero == posicao.Numero
                    || original.Posicoes.Any(x => x.Numero == numero))
                    continue;

                var posicoes = original.Posicoes
                    .Select(x => x == posicao ? x with { Numero = numero } : x)
                    .ToArray();
                try
                {
                    return (new Cartela90(posicoes), numero);
                }
                catch (ArgumentException)
                {
                    // Tenta outra posição/faixa sem relaxar as invariantes da cartela.
                }
            }
        }

        throw new InvalidOperationException("Não foi possível gerar cartela de Consolação com 14 números em comum.");
    }

    [Fact]
    public async Task AgendamentoPodeSerCriadoReagendadoECanceladoComHistorico()
    {
        var agora = DateTimeOffset.UtcNow;
        var rodadaId = await _rodadas.CriarAsync("operador-agenda", agora, CancellationToken.None);
        var criado = await _agendamentos.CriarAsync(
            rodadaId, agora.AddHours(1), "operador-agenda", agora, CancellationToken.None);
        Assert.Equal("AGENDADO", criado.Estado);
        Assert.Equal(agora.AddHours(1).ToUnixTimeSeconds(),
            criado.ProgramadaParaUtc.ToUnixTimeSeconds());

        var reagendado = await _agendamentos.ReagendarAsync(
            rodadaId, agora.AddHours(2), "operador-agenda", agora.AddMinutes(1), CancellationToken.None);
        Assert.Equal("AGENDADO", reagendado.Estado);
        Assert.Equal(agora.AddHours(2).ToUnixTimeSeconds(),
            reagendado.ProgramadaParaUtc.ToUnixTimeSeconds());

        Assert.True(await _agendamentos.CancelarAsync(
            rodadaId, "operador-agenda", agora.AddMinutes(2), CancellationToken.None));
        var final = await _agendamentos.ObterPorRodadaAsync(rodadaId, CancellationToken.None);
        Assert.NotNull(final);
        Assert.Equal("CANCELADO", final.Estado);

        await using var conexao = await _fonteDados.OpenConnectionAsync();
        await using var comando = new NpgsqlCommand(
            "SELECT COUNT(*) FROM eventos_agendamento_rodada WHERE agendamento_id = @id", conexao);
        comando.Parameters.AddWithValue("id", criado.Id);
        Assert.Equal(3, Convert.ToInt32(await comando.ExecuteScalarAsync()));
    }

    [Fact]
    public async Task ReagendamentoECancelamentoConcorrentesSaoSerializados()
    {
        var agora = DateTimeOffset.UtcNow;
        var rodadaId = await _rodadas.CriarAsync("operador-concorrencia-agendamento", agora, CancellationToken.None);
        var criado = await _agendamentos.CriarAsync(
            rodadaId, agora.AddHours(1), "operador-concorrencia-agendamento", agora, CancellationToken.None);

        async Task<string> Reagendar()
        {
            try
            {
                await _agendamentos.ReagendarAsync(
                    rodadaId, agora.AddHours(2), "operador-concorrencia-agendamento",
                    agora.AddSeconds(1), CancellationToken.None);
                return "REAGENDADO";
            }
            catch (InvalidOperationException)
            {
                return "BLOQUEADO";
            }
        }

        async Task<string> Cancelar()
        {
            try
            {
                var cancelado = await _agendamentos.CancelarAsync(
                    rodadaId, "operador-concorrencia-agendamento",
                    agora.AddSeconds(1), CancellationToken.None);
                return cancelado ? "CANCELADO" : "NAO_ENCONTRADO";
            }
            catch (InvalidOperationException)
            {
                return "BLOQUEADO";
            }
        }

        var resultados = await Task.WhenAll(Reagendar(), Cancelar());
        Assert.Contains("CANCELADO", resultados);
        Assert.DoesNotContain("NAO_ENCONTRADO", resultados);
        Assert.All(resultados, resultado => Assert.Contains(
            resultado, new[] { "REAGENDADO", "CANCELADO", "BLOQUEADO" }));

        var final = await _agendamentos.ObterPorRodadaAsync(rodadaId, CancellationToken.None);
        Assert.NotNull(final);
        Assert.Equal("CANCELADO", final.Estado);
        if (resultados.Contains("REAGENDADO"))
            Assert.Equal(agora.AddHours(2).ToUnixTimeSeconds(), final.ProgramadaParaUtc.ToUnixTimeSeconds());

        await using var conexao = await _fonteDados.OpenConnectionAsync();
        await using var comando = new NpgsqlCommand(
            "SELECT COUNT(*) FROM eventos_agendamento_rodada WHERE agendamento_id = @id",
            conexao);
        comando.Parameters.AddWithValue("id", criado.Id);
        var eventosEsperados = 1 + resultados.Count(x => x is "REAGENDADO" or "CANCELADO");
        Assert.Equal(eventosEsperados, Convert.ToInt32(await comando.ExecuteScalarAsync()));
    }

    [Fact]
    public async Task DuasInstanciasNaoReservamMesmoAgendamento()
    {
        var agora = DateTimeOffset.UtcNow;
        var rodada1 = await _rodadas.CriarAsync("operador-lease-1", agora, CancellationToken.None);
        var rodada2 = await _rodadas.CriarAsync("operador-lease-2", agora, CancellationToken.None);
        await _agendamentos.CriarAsync(rodada1, agora.AddHours(1), "operador-lease-1", agora, CancellationToken.None);
        await _agendamentos.CriarAsync(rodada2, agora.AddHours(1), "operador-lease-2", agora, CancellationToken.None);

        await using (var conexao = await _fonteDados.OpenConnectionAsync())
        await using (var comando = new NpgsqlCommand(
            """
            UPDATE agendamentos_rodada
               SET programada_para_utc = @vencido
             WHERE rodada_id IN (@rodada1, @rodada2)
            """, conexao))
        {
            comando.Parameters.AddWithValue("vencido", agora.AddSeconds(-1));
            comando.Parameters.AddWithValue("rodada1", rodada1);
            comando.Parameters.AddWithValue("rodada2", rodada2);
            await comando.ExecuteNonQueryAsync();
        }

        var reservas = await Task.WhenAll(
            _agendamentos.ReservarVencidosAsync("trabalhador-a", 10, agora, TimeSpan.FromMinutes(1), CancellationToken.None),
            _agendamentos.ReservarVencidosAsync("trabalhador-b", 10, agora, TimeSpan.FromMinutes(1), CancellationToken.None));
        var ids = reservas.SelectMany(x => x).Select(x => x.Id).ToArray();
        Assert.Equal(2, ids.Length);
        Assert.Equal(2, ids.Distinct().Count());
    }

    [Fact]
    public async Task AgendadorRecuperaReservaComLeaseExpiradoAposReinicio()
    {
        var agora = DateTimeOffset.UtcNow;
        var rodadaId = await _rodadas.CriarAsync("operador-lease-expirado", agora, CancellationToken.None);
        var criado = await _agendamentos.CriarAsync(
            rodadaId, agora.AddHours(1), "operador-lease-expirado", agora, CancellationToken.None);

        await using (var conexao = await _fonteDados.OpenConnectionAsync())
        await using (var comando = new NpgsqlCommand(
            """
            UPDATE agendamentos_rodada
               SET programada_para_utc = @vencido,
                   estado = 'PROCESSANDO',
                   lease_por = 'trabalhador-que-caiu',
                   lease_ate_utc = @lease_expirado,
                   tentativas = 1
             WHERE id = @id
            """, conexao))
        {
            comando.Parameters.AddWithValue("vencido", agora.AddSeconds(-2));
            comando.Parameters.AddWithValue("lease_expirado", agora.AddSeconds(-1));
            comando.Parameters.AddWithValue("id", criado.Id);
            Assert.Equal(1, await comando.ExecuteNonQueryAsync());
        }

        var reservas = await _agendamentos.ReservarVencidosAsync(
            "trabalhador-recuperacao", 10, agora, TimeSpan.FromMinutes(1), CancellationToken.None);

        var reserva = Assert.Single(reservas);
        Assert.Equal(criado.Id, reserva.Id);
        Assert.Equal("trabalhador-recuperacao", reserva.ProprietarioLease);

        var recuperado = await _agendamentos.ObterPorRodadaAsync(rodadaId, CancellationToken.None);
        Assert.NotNull(recuperado);
        Assert.Equal("PROCESSANDO", recuperado.Estado);
        Assert.Equal(2, recuperado.Tentativas);
    }

    [Fact]
    public async Task TrabalhadorAbreRodadaAgendadaSemIniciarSorteio()
    {
        var agora = DateTimeOffset.UtcNow;
        var rodadaId = await _rodadas.CriarAsync("operador-worker", agora, CancellationToken.None);
        await _agendamentos.CriarAsync(
            rodadaId, agora.AddHours(1), "operador-worker", agora, CancellationToken.None);

        await using (var conexao = await _fonteDados.OpenConnectionAsync())
        await using (var comando = new NpgsqlCommand(
            "UPDATE agendamentos_rodada SET programada_para_utc = @vencido WHERE rodada_id = @rodada",
            conexao))
        {
            comando.Parameters.AddWithValue("vencido", agora.AddSeconds(-1));
            comando.Parameters.AddWithValue("rodada", rodadaId);
            await comando.ExecuteNonQueryAsync();
        }

        var trabalhador = new TrabalhadorAgendamentoRodadas(
            _agendamentos, _rodadas, NullLogger<TrabalhadorAgendamentoRodadas>.Instance);
        var quantidadeProcessada = await trabalhador.ProcessarAgendamentosVencidosUmaVezAsync(
            CancellationToken.None);

        Assert.Equal(1, quantidadeProcessada);
        Assert.Equal("ABERTA", await ObterEstadoAsync(rodadaId));
        Assert.Equal(0, await ContarBolasAsync(rodadaId));
        var agendamento = await _agendamentos.ObterPorRodadaAsync(rodadaId, CancellationToken.None);
        Assert.NotNull(agendamento);
        Assert.Equal("EXECUTADO", agendamento.Estado);
    }

    [Fact]
    public async Task AgendadorFinalizaRodadaAbertaQuandoProcessoCaiAntesDeConfirmarAgendamento()
    {
        var agora = DateTimeOffset.UtcNow;
        var rodadaId = await _rodadas.CriarAsync("operador-recuperacao-abertura", agora, CancellationToken.None);
        var criado = await _agendamentos.CriarAsync(
            rodadaId, agora.AddHours(1), "operador-recuperacao-abertura", agora, CancellationToken.None);

        await _rodadas.TransicionarAsync(
            rodadaId, EstadoRodada.Pronta, "Preparação do teste de recuperação.",
            "teste:recuperacao", false, agora, CancellationToken.None);
        await _rodadas.TransicionarAsync(
            rodadaId, EstadoRodada.Aberta, "Abertura antes da queda simulada.",
            "teste:recuperacao", false, agora, CancellationToken.None);

        // Simula queda do processo após ABERTA ser persistida, mas antes de EXECUTADO.
        await using (var conexao = await _fonteDados.OpenConnectionAsync())
        await using (var comando = new NpgsqlCommand(
            """
            UPDATE agendamentos_rodada
               SET programada_para_utc = @vencido,
                   estado = 'PROCESSANDO',
                   lease_por = 'trabalhador-que-caiu',
                   lease_ate_utc = @lease_expirado,
                   tentativas = 1
             WHERE id = @id
            """, conexao))
        {
            comando.Parameters.AddWithValue("vencido", agora.AddSeconds(-2));
            comando.Parameters.AddWithValue("lease_expirado", agora.AddSeconds(-1));
            comando.Parameters.AddWithValue("id", criado.Id);
            Assert.Equal(1, await comando.ExecuteNonQueryAsync());
        }

        var trabalhadorRecuperacao = new TrabalhadorAgendamentoRodadas(
            _agendamentos, _rodadas, NullLogger<TrabalhadorAgendamentoRodadas>.Instance);
        var processados = await trabalhadorRecuperacao.ProcessarAgendamentosVencidosUmaVezAsync(
            CancellationToken.None);

        Assert.Equal(1, processados);
        Assert.Equal("ABERTA", await ObterEstadoAsync(rodadaId));
        Assert.Equal(0, await ContarBolasAsync(rodadaId));
        var recuperado = await _agendamentos.ObterPorRodadaAsync(rodadaId, CancellationToken.None);
        Assert.NotNull(recuperado);
        Assert.Equal("EXECUTADO", recuperado.Estado);
        Assert.Equal(2, recuperado.Tentativas);
    }

    private async Task<Guid> CriarRodadaAsync(string estado, bool incluirDoisJogadores = true)
    {
        var id = Guid.NewGuid();
        await using var conexao = await _fonteDados.OpenConnectionAsync();
        await using var comando = new NpgsqlCommand(
            "INSERT INTO rodadas (id, estado) VALUES (@id, @estado)", conexao);
        comando.Parameters.AddWithValue("id", id);
        comando.Parameters.AddWithValue("estado", estado);
        await comando.ExecuteNonQueryAsync();
        if (incluirDoisJogadores)
        {
            await using (var participantes = new NpgsqlCommand(
                """
                INSERT INTO participantes_rodada
                    (rodada_id, usuario_sub, associado_por, associado_em_utc)
                VALUES
                    (@rodada, 'oidc|teste-jogador-1', 'oidc|teste-fixture', NOW()),
                    (@rodada, 'oidc|teste-jogador-2', 'oidc|teste-fixture', NOW())
                """, conexao))
            {
                participantes.Parameters.AddWithValue("rodada", id);
                await participantes.ExecuteNonQueryAsync();
            }
        }
        return id;
    }

    private async Task<int> ContarBolasAsync(Guid rodadaId)
    {
        await using var conexao = await _fonteDados.OpenConnectionAsync();
        await using var comando = new NpgsqlCommand(
            "SELECT COUNT(*) FROM bolas_sorteadas WHERE rodada_id = @id", conexao);
        comando.Parameters.AddWithValue("id", rodadaId);
        return Convert.ToInt32(await comando.ExecuteScalarAsync());
    }

    private async Task<int> ContarEventosRodadaAsync(Guid rodadaId)
    {
        await using var conexao = await _fonteDados.OpenConnectionAsync();
        await using var comando = new NpgsqlCommand(
            "SELECT COUNT(*) FROM eventos_rodada WHERE rodada_id = @id", conexao);
        comando.Parameters.AddWithValue("id", rodadaId);
        return Convert.ToInt32(await comando.ExecuteScalarAsync());
    }

    private async Task<int> ContarMensagensOutboxAsync(Guid rodadaId)
    {
        await using var conexao = await _fonteDados.OpenConnectionAsync();
        await using var comando = new NpgsqlCommand(
            "SELECT COUNT(*) FROM outbox_mensagens WHERE agregado_id = @id", conexao);
        comando.Parameters.AddWithValue("id", rodadaId);
        return Convert.ToInt32(await comando.ExecuteScalarAsync());
    }

    private async Task<string> ObterEstadoAsync(Guid rodadaId)
    {
        await using var conexao = await _fonteDados.OpenConnectionAsync();
        await using var comando = new NpgsqlCommand(
            "SELECT estado FROM rodadas WHERE id = @id", conexao);
        comando.Parameters.AddWithValue("id", rodadaId);
        return (string)(await comando.ExecuteScalarAsync())!;
    }

    [Fact]
    public async Task ListagemAgendamentosFiltraEAplicaPaginacaoComTotalConsistente()
    {
        var agora = DateTimeOffset.UtcNow;
        var rodada1 = await _rodadas.CriarAsync("operador-lista-agenda-1", agora, CancellationToken.None);
        var rodada2 = await _rodadas.CriarAsync("operador-lista-agenda-2", agora, CancellationToken.None);
        var rodada3 = await _rodadas.CriarAsync("operador-lista-agenda-3", agora, CancellationToken.None);

        await _agendamentos.CriarAsync(
            rodada1, agora.AddHours(3), "operador-lista-agenda-1", agora, CancellationToken.None);
        await _agendamentos.CriarAsync(
            rodada2, agora.AddHours(3).AddSeconds(1), "operador-lista-agenda-2", agora, CancellationToken.None);
        await _agendamentos.CriarAsync(
            rodada3, agora.AddHours(3).AddSeconds(2), "operador-lista-agenda-3", agora, CancellationToken.None);
        await _agendamentos.CancelarAsync(
            rodada3, "operador-lista-agenda-3", agora.AddSeconds(1), CancellationToken.None);

        var inicio = agora.AddHours(3).AddSeconds(-1);
        var fim = agora.AddHours(3).AddSeconds(3);
        var primeiraPagina = await _agendamentos.ListarAsync(
            "AGENDADO", inicio, fim, 1, 1, CancellationToken.None);
        var segundaPagina = await _agendamentos.ListarAsync(
            "AGENDADO", inicio, fim, 2, 1, CancellationToken.None);

        Assert.Equal(2, primeiraPagina.Total);
        Assert.Equal(1, primeiraPagina.Pagina);
        Assert.Equal(1, primeiraPagina.Tamanho);
        Assert.Single(primeiraPagina.Itens);
        Assert.Equal(rodada1, primeiraPagina.Itens[0].RodadaId);

        Assert.Equal(2, segundaPagina.Total);
        Assert.Equal(2, segundaPagina.Pagina);
        Assert.Single(segundaPagina.Itens);
        Assert.Equal(rodada2, segundaPagina.Itens[0].RodadaId);
    }


}

