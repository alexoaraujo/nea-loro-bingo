import { afterEach, describe, expect, it, vi } from "vitest";
import { listarAgendamentos } from "./cliente";

afterEach(() => {
  vi.unstubAllGlobals();
});

describe("cliente HTTP da listagem de agendamentos", () => {
  it("envia filtros, paginação e token e devolve o resultado", async () => {
    const resposta = {
      itens: [],
      pagina: 2,
      tamanho: 10,
      total: 17
    };
    const fetchMock = vi.fn().mockResolvedValue(new Response(
      JSON.stringify(resposta),
      { status: 200, headers: { "Content-Type": "application/json" } }
    ));
    vi.stubGlobal("fetch", fetchMock);

    const resultado = await listarAgendamentos("token-operador", {
      estado: "AGENDADO",
      de: "2026-12-20T10:00:00.000Z",
      ate: "2026-12-21T10:00:00.000Z",
      pagina: 2,
      tamanho: 10
    });

    expect(resultado).toEqual(resposta);
    const [url, opcoes] = fetchMock.mock.calls[0] as [string, RequestInit];
    const consulta = new URL(url, "https://nea-loto.test").searchParams;
    expect(url).toContain("/api/v1/agendamentos?");
    expect(consulta.get("estado")).toBe("AGENDADO");
    expect(consulta.get("de")).toBe("2026-12-20T10:00:00.000Z");
    expect(consulta.get("ate")).toBe("2026-12-21T10:00:00.000Z");
    expect(consulta.get("pagina")).toBe("2");
    expect(consulta.get("tamanho")).toBe("10");
    expect(new Headers(opcoes.headers).get("Authorization")).toBe("Bearer token-operador");
  });

  it("omite filtros opcionais vazios e mantém paginação", async () => {
    const fetchMock = vi.fn().mockResolvedValue(new Response(
      JSON.stringify({ itens: [], pagina: 1, tamanho: 20, total: 0 }),
      { status: 200, headers: { "Content-Type": "application/json" } }
    ));
    vi.stubGlobal("fetch", fetchMock);

    await listarAgendamentos("token", {
      pagina: 1,
      tamanho: 20
    });

    const [url] = fetchMock.mock.calls[0] as [string];
    const consulta = new URL(url, "https://nea-loto.test").searchParams;
    expect(consulta.get("pagina")).toBe("1");
    expect(consulta.get("tamanho")).toBe("20");
    expect(consulta.has("estado")).toBe(false);
    expect(consulta.has("de")).toBe(false);
    expect(consulta.has("ate")).toBe(false);
  });

  it("preserva o status e o detalhe do erro HTTP", async () => {
    vi.stubGlobal("fetch", vi.fn().mockResolvedValue(new Response(
      "Acesso negado",
      { status: 403 }
    )));

    await expect(listarAgendamentos("token", {
      pagina: 1,
      tamanho: 20
    })).rejects.toThrow("HTTP 403: Acesso negado");
  });
});
