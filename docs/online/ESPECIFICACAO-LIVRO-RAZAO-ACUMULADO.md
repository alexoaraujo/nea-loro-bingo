# Especificação de negócio e técnica — Livro-razão do prêmio acumulado

**Projeto:** NEA Loto Bingo Online  
**Data:** 20/12/2026  
**Idioma:** português do Brasil  
**Estado:** regras parciais confirmadas; desenho técnico em elaboração; implementação financeira bloqueada nos pontos sem decisão  
**Produção:** HOLD

## 1. Objetivo

Definir os invariantes para registrar a evolução do prêmio acumulado entre rodadas sem inferir percentuais, fontes de contribuição, escopo do saldo ou regras de rateio que ainda não foram aprovadas.

Este documento separa:
- regras expressamente confirmadas;
- decisões técnicas propostas para preservar integridade;
- decisões de negócio ainda necessárias antes de migrations e código financeiro.

## 2. Regras de negócio confirmadas

1. O Acumulado é progressivo entre rodadas e deve ser preservado quando não houver elegibilidade para pagamento.
2. A fórmula conceitual do saldo é:

   `A_final = A_inicial + C_rodada + R_ajustes - P_acumulado`

   Onde:
   - `A_inicial`: saldo acumulado trazido de períodos/rodadas anteriores;
   - `C_rodada`: contribuição registrada para a rodada;
   - `R_ajustes`: ajustes autorizados e registrados;
   - `P_acumulado`: pagamento registrado do prêmio acumulado.
3. O saldo não pode ficar negativo.
4. Contribuições e pagamentos devem possuir lançamentos financeiros auditáveis.
5. O pagamento do Acumulado e cada prêmio associado devem ser rastreáveis à rodada, cartela, jogador, bola determinante e respectivo registro financeiro.
6. O Acumulado é elegível quando o Bingo principal ocorre até a 40ª bola, inclusive.
7. Se o Bingo ocorrer a partir da 41ª bola, o Acumulado permanece para a próxima rodada.
8. Se a rodada terminar sem Bingo, o Acumulado permanece.
9. Empates na mesma bola dividem igualmente o prêmio correspondente. A unidade exata de rateio ainda não está definida.

## 3. Unidade de valor e limites do escopo

O valor de referência indicado para o livro-razão é **R$ (real brasileiro)**.

Isso não autoriza, por si só,:
- compra ou venda de cartelas;
- carteira/wallet de jogador;
- créditos ou saldo de uso geral;
- saques;
- integração com banco, PIX, adquirente ou processador;
- movimentação de dinheiro real fora do registro contábil interno.

O escopo desta especificação é o registro auditável do acumulado e dos prêmios. Qualquer execução externa de pagamentos exige autorização e especificação próprias. O sistema continua sendo desenvolvido sem presumir operações de apostas ou dinheiro real.

## 4. Fluxo conceitual do Acumulado

1. A rodada inicia com uma referência ao saldo inicial aplicável, ainda dependente da definição de escopo do acumulado.
2. A contribuição da rodada só pode ser lançada quando existir regra aprovada de cálculo e origem.
3. Ajustes positivos ou negativos exigem registro imutável, ator, justificativa e referência. A política de aprovação administrativa ainda precisa ser definida.
4. O motor apura o Bingo usando a sequência de bolas persistida.
5. Até a 40ª bola inclusive: resultado do acumulado = elegível; registrar o(s) ganhador(es) e o valor devido somente quando a regra de cálculo/rateio estiver definida.
6. Da 41ª bola em diante: resultado = preservado; nenhum pagamento do acumulado deve ser lançado para aquela rodada.
7. Sem Bingo até o encerramento: resultado = preservado.
8. Quando houver pagamento registrado, criar lançamentos financeiros vinculados ao(s) ganhador(es), à cartela, à rodada e à bola determinante.
9. O saldo final passa a ser o saldo de abertura do próximo ciclo correspondente ao escopo definido.

## 5. Modelo técnico proposto — não aprovado para migration

### 5.1 Conta ou fundo de acumulado

O modelo deve permitir identificar um saldo independente e sua continuidade. Não se deve fixar no código se o saldo é global, por sala, por modalidade ou por série até que essa decisão seja tomada.

Uma futura estrutura pode representar a conta por identificador estável e metadados de escopo, sem criar automaticamente contas para todos os tipos possíveis.

### 5.2 Lançamentos append-only

Proposta de tipos de lançamento:
- saldo inicial;
- contribuição da rodada;
- ajuste de crédito;
- ajuste de débito;
- pagamento do Acumulado;
- estorno/compensação de lançamento anterior.

