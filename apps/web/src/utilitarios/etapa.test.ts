import { describe, expect, it } from "vitest";
import {
  obterMensagemSituacaoEtapa,
  obterSituacaoEtapaExibicao,
  obterTextoSituacaoEtapa
} from "./etapa";

describe("situação visual das etapas de premiação", () => {
  it("mostra etapa encerrada com ganhador como concluída", () => {
    const situacao = obterSituacaoEtapaExibicao("ENCERRADA", 1);
    expect(situacao).toBe("CONCLUIDA");
    expect(obterTextoSituacaoEtapa(situacao)).toBe("Concluída");
  });

  it("mostra etapa encerrada sem ganhador como sem ganhador", () => {
    const situacao = obterSituacaoEtapaExibicao("ENCERRADA", 0);
    expect(situacao).toBe("SEM_GANHADOR");
    expect(obterMensagemSituacaoEtapa(situacao)).toBe("Não houve ganhador nesta etapa.");
  });

  it("reconhece rodada concluída sem ganhador em dados anteriores", () => {
    expect(obterSituacaoEtapaExibicao("ABERTA", 0, "CONCLUIDA")).toBe("SEM_GANHADOR");
  });

  it("prioriza cancelamento da rodada", () => {
    const situacao = obterSituacaoEtapaExibicao("ABERTA", 0, "CANCELADA");
    expect(situacao).toBe("CANCELADA");
    expect(obterTextoSituacaoEtapa(situacao)).toBe("Cancelada");
  });

  it("mantém etapa sem resultado em andamento", () => {
    expect(obterSituacaoEtapaExibicao("ABERTA", 0, "SORTEANDO")).toBe("EM_ANDAMENTO");
  });
});
