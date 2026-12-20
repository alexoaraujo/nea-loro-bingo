import type {
  CartelaApi,
  EtapaPremiacao,
  PerfilJogador,
  RespostaEventos,
  IdentidadeApi,
  SalaApi,
  RodadaSalaApi,
  BolaSorteadaApi,
  MarcacaoManualAuditoriaApi,
  ReivindicacaoGanhadorApi,
  ReivindicacaoGanhadorAuditoriaApi,
  ConfiguracaoPremiacaoRodadaApi,
  AgendamentoRodadaApi,
  PaginaAgendamentosRodadaApi
} from "../modelos";

const baseApi = import.meta.env.VITE_API_URL ?? "";

async function requisitar<T>(
  caminho: string,
  token: string,
  opcoes: RequestInit = {}
): Promise<T> {
  const resposta = await fetch(`${baseApi}${caminho}`, {
    ...opcoes,
    headers: {
      Accept: "application/json",
      ...(opcoes.body ? { "Content-Type": "application/json" } : {}),
      Authorization: `Bearer ${token}`,
      ...opcoes.headers
    }
  });

  if (!resposta.ok) {
    const detalhe = await resposta.text();
    throw new Error(`HTTP ${resposta.status}: ${detalhe || "Falha na requisição."}`);
  }

  if (resposta.status === 204) return undefined as T;
  return await resposta.json() as T;
}

export function obterPerfil(token: string): Promise<PerfilJogador> {
  return requisitar("/api/v1/jogadores/meu-perfil", token);
}

export function salvarPerfil(token: string, nomeExibicao: string): Promise<PerfilJogador> {
  return requisitar("/api/v1/jogadores/meu-perfil", token, {
    method: "PUT",
    body: JSON.stringify({ nomeExibicao })
  });
}

export async function obterCartelas(token: string, rodadaId: string): Promise<CartelaApi[]> {
  const resposta = await requisitar<{ cartelas: CartelaApi[] }>(
    `/api/v1/rodadas/${encodeURIComponent(rodadaId)}/minhas-cartelas`, token
  );
  return resposta.cartelas;
}

export async function obterPremiacoes(token: string, rodadaId: string): Promise<EtapaPremiacao[]> {
  const resposta = await requisitar<{ etapas: EtapaPremiacao[] }>(
    `/api/v1/rodadas/${encodeURIComponent(rodadaId)}/premiacoes`, token
  );
  return resposta.etapas;
}

export function obterConfiguracaoPremiacaoRodada(
  token: string,
  rodadaId: string
): Promise<ConfiguracaoPremiacaoRodadaApi> {
  return requisitar(
    `/api/v1/rodadas/${encodeURIComponent(rodadaId)}/premiacao`,
    token
  );
}

export function configurarPremiacaoRodada(
  token: string,
  rodadaId: string,
  configuracao: Pick<ConfiguracaoPremiacaoRodadaApi,
    "quadraHabilitada" | "duplaLinhaHabilitada" | "bingoConsolacaoHabilitado">
): Promise<void> {
  return requisitar(
    `/api/v1/rodadas/${encodeURIComponent(rodadaId)}/premiacao`,
    token,
    {
      method: "PUT",
      body: JSON.stringify(configuracao)
    }
  );
}

export function obterEventos(
  token: string,
  rodadaId: string,
  aposSequencia: number
): Promise<RespostaEventos> {
  const consulta = new URLSearchParams({
    aposSequencia: String(aposSequencia),
    limite: "200"
  });
  return requisitar(
    `/api/v1/rodadas/${encodeURIComponent(rodadaId)}/eventos?${consulta}`,
    token
  );
}

export function obterIdentidade(token: string): Promise<IdentidadeApi> {
  return requisitar("/api/v1/identidade", token);
}

export async function obterSalas(token: string): Promise<SalaApi[]> {
  const resposta = await requisitar<{ salas: SalaApi[] }>("/api/v1/salas", token);
  return resposta.salas;
}

export async function obterRodadasSala(token: string, salaId: string): Promise<RodadaSalaApi[]> {
  const resposta = await requisitar<{ rodadas: RodadaSalaApi[] }>(
    `/api/v1/salas/${encodeURIComponent(salaId)}/rodadas`, token
  );
  return resposta.rodadas;
}

export function listarAgendamentos(
  token: string,
  filtros: {
    estado?: string;
    de?: string;
    ate?: string;
    pagina: number;
    tamanho: number;
  }
): Promise<PaginaAgendamentosRodadaApi> {
  const consulta = new URLSearchParams({
    pagina: String(filtros.pagina),
    tamanho: String(filtros.tamanho)
  });
  if (filtros.estado) consulta.set("estado", filtros.estado);
  if (filtros.de) consulta.set("de", filtros.de);
  if (filtros.ate) consulta.set("ate", filtros.ate);
  return requisitar(`/api/v1/agendamentos?${consulta.toString()}`, token);
}

export function obterAgendamentoRodada(token: string, rodadaId: string): Promise<AgendamentoRodadaApi> {
  return requisitar(
    `/api/v1/rodadas/${encodeURIComponent(rodadaId)}/agendamento`,
    token
  );
}

export function criarAgendamentoRodada(
  token: string, rodadaId: string, programadaPara: string
): Promise<AgendamentoRodadaApi> {
  return requisitar(
    `/api/v1/rodadas/${encodeURIComponent(rodadaId)}/agendamento`,
    token,
    { method: "POST", body: JSON.stringify({ programadaPara }) }
  );
}

