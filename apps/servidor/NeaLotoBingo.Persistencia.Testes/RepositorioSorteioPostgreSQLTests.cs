using NeaLotoBingo.Persistencia.PostgreSQL;
using Npgsql;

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

    public async Task InitializeAsync()
    {
        _fonteDados = NpgsqlDataSource.Create(_connectionString);
        _repositorio = new RepositorioSorteioPostgreSQL(_fonteDados);

        await using var conexao = await _fonteDados.OpenConnectionAsync();
        foreach (var migrationPath in Directory.GetFiles(AppContext.BaseDirectory, "*.sql").Order())
        {
            var migration = await File.ReadAllTextAsync(migrationPath);
            await using var comando = new NpgsqlCommand(migration, conexao);
            await comando.ExecuteNonQueryAsync();
        }
    }

    public async Task DisposeAsync()
    {
        await _fonteDados.DisposeAsync();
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

    private async Task<Guid> CriarRodadaAsync(string estado)
    {
        var id = Guid.NewGuid();
        await using var conexao = await _fonteDados.OpenConnectionAsync();
        await using var comando = new NpgsqlCommand(
            "INSERT INTO rodadas (id, estado) VALUES (@id, @estado)", conexao);
        comando.Parameters.AddWithValue("id", id);
        comando.Parameters.AddWithValue("estado", estado);
        await comando.ExecuteNonQueryAsync();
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
}
