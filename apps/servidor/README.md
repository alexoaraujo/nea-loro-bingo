# Servidor do NEA Loto Bingo Online

Código inicial do domínio do servidor em .NET 10. O módulo não contém conexão com banco legado, nem dependência do projeto Neon `sorteio` ou do clone `dbbingo`.

## Conteúdo implementado

- Sequência LOTO 90 com Fisher-Yates e `RandomNumberGenerator.GetInt32`.
- Validação de cartela com 15 números únicos em três grupos de cinco.
- Gerador inicial de cartelas com seleção sem reposição no intervalo 1..90.
- Avaliador de máscaras de vitória configuráveis, sem assumir que Linha, Quina, Loto ou Bingo correspondem a regras específicas.
- Serviço de sorteio que exige persistência antes de retornar o evento para publicação.
- Máquina de estados de rodada com oito estados e validação explícita de transições e cancelamento autorizado.

## Limites importantes

A política inicial de cartela seleciona 15 números uniformemente no intervalo 1..90, ordena e reparte em três grupos consecutivos de cinco. É uma regra técnica provisória, não uma alegação de equivalência com o legado. A distribuição poderá ser substituída por outra política sem alterar a entidade Cartela15.

A interface `IRepositorioSorteio` é apenas um contrato. Ainda não existe implementação PostgreSQL, transação serializada, controle de estado da rodada, outbox ou publicação SignalR. Portanto, o serviço de sorteio ainda não está pronto para uso concorrente em produção. A constraint única por rodada/número e a idempotência precisam ser aplicadas na implementação persistente.

## Executar testes

Com SDK .NET 10 instalado:

```bash
dotnet test apps/servidor/NeaLotoBingo.Dominio.Testes/NeaLotoBingo.Dominio.Testes.csproj
```

Os testes foram escritos, mas ainda não executados nesta entrega.
