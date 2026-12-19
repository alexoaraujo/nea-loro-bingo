import { describe, expect, it } from "vitest";
import { obterChavePosicao, obterLinhasCompactas } from "./cartela";

describe("apresentação compacta 3x5", () => {
  it("mantém os mesmos 15 números em três linhas de cinco", () => {
    const numeros = Array.from({ length: 15 }, (_, indice) => indice + 1);
    expect(obterLinhasCompactas(numeros)).toEqual([
      [1, 2, 3, 4, 5],
      [6, 7, 8, 9, 10],
      [11, 12, 13, 14, 15]
    ]);
  });

  it("rejeita cartela com quantidade diferente de quinze números", () => {
    expect(() => obterLinhasCompactas([1, 2, 3])).toThrow(
      "A apresentação compacta exige exatamente 15 números."
    );
  });

  it("gera chave estável para coordenada da matriz", () => {
    expect(obterChavePosicao(2, 8)).toBe("2-8");
  });
});
