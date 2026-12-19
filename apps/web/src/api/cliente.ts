import type {
  CartelaApi,
  EtapaPremiacao,
  PerfilJogador,
  RespostaEventos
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
    throw new Error(detalhe || `Falha HTTP ${resposta.status}`);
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
