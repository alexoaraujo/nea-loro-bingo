import AxeBuilder from "@axe-core/playwright";
import { expect, test } from "@playwright/test";

test.beforeEach(async ({ page }) => {
  await page.route("**/api/v1/salas", async (rota) => {
    await rota.fulfill({
      status: 200,
      contentType: "application/json",
      body: JSON.stringify({ salas: [] })
    });
  });

  await page.route("**/api/v1/agendamentos**", async (rota) => {
    await rota.fulfill({
      status: 200,
      contentType: "application/json",
      body: JSON.stringify({ itens: [], pagina: 1, tamanho: 10, total: 0 })
    });
  });
});

test("painel do operador atende verificações automatizadas WCAG 2.1 AA", async ({ page }) => {
  await page.goto("http://127.0.0.1:4173/e2e/operador.html");
  await expect(page.getByRole("heading", { name: "Salas e rodadas" })).toBeVisible();

  const resultado = await new AxeBuilder({ page })
    .withTags(["wcag2a", "wcag2aa", "wcag21a", "wcag21aa"])
    .analyze();

  expect(
    resultado.violations.map((violacao) => ({
      id: violacao.id,
      impacto: violacao.impact,
      descricao: violacao.description,
      elementos: violacao.nodes.map((no) => no.target)
    }))
  ).toEqual([]);
});

test("painel não cria rolagem horizontal em larguras mobile, tablet e desktop", async ({ page }) => {
  await page.goto("http://127.0.0.1:4173/e2e/operador.html");
  await expect(page.getByRole("heading", { name: "Salas e rodadas" })).toBeVisible();

  for (const viewport of [
    { width: 320, height: 740 },
    { width: 375, height: 812 },
    { width: 768, height: 1024 },
    { width: 1280, height: 900 }
  ]) {
    await page.setViewportSize(viewport);
    const semRolagemHorizontal = await page.evaluate(() =>
      document.documentElement.scrollWidth <= window.innerWidth
    );
    expect(
      semRolagemHorizontal,
      `rolagem horizontal indevida no viewport ${viewport.width}x${viewport.height}`
    ).toBe(true);
    await expect(page.getByRole("button", { name: "Criar sala" })).toBeVisible();
    await expect(page.getByLabel("De", { exact: true })).toBeVisible();
    await expect(page.getByLabel("Até", { exact: true })).toBeVisible();
    await expect(page.getByLabel("Estado")).toBeVisible();
  }
});


test("operador permite navegação por teclado com foco visível", async ({ page }) => {
  await page.goto("http://127.0.0.1:4173/e2e/operador.html");
  const nome = page.getByLabel("Nome da sala");
  const descricao = page.getByLabel("Descrição");

  await page.keyboard.press("Tab");
  await expect(nome).toBeFocused();
  const sombraDeFoco = await nome.evaluate((element) =>
    getComputedStyle(element).boxShadow
  );
  expect(sombraDeFoco).not.toBe("none");

  await page.keyboard.press("Tab");
  await expect(descricao).toBeFocused();
});