export function reagendarRodada(
  token: string, rodadaId: string, programadaPara: string
): Promise<AgendamentoRodadaApi> {
  return requisitar(
    `/api/v1/rodadas/${encodeURIComponent(rodadaId)}/agendamento`,
    token,
    { method: "PUT", body: JSON.stringify({ programadaPara }) }
  );
}

export function cancelarAgendamentoRodada(token: string, rodadaId: string): Promise<void> {
  return requisitar(
    `/api/v1/rodadas/${encodeURIComponent(rodadaId)}/agendamento`,
    token,
    { method: "DELETE" }
  );
}

export function criarSala(
  token: string,
  dados: { nome: string; descricao: string | null; tipoAcesso: string; capacidadeJogadores: number }
): Promise<SalaApi> {
  return requisitar("/api/v1/salas", token, {
    method: "POST",
    body: JSON.stringify(dados)
  });
}

export async function criarRodadaNaSala(token: string, salaId: string): Promise<{ rodadaId: string; salaId: string; estado: string }> {
  return requisitar(`/api/v1/salas/${encodeURIComponent(salaId)}/rodadas`, token, {
    method: "POST"
  });
}

export function alterarEstadoSala(token: string, salaId: string, estado: string): Promise<SalaApi> {
  return requisitar(`/api/v1/salas/${encodeURIComponent(salaId)}/estado`, token, {
    method: "PUT",
    body: JSON.stringify({ estado })
  });
}

export function associarParticipante(token: string, rodadaId: string, usuarioSub: string): Promise<void> {
  return requisitar(`/api/v1/rodadas/${encodeURIComponent(rodadaId)}/participantes`, token, {
    method: "POST",
    body: JSON.stringify({ usuarioSub })
  });
}

export function transicionarRodada(
  token: string,
  rodadaId: string,
  estado: string,
  motivo: string,
  cancelamentoAutorizado = false
): Promise<unknown> {
  return requisitar(`/api/v1/rodadas/${encodeURIComponent(rodadaId)}/transicoes`, token, {
    method: "POST",
    body: JSON.stringify({ estado, motivo, cancelamentoAutorizado })
  });
}

export function sortearProximaBola(token: string, rodadaId: string, chaveIdempotencia: string): Promise<BolaSorteadaApi> {
  return requisitar(`/api/v1/rodadas/${encodeURIComponent(rodadaId)}/sorteio/proxima`, token, {
    method: "POST",
    body: JSON.stringify({ chaveIdempotencia })
  });
}

export function entrarRodadaPublica(token: string, rodadaId: string): Promise<void> {
  return requisitar(`/api/v1/rodadas/${encodeURIComponent(rodadaId)}/participantes/entrada`, token, {
    method: "POST"
  });
}

export function distribuirCartela(
  token: string,
  rodadaId: string,
  usuarioSub: string,
  ordem: number
): Promise<{ id: string; rodadaId: string; usuarioSub: string; ordem: number; numeros: number[] }> {
  return requisitar(`/api/v1/rodadas/${encodeURIComponent(rodadaId)}/cartelas`, token, {
    method: "POST",
    body: JSON.stringify({ usuarioSub, ordem })
  });
}

export function solicitarMarcacaoManual(
  token: string,
  rodadaId: string,
  cartelaId: string,
  numero: number,
  chaveIdempotencia: string
): Promise<{ resultado: "ACEITA" | "REJEITADA"; motivo: string; numero: number }> {
  return requisitar(
    `/api/v1/rodadas/${encodeURIComponent(rodadaId)}/cartelas/${encodeURIComponent(cartelaId)}/marcacoes`,
    token,
    {
      method: "POST",
      body: JSON.stringify({ numero, chaveIdempotencia })
    }
  );
}

export async function obterPainelPublico(rodadaId: string) {
  const urlBase = baseApi.replace(/\/$/, "");
  const resposta = await fetch(
    `${urlBase}/api/v1/painel-publico/rodadas/${encodeURIComponent(rodadaId)}`,
    { headers: { Accept: "application/json" } }
  );
  if (!resposta.ok) {
    throw new Error(resposta.status === 404
      ? "Rodada pública não encontrada."
      : `Falha ao consultar painel público (HTTP ${resposta.status}).`);
  }
  return await resposta.json() as import("../modelos").PainelPublicoApi;
}

export async function obterAuditoriaMarcacoes(
  token: string,
  rodadaId: string
): Promise<MarcacaoManualAuditoriaApi[]> {
  const resposta = await requisitar<{ registros: MarcacaoManualAuditoriaApi[] }>(
    `/api/v1/auditoria/rodadas/${encodeURIComponent(rodadaId)}/marcacoes-manuais?limite=200`,
    token
  );
  return resposta.registros;
}

export function solicitarReivindicacaoGanhador(
  token: string,
  rodadaId: string,
  cartelaId: string,
  etapaCodigo: string,
  chaveIdempotencia: string
): Promise<ReivindicacaoGanhadorApi> {
  return requisitar(
    `/api/v1/rodadas/${encodeURIComponent(rodadaId)}/cartelas/${encodeURIComponent(cartelaId)}/reivindicacoes`,
    token,
    {
      method: "POST",
      body: JSON.stringify({ etapaCodigo, chaveIdempotencia })
    }
  );
}

export async function obterAuditoriaReivindicacoes(
  token: string,
  rodadaId: string
): Promise<ReivindicacaoGanhadorAuditoriaApi[]> {
  const resposta = await requisitar<{ registros: ReivindicacaoGanhadorAuditoriaApi[] }>(
    `/api/v1/auditoria/rodadas/${encodeURIComponent(rodadaId)}/reivindicacoes?limite=200`,
    token
  );
  return resposta.registros;
}
