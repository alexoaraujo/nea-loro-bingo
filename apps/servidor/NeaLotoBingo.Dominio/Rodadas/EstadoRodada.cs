namespace NeaLotoBingo.Dominio.Rodadas;

/// <summary>Estados explícitos do ciclo de vida de uma rodada Loto de 90 bolas.</summary>
public enum EstadoRodada
{
    Rascunho,
    Pronta,
    Aberta,
    Pausada,
    Sorteando,
    Finalizando,
    Concluida,
    Cancelada
}
