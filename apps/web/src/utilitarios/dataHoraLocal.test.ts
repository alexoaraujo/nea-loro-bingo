declare const process: { env: { TZ?: string } };

import { afterEach, describe, expect, it } from "vitest";
import { converterDataHoraLocalParaUtc } from "./dataHoraLocal";

const fusoOriginal = process.env.TZ;

afterEach(() => {
  if (fusoOriginal === undefined) delete process.env.TZ;
  else process.env.TZ = fusoOriginal;
});

describe("converterDataHoraLocalParaUtc", () => {
  it("converte horário local sem horário de verão", () => {
    process.env.TZ = "America/Sao_Paulo";
    expect(converterDataHoraLocalParaUtc("2026-12-20T10:00")).toBe("2026-12-20T13:00:00.000Z");
  });

  it("rejeita horário inexistente na entrada do horário de verão", () => {
    process.env.TZ = "America/New_York";
    expect(() => converterDataHoraLocalParaUtc("2026-03-08T02:30")).toThrow(/não existe/);
  });

  it("rejeita horário duplicado na saída do horário de verão", () => {
    process.env.TZ = "America/New_York";
    expect(() => converterDataHoraLocalParaUtc("2026-11-01T01:30")).toThrow(/ambíguo/);
  });

  it("converte horário não ambíguo após a transição", () => {
    process.env.TZ = "America/New_York";
    expect(converterDataHoraLocalParaUtc("2026-11-01T02:30")).toBe("2026-11-01T07:30:00.000Z");
  });
});
