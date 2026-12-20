import { expect, test } from "@playwright/test";

function criarAgendamento(indice: number) {
  const instante = new Date(Date.UTC(2026, 11, 20, 13, indice, 0));
  return {
    id: `agenda-${indice}`,
    rodadaId: `000000${String(indice).padStart(2, "0")}-0000-4000-8000-000000000000`,
    programadaParaUtc: instante.toISOString(),
    estado: "AGENDADO",
    criadoPorSub: "oidc|operador-e2e",
    criadoEmUtc: "2026-12-20T12:00:00.000Z",
    atualizadoEmUtc: "2026-12-20T12:00:00.000Z",
    processadoEmUtc: null,
    tentativas: 0,
    ultimaFalha: null
  };
}

test.beforeEach(async ({ page }) => {
  await page.route("**/api/v1/salas", async (rota) => {
    await rota.fulfill({
      status: 200,
      contentType: "application/json",
      body: JSON.stringify({ salas: [] })
    });
  });

  await page.route("**/api/v1/agendamentos**", async (rota) => {
    const consulta = new URL(rota.request().url()).searchParams;
    const pagina = Number(consulta.get("pagina") ?? "1");
    const tamanho = Number(consulta.get("tamanho") ?? "10");
    const todos = Array.from({ length: 12 }, (_, indice) => criarAgendamento(indice + 1));
    const itens = todos.slice((pagina - 1) * tamanho, pagina * tamanho);
    await rota.fulfill({
      status: 200,
      contentType: "application/json",
      body: JSON.stringify({ itens, pagina, tamanho, total: todos.length })
    });
  });
});

test("carrega a lista automaticamente e navega entre páginas", async ({ page }) => {
  await page.goto("http://127.0.0.1:4173/e2e/operador.html");

  await expect(page.getByText("Agendamentos programados")).toBeVisible();
  await expect(page.getByText("Rodada 00000001")).toBeVisible();
  await expect(page.getByText("Página 1 de 2 · 12 registro(s)")).toBeVisible();

  await page.getByRole("button", { name: "Próxima" }).click();
  await expect(page.getByText("Rodada 00000011")).toBeVisible();
  await expect(page.getByText("Rodada 00000001")).toHaveCount(0);
  await expect(page.getByText("Página 2 de 2 · 12 registro(s)")).toBeVisible();
});

test("converte filtros de data/hora de São Paulo para UTC e envia o estado", async ({ page }) => {
  const consultas: URL[] = [];
  page.on("request", (requisicao) => {
    if (requisicao.url().includes("/api/v1/agendamentos")) {
      consultas.push(new URL(requisicao.url()));
    }
  });

  await page.goto("http://127.0.0.1:4173/e2e/operador.html");
  await expect(page.getByText("Rodada 00000001")).toBeVisible();

  await page.getByLabel("Estado").selectOption("AGENDADO");
  await page.getByLabel("De", { exact: true }).fill("2026-12-20T10:00");
  await page.getByLabel("Até", { exact: true }).fill("2026-12-20T11:00");
  await page.getByRole("button", { name: "Consultar agendamentos" }).click();

  await expect.poll(() => consultas.length).toBeGreaterThanOrEqual(2);
  const consulta = consultas.at(-1)!.searchParams;
  expect(consulta.get("estado")).toBe("AGENDADO");
  expect(consulta.get("de")).toBe("2026-12-20T13:00:00.000Z");
  expect(consulta.get("ate")).toBe("2026-12-20T14:00:00.000Z");
  expect(consulta.get("pagina")).toBe("1");
  expect(consulta.get("tamanho")).toBe("10");
});
