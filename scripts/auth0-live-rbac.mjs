import { chromium } from "playwright";

const baseWeb = process.env.NEA_E2E_WEB_URL ?? "http://localhost:5173/";
const baseApi = process.env.NEA_E2E_API_URL ?? "http://127.0.0.1:7001";
const issuer = "https://nea-loto-bingo.us.auth0.com/";
const audience = "https://api.nea-loto-bingo.com";
const rodada = "11111111-1111-4111-8111-111111111111";

const perfis = [
  { nome: "administrador", user: process.env.NEA_AUTH0_E2E_ADMIN_USERNAME, pass: process.env.NEA_AUTH0_E2E_ADMIN_PASSWORD, marcador: "manage:settings", operador: 503, auditor: 503, jogador: 503 },
  { nome: "operador", user: process.env.NEA_AUTH0_E2E_OPERATOR_USERNAME, pass: process.env.NEA_AUTH0_E2E_OPERATOR_PASSWORD, marcador: "draw:balls", operador: 503, auditor: 403, jogador: 503 },
  { nome: "jogador", user: process.env.NEA_AUTH0_E2E_PLAYER_USERNAME, pass: process.env.NEA_AUTH0_E2E_PLAYER_PASSWORD, marcador: "mark:cards", operador: 403, auditor: 403, jogador: 503 },
  { nome: "auditor", user: process.env.NEA_AUTH0_E2E_AUDITOR_USERNAME, pass: process.env.NEA_AUTH0_E2E_AUDITOR_PASSWORD, marcador: "read:audit", operador: 403, auditor: 503, jogador: 403 }
];

for (const perfil of perfis) {
  if (!perfil.user || !perfil.pass) {
    throw new Error(`Credenciais de teste ausentes para o papel ${perfil.nome}; configure os secrets NEA_AUTH0_E2E_* correspondentes.`);
  }
}

function decodificarPayload(token) {
  const parte = token.split(".")[1];
  if (!parte) throw new Error("Access token não tem formato JWT.");
  return JSON.parse(Buffer.from(parte, "base64url").toString("utf8"));
}

async function exigirStatus(resposta, esperado, descricao, papel) {
  if (resposta.status !== esperado) {
    const corpo = await resposta.text();
    throw new Error(`${papel}: ${descricao}; esperado HTTP ${esperado}, recebido ${resposta.status}; resposta: ${corpo.slice(0, 300)}`);
  }
}

