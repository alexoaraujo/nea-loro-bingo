import { chromium } from "playwright";
import { HubConnectionBuilder, HttpTransportType, LogLevel } from "@microsoft/signalr";

const baseWeb = process.env.NEA_E2E_WEB_URL ?? "http://localhost:5173/";
const baseApi = process.env.NEA_E2E_API_URL ?? "http://127.0.0.1:7001";
const issuer = "https://nea-loto-bingo.us.auth0.com/";
const audience = "https://api.nea-loto-bingo.com";
const rodada = "11111111-1111-4111-8111-111111111111";
const perfis = [
  { nome: "administrador", user: process.env.NEA_AUTH0_E2E_ADMIN_USERNAME, pass: process.env.NEA_AUTH0_E2E_ADMIN_PASSWORD },
  { nome: "operador", user: process.env.NEA_AUTH0_E2E_OPERATOR_USERNAME, pass: process.env.NEA_AUTH0_E2E_OPERATOR_PASSWORD },
  { nome: "jogador", user: process.env.NEA_AUTH0_E2E_PLAYER_USERNAME, pass: process.env.NEA_AUTH0_E2E_PLAYER_PASSWORD },
  { nome: "auditor", user: process.env.NEA_AUTH0_E2E_AUDITOR_USERNAME, pass: process.env.NEA_AUTH0_E2E_AUDITOR_PASSWORD }
];

for (const p of perfis) {
  if (!p.user || !p.pass) throw new Error(`Credenciais de teste ausentes para o papel ${p.nome}.`);
}

function payloadJwt(token) {
  const part = token.split(".")[1];
  if (!part) throw new Error("Access token sem formato JWT.");
  return JSON.parse(Buffer.from(part, "base64url").toString("utf8"));
}

async function login(page, perfil) {
  await page.goto(baseWeb, { waitUntil: "domcontentloaded" });
  await page.getByRole("button", { name: "Entrar com segurança" }).click();
  const username = page.locator('input[name="username"], input[name="email"], input[type="email"]').first();
  await username.waitFor({ state: "visible" });
  await username.fill(perfil.user);
  const password = page.locator('input[name="password"], input[type="password"]').first();
  await password.waitFor({ state: "visible" });
  await password.fill(perfil.pass);
  await page.locator('button[type="submit"], button[name="action"]').first().click();
  await page.waitForLoadState("domcontentloaded").catch(() => {});
  if (new URL(page.url()).pathname === "/u/consent") {
    const accept = page.getByRole("button", { name: /^Accept$/i });
    await accept.waitFor({ state: "visible", timeout: 15000 });
    await accept.click();
  }
  await page.waitForFunction(
    () => Object.keys(sessionStorage).some(k => k.startsWith("oidc.user:")),
    null,
    { timeout: 60000 }
  );
  const session = await page.evaluate(() => {
    const key = Object.keys(sessionStorage).find(k => k.startsWith("oidc.user:"));
    return key ? JSON.parse(sessionStorage.getItem(key)) : null;
  });
  if (!session?.access_token) throw new Error(`${perfil.nome}: access token ausente.`);
  return session.access_token;
}

const browser = await chromium.launch({ headless: true });
const results = [];
try {
  for (const perfil of perfis) {
    const context = await browser.newContext();
    const page = await context.newPage();
    let hub;
    try {
      const token = await login(page, perfil);
      const claims = payloadJwt(token);
      const aud = Array.isArray(claims.aud) ? claims.aud : [claims.aud];
      if (claims.iss !== issuer || !aud.includes(audience) || claims.exp <= Math.floor(Date.now() / 1000))
        throw new Error(`${perfil.nome}: issuer, audience ou expiração inválidos.`);

      const identityResponse = await fetch(`${baseApi}/api/v1/identidade`, {
        headers: { Authorization: `Bearer ${token}` }
      });
      if (identityResponse.status !== 200) throw new Error(`${perfil.nome}: identidade HTTP ${identityResponse.status}.`);
      const identity = await identityResponse.json();
      if (!identity.papeis?.includes(perfil.nome))
        throw new Error(`${perfil.nome}: papel interno não corresponde ao Auth0.`);

      const eventsResponse = await fetch(
        `${baseApi}/api/v1/rodadas/${rodada}/eventos?aposSequencia=0&limite=100`,
        { headers: { Authorization: `Bearer ${token}` } }
      );
      const expectedEventsStatus = perfil.nome === "jogador" ? 403 : 200;
      if (eventsResponse.status !== expectedEventsStatus)
        throw new Error(`${perfil.nome}: eventos HTTP ${eventsResponse.status}; esperado ${expectedEventsStatus}.`);
      let eventCount = null;
      if (eventsResponse.status === 200) {
        const events = await eventsResponse.json();
        eventCount = events.quantidade;
        if (!Array.isArray(events.eventos) || events.rodadaId.toLowerCase() !== rodada)
          throw new Error(`${perfil.nome}: payload/cursor de eventos inválido.`);
      }

      hub = new HubConnectionBuilder()
        .withUrl(`${baseApi}/hubs/bingo`, {
          accessTokenFactory: () => token,
          transport: HttpTransportType.WebSockets
        })
        .withAutomaticReconnect([0, 1000, 2000])
        .configureLogging(LogLevel.Error)
        .build();
      await hub.start();
      if (hub.state !== "Connected") throw new Error(`${perfil.nome}: SignalR não conectou.`);
      results.push({
        papel: perfil.nome,
        auth0: "PASS",
        apiIdentity: "PASS",
        eventReplayAuthorization: eventsResponse.status,
        eventsReturned: eventCount,
        signalRWebSocket: "PASS"
      });
    } catch (error) {
      results.push({ papel: perfil.nome, resultado: "FAIL", erro: String(error).slice(0, 300) });
    } finally {
      if (hub) await hub.stop().catch(() => {});
      await context.close();
    }
  }
} finally {
  await browser.close();
}
const failed = results.filter(x => x.resultado === "FAIL");
console.log(JSON.stringify({
  resultado: failed.length ? "FAIL" : "PASS",
  escopo: "Auth0 real + API .NET + PostgreSQL Neon + SignalR WebSocket",
  rodadaSintetica: rodada,
  papeis: results
}, null, 2));
if (failed.length) process.exitCode = 1;
