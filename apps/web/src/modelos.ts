export interface PerfilJogador {
  usuarioSub: string;
  nomeExibicao: string;
  criadoEmUtc: string;
  atualizadoEmUtc: string;
}

export interface PosicaoCartela {
  linha: number;
  coluna: number;
  numero: number;
}

export interface CartelaApi {
  distribuida: {
    id: string;
    rodadaId: string;
    usuarioSub: string;
    ordem: number;
    matriz: {
      matriz3x9: (number | null)[][];
      posicoes: PosicaoCartela[];
      compacta3x5: { numeros: number[] };
    };
    cartela: { numeros: number[] };
  };
  numerosMarcados: number[];
  posicoesMarcadas: number[];
  posicoesMarcadas3x9: PosicaoCartela[];
}

export interface GanhadorResumo {
  cartelaId: string;
  nomeExibicao: string;
  sequenciaBola: number;
  validadoEmUtc: string;
}

export interface EtapaPremiacao {
  codigo: "UMA_LINHA" | "DUAS_LINHAS" | "CARTELA_CHEIA" | string;
  ordem: number;
  estado: "ABERTA" | "ENCERRADA" | string;
  sequenciaBola: number | null;
  encerradaEmUtc: string | null;
  ganhadores: GanhadorResumo[];
}

export interface EventoRodada {
  eventoId: string;
  rodadaId: string;
  sequencia: number;
  tipoEvento: string;
  estadoAnterior: string | null;
  estadoNovo: string;
  motivo: string;
  atorReferencia: string;
  ocorridoEmUtc: string;
  numeroBola: number | null;
  sequenciaBola: number | null;
}

export interface RespostaEventos {
  rodadaId: string;
  aposSequencia: number;
  quantidade: number;
  ultimaSequencia: number;
  eventos: EventoRodada[];
}

export interface IdentidadeApi {
  identificador: string;
  nome?: string;
  papeis: string[];
}

export interface SalaApi {
  id: string;
  codigo: string;
  nome: string;
  descricao: string | null;
  tipoAcesso: "PUBLICA" | "PRIVADA";
  estado: "ATIVA" | "INATIVA";
  capacidadeJogadores: number;
  criadaEmUtc: string;
}

export interface RodadaSalaApi {
  id: string;
  estado: string;
  criadaEmUtc: string;
}

export interface PaginaAgendamentosRodadaApi {
  itens: AgendamentoRodadaApi[];
  pagina: number;
  tamanho: number;
  total: number;
}

export interface AgendamentoRodadaApi {
  id: string;
  rodadaId: string;
  programadaParaUtc: string;
  estado: "AGENDADO" | "PROCESSANDO" | "EXECUTADO" | "CANCELADO" | "OBSOLETO" | "FALHA_REPROCESSAVEL" | string;
  criadoPorSub: string;
  criadoEmUtc: string;
  atualizadoEmUtc: string;
  processadoEmUtc: string | null;
  tentativas: number;
  ultimaFalha: string | null;
}

export interface BolaSorteadaApi {
  eventoId: string;
  rodadaId: string;
  sequencia: number;
  numero: number;
  ocorridoEmUtc: string;
}

export interface ConfiguracaoPremiacaoRodadaApi {
  quadraHabilitada: boolean;
  duplaLinhaHabilitada: boolean;
  bingoConsolacaoHabilitado: boolean;
  limiteAcumuladoEmBolas: 40;
  congelada: boolean;
  configuradaEmUtc: string;
}

export interface ResultadoAcumuladoApi {
  resultadoCodigo: "ELEGIVEL" | "PRESERVADO" | "SEM_BINGO" | string;
  sequenciaBola: number;
  limiteBolas: number;
  cartelasVencedoras: number;
  jogadoresDistintos: number;
  registradoEmUtc: string;
}

export interface PainelPublicoApi {
  rodadaId: string;
  nomeSala: string;
  estadoRodada: string;
  bolas: { numero: number; sequencia: number; ocorridoEmUtc: string }[];
  acumulado: ResultadoAcumuladoApi | null;
  etapas: {
    codigo: string;
    ordem: number;
    estado: string;
    sequenciaBola: number | null;
    encerradaEmUtc: string | null;
    ganhadores: { nomeExibicao: string; sequenciaBola: number; validadoEmUtc: string }[];
  }[];
}

export interface MarcacaoManualAuditoriaApi {
  id: string;
  cartelaId: string;
  usuarioSub: string;
  numero: number;
  resultado: "ACEITA" | "REJEITADA";
  motivo: string;
  bolaId: string | null;
  sequenciaBola: number | null;
  criadaEmUtc: string;
}

export interface ReivindicacaoGanhadorApi {
  id: string;
  rodadaId: string;
  cartelaId: string;
  etapaCodigo: "UMA_LINHA" | "DUAS_LINHAS" | "CARTELA_CHEIA";
  resultado: "CONFIRMADA" | "REJEITADA";
  motivo: string;
  sequenciaBola: number | null;
  criadaEmUtc: string;
}

export interface ReivindicacaoGanhadorAuditoriaApi {
  id: string;
  cartelaId: string;
  usuarioSub: string;
  etapaCodigo: string;
  resultado: "CONFIRMADA" | "REJEITADA";
  motivo: string;
  sequenciaBola: number | null;
  criadaEmUtc: string;
}