const browser = await chromium.launch({ headless: true });
const resultados = [];
try {
  for (const perfil of perfis) {
    let contexto;
    try {
      contexto = await browser.newContext();
    const pagina = await contexto.newPage();
    pagina.setDefaultTimeout(30000);
    pagina.on("pageerror", erro => console.error(`[${perfil.nome}] erro de página: ${erro.message}`));
    pagina.on("requestfailed", req => {
      const url = new URL(req.url());
      console.error(`[${perfil.nome}] request falhou: ${url.origin}${url.pathname} (${req.failure()?.errorText ?? "erro desconhecido"})`);
    });
    pagina.on("response", resposta => {
      const url = new URL(resposta.url());
      if (url.hostname.endsWith("auth0.com") && resposta.status() >= 400) {
        console.error(`[${perfil.nome}] Auth0 HTTP ${resposta.status()} em ${url.origin}${url.pathname}`);
      }
    });

    await pagina.goto(baseWeb, { waitUntil: "domcontentloaded" });
    await pagina.getByRole("button", { name: "Entrar com segurança" }).click();

    const campoUsuario = pagina.locator('input[name="username"], input[name="email"], input[type="email"]').first();
    await campoUsuario.waitFor({ state: "visible" });
    await campoUsuario.fill(perfil.user);
    const campoSenha = pagina.locator('input[name="password"], input[type="password"]').first();
    await campoSenha.waitFor({ state: "visible" });
    await campoSenha.fill(perfil.pass);

    const botaoEntrar = pagina.locator('button[type="submit"], button[name="action"]').first();
    await botaoEntrar.click();

    // Contas de teste novas podem exigir consentimento explícito no primeiro acesso.
    await pagina.waitForLoadState("domcontentloaded").catch(() => {});
    if (new URL(pagina.url()).pathname === "/u/consent") {
      const aceitar = pagina.getByRole("button", { name: /^Accept$/i });
      await aceitar.waitFor({ state: "visible", timeout: 15000 });
      await aceitar.click();
    }

    try {
      await pagina.waitForFunction(() =>
        Object.keys(sessionStorage).some(chave => chave.startsWith("oidc.user:")),
        null,
        { timeout: 60000 }
      );
    } catch (erro) {
      const diagnostico = await pagina.evaluate(() => ({
        origin: location.origin,
        pathname: location.pathname,
        title: document.title,
        texto: (document.body?.innerText ?? "").slice(0, 1600)
      }));
      diagnostico.texto = diagnostico.texto
        .replace(/[A-Z0-9._%+-]+@[A-Z0-9.-]+\\.[A-Z]{2,}/gi, "[email ocultado]")
        .replace(/eyJ[A-Za-z0-9_-]+\\.[A-Za-z0-9_-]+\\.[A-Za-z0-9_-]+/g, "[JWT ocultado]");
      console.error(`[${perfil.nome}] diagnóstico de callback sem credenciais: ${JSON.stringify(diagnostico)}`);
      throw erro;
    }

    const sessao = await pagina.evaluate(() => {
      const chave = Object.keys(sessionStorage).find(item => item.startsWith("oidc.user:"));
      if (!chave) throw new Error("Sessão OIDC não encontrada após o callback.");
      return JSON.parse(sessionStorage.getItem(chave));
    });

    const token = sessao?.access_token;
    if (!token) throw new Error(`${perfil.nome}: access token não encontrado na sessão OIDC.`);
    const claims = decodificarPayload(token);
    const audiencias = Array.isArray(claims.aud) ? claims.aud : [claims.aud];
    const permissoes = Array.isArray(claims.permissions) ? claims.permissions : [];

    if (claims.iss !== issuer) throw new Error(`${perfil.nome}: issuer inesperado.`);
    if (!audiencias.includes(audience)) throw new Error(`${perfil.nome}: audience da API ausente.`);
    if (!Number.isFinite(claims.exp) || claims.exp <= Math.floor(Date.now() / 1000)) throw new Error(`${perfil.nome}: access token expirado ou sem exp.`);
    if (!permissoes.includes(perfil.marcador)) throw new Error(`${perfil.nome}: claim permissions não contém o marcador ${perfil.marcador}.`);

    const identidade = await fetch(`${baseApi}/api/v1/identidade`, {
      headers: { Authorization: `Bearer ${token}` }
    });
    await exigirStatus(identidade, 200, "GET /api/v1/identidade", perfil.nome);
    const dadosIdentidade = await identidade.json();
    if (!Array.isArray(dadosIdentidade.papeis) || !dadosIdentidade.papeis.includes(perfil.nome)) {
      throw new Error(`${perfil.nome}: API não derivou o papel esperado a partir de permissions.`);
    }

    const cabecalhos = {
      Authorization: `Bearer ${token}`,
      "Content-Type": "application/json"
    };
    const operador = await fetch(`${baseApi}/api/v1/rodadas/${rodada}/participantes`, {
      method: "POST",
      headers: cabecalhos,
      body: JSON.stringify({ usuarioSub: "auth0|e2e-synthetic-target" })
    });
    await exigirStatus(operador, perfil.operador, "política Operador (503 significa autorizado e bloqueado somente pela ausência intencional do banco)", perfil.nome);

    const auditor = await fetch(`${baseApi}/api/v1/auditoria/rodadas/${rodada}/marcacoes-manuais`, {
      headers: { Authorization: `Bearer ${token}` }
    });
    await exigirStatus(auditor, perfil.auditor, "política Auditor (503 significa autorizado e bloqueado somente pela ausência intencional do banco)", perfil.nome);

    const jogador = await fetch(`${baseApi}/api/v1/rodadas/${rodada}/minhas-cartelas`, {
      headers: { Authorization: `Bearer ${token}` }
    });
    await exigirStatus(jogador, perfil.jogador, "política Jogador (503 significa autorizado e bloqueado somente pela ausência intencional do banco)", perfil.nome);

    resultados.push({
      papel: perfil.nome,
      loginAuth0: "PASS",
      issuerAudienceExp: "PASS",
      permissionsClaim: "PASS",
      identidadeApi: "PASS",
      papelDerivado: perfil.nome,
      politicaOperador: operador.status,
      politicaAuditor: auditor.status,
      politicaJogador: jogador.status
    });
    } catch (erro) {
      const mensagem = erro instanceof Error ? erro.message : String(erro);
      resultados.push({ papel: perfil.nome, resultado: "FAIL", erro: mensagem.slice(0, 500) });
      console.error(`[${perfil.nome}] falha isolada; continuando para o próximo perfil: ${mensagem}`);
    } finally {
      if (contexto) await contexto.close().catch(() => {});
    }
  }
} finally {
  await browser.close();
}
}

const falhas = resultados.filter(item => item.resultado === "FAIL");
console.log(JSON.stringify({ resultado: falhas.length === 0 ? "PASS" : "FAIL", tenant: "nea-loto-bingo.us.auth0.com", audience, papeis: resultados }, null, 2));
if (falhas.length > 0) process.exitCode = 1;
