export type SituacaoEtapaExibicao =
  | "EM_ANDAMENTO"
  | "CONCLUIDA"
  | "SEM_GANHADOR"
  | "CANCELADA";

export function obterSituacaoEtapaExibicao(
  estadoEtapa: string,
  quantidadeGanhadores: number,
  estadoRodada?: string
): SituacaoEtapaExibicao {
  if (estadoRodada === "CANCELADA") return "CANCELADA";

  if (
    quantidadeGanhadores === 0 &&
    (estadoEtapa === "ENCERRADA" || estadoRodada === "CONCLUIDA")
  ) {
    return "SEM_GANHADOR";
  }

  if (estadoEtapa === "ENCERRADA") return "CONCLUIDA";
  return "EM_ANDAMENTO";
}

export function obterTextoSituacaoEtapa(situacao: SituacaoEtapaExibicao): string {
  switch (situacao) {
    case "CONCLUIDA": return "Concluída";
    case "SEM_GANHADOR": return "Sem ganhador";
    case "CANCELADA": return "Cancelada";
    default: return "Em andamento";
  }
}

export function obterMensagemSituacaoEtapa(situacao: SituacaoEtapaExibicao): string {
  switch (situacao) {
    case "SEM_GANHADOR": return "Não houve ganhador nesta etapa.";
    case "CANCELADA": return "Rodada cancelada.";
    default: return "Aguardando ganhador.";
  }
}
