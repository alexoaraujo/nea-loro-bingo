export function obterLinhasCompactas(numeros: readonly number[]): number[][] {
  if (numeros.length !== 15) {
    throw new Error("A apresentação compacta exige exatamente 15 números.");
  }

  return [
    numeros.slice(0, 5),
    numeros.slice(5, 10),
    numeros.slice(10, 15)
  ];
}

export function obterChavePosicao(linha: number, coluna: number): string {
  return `${linha}-${coluna}`;
}
