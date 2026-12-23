import { describe, expect, it } from "vitest";
import type { EventoRodada } from "../modelos";
import { mesclarEventosRodada } from "./eventosRodada";

function criarEvento(
  eventoId: string,
  sequencia: number,
  numeroBola: number | null = null
): EventoRodada {
  return {
    eventoId,
    rodadaId: "rodada-e2e",
    sequencia,
    tipoEvento: numeroBola === null ? "ESTADO_RODADA_ALTERADO" : "BOLA_SORTEADA",
    estadoAnterior: null,
    estadoNovo: "ABERTA",
    motivo: "teste de idempotência",
    atorReferencia: "teste",
    ocorridoEmUtc: "2026-12-23T00:00:00.000Z",
    numeroBola,
    sequenciaBola: numeroBola === null ? null : sequencia
  };
}

describe("mesclarEventosRodada", () => {
  it("não duplica eventos reentregues após reconexão ou ACK perdido", () => {
    const evento1 = criarEvento("evento-1", 1, 11);
    const evento2 = criarEvento("evento-2", 2, 22);
    const evento3 = criarEvento("evento-3", 3, 33);

    const primeiraCarga = mesclarEventosRodada([], [evento2, evento1]);
    const aposReentrega = mesclarEventosRodada(
      primeiraCarga,
      [evento1, evento2, evento3, evento2]
    );

    expect(aposReentrega).toEqual([evento1, evento2, evento3]);
    expect(new Set(aposReentrega.map(evento => evento.eventoId)).size)
      .toBe(aposReentrega.length);
    expect(mesclarEventosRodada(aposReentrega, [evento1, evento2, evento3]))
      .toEqual(aposReentrega);
  });

  it("preserva o primeiro payload aceito para um evento imutável", () => {
    const original = criarEvento("evento-imutavel", 7, 42);
    const divergente = { ...original, numeroBola: 90 };

    expect(mesclarEventosRodada([original], [divergente]))
      .toEqual([original]);
  });

  it("ordena por sequência persistida mesmo quando páginas chegam fora de ordem", () => {
    const eventos = [
      criarEvento("evento-3", 3, 33),
      criarEvento("evento-1", 1, 11),
      criarEvento("evento-2", 2, 22)
    ];

    expect(mesclarEventosRodada([], eventos).map(evento => evento.sequencia))
      .toEqual([1, 2, 3]);
  });
});
