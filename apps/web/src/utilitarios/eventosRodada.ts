import type { EventoRodada } from "../modelos";

/**
 * Mescla páginas recuperadas da API com o estado já exibido.
 * eventoId é a chave idempotente: reentregas não duplicam nem alteram
 * um evento previamente aceito. A ordenação final usa a sequência persistida.
 */
export function mesclarEventosRodada(
  atuais: readonly EventoRodada[],
  recebidos: readonly EventoRodada[]
): EventoRodada[] {
  const porId = new Map<string, EventoRodada>();

  for (const evento of atuais) {
    if (!porId.has(evento.eventoId))
      porId.set(evento.eventoId, evento);
  }

  for (const evento of recebidos) {
    if (!porId.has(evento.eventoId))
      porId.set(evento.eventoId, evento);
  }

  return [...porId.values()].sort((a, b) => a.sequencia - b.sequencia);
}

/** Impede loop infinito se a API repetir uma página sem avançar o cursor. */
export function deveBuscarProximaPagina(
  quantidadeEventos: number,
  cursorAtual: number,
  ultimaSequencia: number
): boolean {
  return quantidadeEventos === 200 && ultimaSequencia > cursorAtual;
}
