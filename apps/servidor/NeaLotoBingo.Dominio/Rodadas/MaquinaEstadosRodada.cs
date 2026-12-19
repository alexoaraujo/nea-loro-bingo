namespace NeaLotoBingo.Dominio.Rodadas;

/// <summary>
/// Valida transições de estado no domínio. A persistência concorrente e a auditoria
/// definitiva deverão ocorrer na mesma transação do repositório PostgreSQL.
/// </summary>
public static class MaquinaEstadosRodada
{
    public static TransicaoRodada Transitar(
        Guid rodadaId,
        EstadoRodada estadoAtual,
        EstadoRodada proximoEstado,
        string motivo,
        bool cancelamentoAutorizado = false,
        DateTimeOffset? agoraUtc = null)
    {
        if (rodadaId == Guid.Empty)
            throw new ArgumentException("O identificador da rodada é obrigatório.", nameof(rodadaId));
        if (string.IsNullOrWhiteSpace(motivo))
            throw new ArgumentException("O motivo da transição é obrigatório.", nameof(motivo));
        if (!Enum.IsDefined(estadoAtual) || !Enum.IsDefined(proximoEstado))
            throw new ArgumentOutOfRangeException(nameof(proximoEstado), "Estado de rodada inválido.");
        if (estadoAtual == proximoEstado)
            throw new InvalidOperationException("A rodada já está no estado solicitado.");

        var permitido = estadoAtual switch
        {
            EstadoRodada.Rascunho => proximoEstado == EstadoRodada.Pronta,
            EstadoRodada.Pronta => proximoEstado is EstadoRodada.Aberta or EstadoRodada.Cancelada,
            EstadoRodada.Aberta => proximoEstado is EstadoRodada.Pausada or EstadoRodada.Sorteando or EstadoRodada.Cancelada,
            EstadoRodada.Pausada => proximoEstado is EstadoRodada.Aberta or EstadoRodada.Cancelada,
            EstadoRodada.Sorteando => proximoEstado is EstadoRodada.Pausada or EstadoRodada.Finalizando or EstadoRodada.Cancelada,
            EstadoRodada.Finalizando => proximoEstado == EstadoRodada.Concluida,
            _ => false
        };

        if (!permitido)
            throw new InvalidOperationException($"Transição não permitida: {estadoAtual} -> {proximoEstado}.");

        if (proximoEstado == EstadoRodada.Cancelada && !cancelamentoAutorizado)
            throw new UnauthorizedAccessException("O cancelamento exige autorização explícita.");

        return new TransicaoRodada(
            rodadaId,
            estadoAtual,
            proximoEstado,
            agoraUtc ?? DateTimeOffset.UtcNow,
            motivo.Trim());
    }
}