Cada lançamento deverá possuir, no mínimo:
- identificador imutável;
- conta/escopo do acumulado;
- tipo;
- valor em R$ com precisão decimal definida;
- saldo anterior e saldo posterior;
- data/hora UTC;
- ator ou processo responsável;
- chave de idempotência;
- justificativa e referência de origem;
- rodada relacionada, quando aplicável.

O valor deverá ser positivo no lançamento individual; a direção econômica será determinada pelo tipo. O saldo posterior não poderá ser negativo.

### 5.3 Integridade transacional

Propostas de invariantes:
- serializar lançamentos concorrentes por conta;
- registrar lançamento e atualizar saldo na mesma transação;
- chave de idempotência única por operação;
- não permitir UPDATE/DELETE de lançamentos confirmados;
- corrigir erros por lançamento compensatório, nunca por edição histórica;
- associar cada pagamento a um resultado de apuração elegível;
- impedir pagamento duplicado para a mesma obrigação;
- reconciliar a soma dos lançamentos com o saldo materializado.

A implementação deverá ser validada com testes de concorrência, repetição de requisição, rollback, restauração e trilha de auditoria em PostgreSQL descartável.

### 5.4 Precisão

A representação exata do valor (por exemplo, centavos inteiros ou NUMERIC com escala fixa) deve ser escolhida antes da migration. Não usar ponto flutuante binário para valores financeiros. A regra de arredondamento e o destino de resíduos de centavos ainda não foram definidos.

## 6. Decisões pendentes obrigatórias

| ID | Decisão | Estado |
|---|---|---|
| ACU-01 | Escopo do acumulado: global, por sala, por modalidade ou por série | Não definido |
| ACU-02 | Saldo inicial e procedimento de abertura | Não definido |
| ACU-03 | Fonte e fórmula de contribuição por rodada | Não definido |
| ACU-04 | Percentuais de contribuição e distribuição | Não definidos |
| ACU-05 | Aprovação, limites e justificativas para ajustes | Não definido |
| ACU-06 | Rateio de empate por cartela ou por jogador | Não definido |
| ACU-07 | Arredondamento e destinação de resíduos de centavos | Não definidos |
| ACU-08 | Precisão monetária e limite máximo de saldo/prêmio | Não definidos |
| ACU-09 | Processo de confirmação/registro de pagamento e evidência documental | Não definido |
| ACU-10 | Política de estorno quando houver correção de apuração | Não definido |

## 7. Relação com a implementação atual

A migration 021 (`resultados_acumulado_rodada`) registra somente o resultado de elegibilidade da rodada:
- `ELEGIVEL`;
- `PRESERVADO`;
- `SEM_BINGO`.

Ela registra bola, sequência, limite, quantidade de cartelas/jogadores vencedores e data UTC. Não registra valor em R$, saldo inicial, contribuição, ajuste, pagamento nem transporte financeiro entre rodadas.

A regra de corte 40/41 está coberta por testes de integração. O livro-razão descrito neste documento ainda não existe no banco nem no código.

## 8. Critérios de aceite antes de implementar

1. Todas as decisões ACU-01 a ACU-10 devem estar aprovadas ou explicitamente marcadas como fora do primeiro escopo.
2. Modelo relacional e migration aditiva devem ser revisados antes de qualquer aplicação.
3. Testes devem demonstrar saldo não negativo, idempotência, concorrência e imutabilidade.
4. Pagamento deve ser impossível sem resultado de Acumulado elegível e ganhador validado.
5. Empates devem produzir rateio reproduzível, exato e auditável.
6. O histórico deve permitir reconstruir o saldo de qualquer instante.
7. A implantação deve ocorrer primeiro em banco descartável e depois em homologação autorizada.
8. Nenhuma alteração deve ser aplicada ao Neon persistente sem autorização e plano de backup/rollback.
9. Production permanece HOLD até homologação completa.

## 9. Referências

- [Matriz de rastreabilidade da referência Sorteio.exe](MATRIZ-RASTREABILIDADE-REFERENCIA-SORTEIO-LEGADO.md)
- [Pendências técnicas e políticas provisórias](PENDENCIAS-TECNICAS-E-POLITICAS-PROVISORIAS.md)
- [Especificação técnica — agendamento de rodadas](ESPECIFICACAO-AGENDAMENTO-DE-RODADAS.md)

**Conclusão:** a elegibilidade do Acumulado e a regra de preservação entre rodadas estão confirmadas. O saldo progressivo exige livro-razão financeiro, mas o escopo da conta, as contribuições, os percentuais e o rateio ainda não estão definidos. Portanto, não criar lançamentos fictícios, não calcular valores por hipótese e não integrar pagamentos.
