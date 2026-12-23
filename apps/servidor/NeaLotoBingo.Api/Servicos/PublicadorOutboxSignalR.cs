using System.Diagnostics;
using System.Text.Json;
using Microsoft.AspNetCore.SignalR;
using NeaLotoBingo.Api.TempoReal;
using NeaLotoBingo.Persistencia.PostgreSQL.Outbox;
using NeaLotoBingo.Persistencia.PostgreSQL;
using Npgsql;

namespace NeaLotoBingo.Api.Servicos;

/// <summary>
/// Publica eventos da Outbox somente para os usuários ativos associados à rodada.
/// Entrega pelo menos uma vez: o cliente deve deduplicar pelo identificador do evento.
/// </summary>
public sealed class PublicadorOutboxSignalR(
    NpgsqlDataSource fonteDados,
    IHubContext<HubBingo> hub,
    IHubContext<HubPainelPublico> hubPainelPublico,
    RepositorioParticipacaoRodadaPostgreSQL participacoes,
    RepositorioPainelPublicoPostgreSQL painelPublico,
    ILogger<PublicadorOutboxSignalR> logger) : BackgroundService
{
    private readonly RepositorioOutboxPostgreSQL _repositorio = new(fonteDados);
    private readonly string _identificadorPublicador =
        $"nea-api-{Environment.MachineName}-{Guid.NewGuid():N}";

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var lote = await _repositorio.ReservarLoteAsync(
                    _identificadorPublicador,
                    limite: 5,
                    duracaoReserva: TimeSpan.FromMinutes(10),
                    DateTimeOffset.UtcNow,
                    stoppingToken);

                if (lote.Count == 0)
                {
                    await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
                    continue;
                }

                foreach (var mensagem in lote)
                {
                    stoppingToken.ThrowIfCancellationRequested();
                    await PublicarAsync(mensagem, stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception erro)
            {
                logger.LogError(erro, "Falha no ciclo de publicação da Outbox.");
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }
    }

    private async Task PublicarAsync(OutboxMensagem mensagem, CancellationToken cancellationToken)
    {
        var inicioTimestamp = MetricasOutbox.IniciarTentativa(mensagem.TipoEvento);
        try
        {
            using var documento = JsonDocument.Parse(mensagem.ConteudoJson);
            var conteudo = documento.RootElement.Clone();
            var eventoId = conteudo.TryGetProperty("evento_id", out var identificadorEvento)
                && identificadorEvento.TryGetGuid(out var guidEvento)
                    ? guidEvento
                    : mensagem.Id;

            var destinatarios = await participacoes.ObterUsuariosAtivosAsync(
                mensagem.AgregadoId, cancellationToken);
            var rodadaPublica = await painelPublico.EhRodadaPublicaAsync(
                mensagem.AgregadoId, cancellationToken);

            if (destinatarios.Count == 0 && !rodadaPublica)
            {
                await _repositorio.AdiarSemDestinatariosAsync(
                    mensagem.Id, _identificadorPublicador,
                    DateTimeOffset.UtcNow, TimeSpan.FromSeconds(5), cancellationToken);
                MetricasOutbox.AdiarSemDestinatarios(mensagem.TipoEvento);
                logger.LogInformation(
                    "Mensagem Outbox {MensagemId} adiada: rodada {RodadaId} sem destinatários ativos.",
                    mensagem.Id, mensagem.AgregadoId);
                return;
            }

            if (destinatarios.Count > 0)
            {
                await hub.Clients.Users(destinatarios)
                    .SendAsync("EventoRodada", new
                    {
                        eventoId,
                        mensagemOutboxId = mensagem.Id,
                        rodadaId = mensagem.AgregadoId,
                        tipoEvento = mensagem.TipoEvento,
                        criadoEmUtc = mensagem.CriadaEmUtc,
                        conteudo
                    }, cancellationToken);
            }

            if (rodadaPublica && HubPainelPublico.EventoVisivelNoPainel(mensagem.TipoEvento))
            {
                // Notificação sem payload de jogador; o painel busca o estado público
                // pelo endpoint HTTP já filtrado para salas públicas.
                await hubPainelPublico.Clients.Group(HubPainelPublico.Grupo(mensagem.AgregadoId))
                    .SendAsync("PainelAtualizado", new
                    {
                        mensagemOutboxId = mensagem.Id,
                        rodadaId = mensagem.AgregadoId,
                        tipoEvento = mensagem.TipoEvento,
                        criadoEmUtc = mensagem.CriadaEmUtc
                    }, cancellationToken);
            }

            var confirmado = await _repositorio.MarcarPublicadaAsync(
                mensagem.Id, _identificadorPublicador,
                DateTimeOffset.UtcNow, cancellationToken);

            if (!confirmado)
            {
                MetricasOutbox.RegistrarAckPerdido(mensagem.TipoEvento);
                logger.LogWarning(
                    "A mensagem {MensagemId} foi enviada, mas a reserva não pôde ser confirmada. Pode ocorrer duplicidade.",
                    mensagem.Id);
                return;
            }

            MetricasOutbox.Confirmar(mensagem.TipoEvento, inicioTimestamp);
            logger.LogInformation(
                "Mensagem Outbox {MensagemId} publicada e confirmada. Tipo {TipoEvento}; rodada {RodadaId}; tentativas {Tentativas}; duraçãoMs {DuracaoMs:F2}.",
                mensagem.Id, mensagem.TipoEvento, mensagem.AgregadoId,
                mensagem.Tentativas, Stopwatch.GetElapsedTime(inicioTimestamp).TotalMilliseconds);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception erro)
        {
            MetricasOutbox.RegistrarFalha(mensagem.TipoEvento);
            logger.LogError(erro,
                "Falha ao publicar mensagem Outbox {MensagemId}. Tipo {TipoEvento}; rodada {RodadaId}; tentativa {Tentativas}.",
                mensagem.Id, mensagem.TipoEvento, mensagem.AgregadoId, mensagem.Tentativas);
            try
            {
                await _repositorio.RegistrarFalhaAsync(
                    mensagem.Id, _identificadorPublicador,
                    erro.Message, cancellationToken);
            }
            catch (Exception falhaRegistro)
            {
                logger.LogError(falhaRegistro,
                    "Não foi possível registrar a falha da mensagem {MensagemId}. A reserva expirará automaticamente.",
                    mensagem.Id);
            }

            var segundos = Math.Min(60, Math.Pow(2, Math.Min(mensagem.Tentativas, 6)));
            await Task.Delay(TimeSpan.FromSeconds(segundos), cancellationToken);
        }
    }
}
