/**
 * Converte um valor datetime-local do fuso do navegador para UTC.
 * Rejeita horários inexistentes ou repetidos durante transições de horário de verão,
 * evitando que o navegador escolha silenciosamente um instante diferente.
 */
export function converterDataHoraLocalParaUtc(valor: string): string {
  const correspondencia = /^(\\d{4})-(\\d{2})-(\\d{2})T(\\d{2}):(\\d{2})$/.exec(valor);
  if (!correspondencia) {
    throw new Error("Informe uma data e hora local válida.");
  }

  const [, anoTexto, mesTexto, diaTexto, horaTexto, minutoTexto] = correspondencia;
  const partes = {
    ano: Number(anoTexto),
    mes: Number(mesTexto),
    dia: Number(diaTexto),
    hora: Number(horaTexto),
    minuto: Number(minutoTexto)
  };
  const horarioLocalComoUtc = Date.UTC(
    partes.ano, partes.mes - 1, partes.dia, partes.hora, partes.minuto
  );
  const candidatos = new Set<number>();
  const janela = 36 * 60 * 60 * 1000;
  const passo = 30 * 60 * 1000;

  // Coleta os offsets existentes ao redor do horário solicitado. Isso encontra
  // ambos os offsets de uma hora repetida e evita normalizar uma hora inexistente.
  for (let deslocamento = -janela; deslocamento <= janela; deslocamento += passo) {
    const amostra = new Date(horarioLocalComoUtc + deslocamento);
    const offsetMinutos = amostra.getTimezoneOffset();
    const instante = horarioLocalComoUtc + offsetMinutos * 60_000;
    const candidato = new Date(instante);
    if (
      candidato.getFullYear() === partes.ano &&
      candidato.getMonth() + 1 === partes.mes &&
      candidato.getDate() === partes.dia &&
      candidato.getHours() === partes.hora &&
      candidato.getMinutes() === partes.minuto
    ) {
      candidatos.add(instante);
    }
  }

  if (candidatos.size === 0) {
    throw new Error("Esse horário local não existe devido à mudança do fuso horário. Escolha outro horário.");
  }
  if (candidatos.size > 1) {
    throw new Error("Esse horário local é ambíguo devido à mudança do fuso horário. Escolha outro horário.");
  }

  return new Date([...candidatos][0]).toISOString();
}
