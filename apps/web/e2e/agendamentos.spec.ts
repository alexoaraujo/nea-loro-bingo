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


function dataHoraLocalParaInput(data: Date): string {
  // O contexto Playwright usa America/Sao_Paulo, mas o processo Node do runner
  // pode estar em UTC. Formata explicitamente no mesmo fuso do navegador.
  const partes = new Intl.DateTimeFormat("en-CA", {
    timeZone: "America/Sao_Paulo",
    year: "numeric",
    month: "2-digit",
    day: "2-digit",
    hour: "2-digit",
    minute: "2-digit",
    hourCycle: "h23"
  }).formatToParts(data);
  const valor = (tipo: string) => partes.find((parte) => parte.type === tipo)?.value ?? "";
  return `${valor("year")}-${valor("month")}-${valor("day")}T${valor("hour")}:${valor("minute")}`;
}

test("cria, reagenda e cancela agendamento pelo painel do operador", async ({ page }) => {
  // Datas relativas ao relógio do runner: o teste não pode depender de um
  // horário fixo que eventualmente já esteja no passado quando o CI executar.
  const instanteInicial = new Date(Date.now() + 2 * 60 * 60 * 1000);
  instanteInicial.setSeconds(0, 0);
  const instanteReagendado = new Date(instanteInicial.getTime() + 60 * 60 * 1000);
  const rodadaId = "00000000-0000-4000-8000-000000000099";
  const salaId = "00000000-0000-4000-8000-000000000098";
  let agendamento: ReturnType<typeof criarAgendamento> | null = null;
  const chamadas: { metodo: string; corpo?: { programadaPara?: string } }[] = [];

  await page.route("**/api/v1/salas", async (rota) => {
    await rota.fulfill({
      status: 200,
      contentType: "application/json",
      body: JSON.stringify({
        salas: [{
          id: salaId,
          codigo: "E2E001",
          nome: "Sala E2E",
          descricao: null,
          tipoAcesso: "PUBLICA",
          estado: "ATIVA",
          capacidadeJogadores: 10,
          criadaEmUtc: "2026-12-20T12:00:00.000Z"
        }]
      })
    });
  });

  await page.route(`**/api/v1/salas/${salaId}/rodadas`, async (rota) => {
    await rota.fulfill({
      status: 200,
      contentType: "application/json",
      body: JSON.stringify({
        rodadas: [{
          id: rodadaId,
          estado: "PRONTA",
          criadaEmUtc: "2026-12-20T12:00:00.000Z"
        }]
      })
    });
  });

  await page.route(`**/api/v1/rodadas/${rodadaId}/premiacao`, async (rota) => {
    await rota.fulfill({
      status: 200,
      contentType: "application/json",
      body: JSON.stringify({
        quadraHabilitada: false,
        duplaLinhaHabilitada: false,
        bingoConsolacaoHabilitado: false,
        limiteAcumuladoEmBolas: 40,
        congelada: false,
        configuradaEmUtc: "2026-12-20T12:00:00.000Z"
      })
    });
  });

  await page.route(`**/api/v1/rodadas/${rodadaId}/agendamento`, async (rota) => {
    const metodo = rota.request().method();
    let corpo: { programadaPara?: string } | undefined;
    if (metodo === "POST" || metodo === "PUT") {
      corpo = rota.request().postDataJSON() as { programadaPara?: string };
    }
    chamadas.push({ metodo, corpo });

    if (metodo === "GET" && !agendamento) {
      await rota.fulfill({ status: 404, contentType: "application/json", body: JSON.stringify({ erro: "Não encontrado" }) });
      return;
    }
    if (metodo === "POST" || metodo === "PUT") {
      const instante = corpo?.programadaPara ?? "2026-12-22T13:00:00.000Z";
      agendamento = {
        ...criarAgendamento(99),
        id: "agenda-crud-e2e",
        rodadaId,
        programadaParaUtc: instante,
        estado: "AGENDADO"
      };
      await rota.fulfill({ status: 200, contentType: "application/json", body: JSON.stringify(agendamento) });
      return;
    }
    if (metodo === "DELETE") {
      agendamento = agendamento ? { ...agendamento, estado: "CANCELADO" } : null;
      await rota.fulfill({ status: 204, body: "" });
      return;
    }
    await rota.fulfill({ status: 405, body: "" });
  });

  await page.goto("http://127.0.0.1:4173/e2e/operador.html");
  const consultaInicial = page.waitForResponse((resposta) =>
    resposta.url().includes(`/api/v1/rodadas/${rodadaId}/agendamento`)
      && resposta.request().method() === "GET"
  );
  await page.getByRole("button", { name: "Listar rodadas" }).click();
  await consultaInicial;
  await expect(page.getByText("Agendamento de abertura")).toBeVisible();
  await page.getByLabel("Data e hora local", { exact: true }).fill(dataHoraLocalParaInput(instanteInicial));
  await expect(page.getByRole("button", { name: "Agendar abertura" })).toBeEnabled();
  await page.getByRole("button", { name: "Agendar abertura" }).click();
  const secaoAgendamento = page.getByRole("region", { name: "Agendamento da rodada" });
  await expect(secaoAgendamento.getByText(/AGENDADO/)).toBeVisible();

  await page.getByLabel("Data e hora local", { exact: true }).fill(dataHoraLocalParaInput(instanteReagendado));
  await page.getByRole("button", { name: "Reagendar" }).click();
  await expect(secaoAgendamento.getByText(/AGENDADO/)).toBeVisible();

  page.on("dialog", async (dialog) => { await dialog.accept(); });
  await page.getByRole("button", { name: "Cancelar agendamento" }).click();
  await expect(secaoAgendamento.getByText(/CANCELADO/)).toBeVisible();

  expect(chamadas.map((x) => x.metodo)).toEqual(["GET", "POST", "PUT", "DELETE"]);
  expect(chamadas[1].corpo?.programadaPara).toBe(instanteInicial.toISOString());
  expect(chamadas[2].corpo?.programadaPara).toBe(instanteReagendado.toISOString());
});
