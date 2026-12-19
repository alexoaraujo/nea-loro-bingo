# NEA Loto Bingo Online — leitura técnica do fluxo legado de rodada

Data da leitura: 2026-12-19
Fonte: `alexoaraujo/sorteio`, branch `decompiler`, commit `815a708848501c6039d9c84e9c52fc0d6fef65ac`.
Relatório principal: `decompiler/09_SORTEIO/FLUXO_X86_SORTearTodasBolas_SP_SORTEIO.md`.
Binário referido no relatório: `Sorteio/Sorteio.exe`, SHA-256 `73cede2c98e088e0259e760f29802894eb3c6085fc2d4704bdc1becd5257b7a3`.
Método da fonte: desmontagem estática x86; o binário não foi executado no trabalho descrito pelo relatório.

## 1. Geração da sequência — comprovado estaticamente

Rotina: VA `0x004BC830`, identificada no mapa como `Proc_15_20_4BC830`. A associação com o nome de alto nível `SortearTodasBolas` é forte, mas o símbolo original não foi restaurado como nome nativo.

1. Inicializa matriz BSTR com valores textuais de 1 a 90.
2. Chama `rtcRandomize` sem argumento explícito.
3. Executa Fisher–Yates descendente: para i de 90 até 1, calcula `j = Fix(i * Rnd()) + 1` e troca A[i] com A[j].
4. Não há repetição na permutação gerada porque o algoritmo troca elementos de um vetor inicialmente único.

**Limite de segurança:** a rotina observada usa o PRNG do runtime VB6, não uma fonte criptograficamente segura. O novo sistema deve usar CSPRNG do runtime moderno e persistir cada resultado antes da publicação.

## 2. Consumo da bola — comprovado estaticamente

Rotina: VA `0x004D0750`, `Proc_15_38_4D0750`.

- Incrementa `Me+0x9C`, associado ao contador de bolas.
- Lê o elemento da matriz em `Me+0x90`.
- Copia para `Me+0xA0`, associado a `NBolaAtual`.
- Converte a bola para UI1 e prepara chamada ADO.
- A relação entre gerador e consumidor é por estado compartilhado e fluxo de eventos/timer; não foi observada chamada direta do gerador para o consumidor.

## 3. Contrato observado de sp_SORTEIO

Binder: VA `0x0049EF10`. Chamador observado em `0x004D13CF`.

- `CommandText = "sp_SORTEIO"`.
- `CommandType = 4` (`adCmdStoredProc`).
- Sete parâmetros ADO.
- Três parâmetros Input:
  1. `ID_Rodada`
  2. `BolaSorteada`
  3. `Fl_Cancelar`
- Quatro parâmetros Output:
  1. `Cd_Jogada`
  2. `Qt_JogadoresParaBater`
  3. `Cartela`
  4. `FimRodada`

O copyback dos quatro parâmetros Output para os argumentos ByRef foi corroborado estaticamente. O corpo T-SQL de `sp_SORTEIO` não está no executável e não foi recuperado neste relatório.

**Não presumir:** DML em `BolasRodada`, geração de `Chave`/`BolaNum`, transação, rollback, cancelamento ou idempotência. Esses efeitos dependem do corpo SQL e de evidência adicional.

## 4. Finalização

Quando `FimRodada` é verdadeiro, o consumidor segue dispatch indireto para `Proc_15_40_4D1D50`.

O handler:
1. chama binder VA `0x004A3EE0`;
2. configura `CommandText = "sp_FinalizaRodada"`, `CommandType=4`;
3. envia `ID_Rodada` como parâmetro Input;
4. depois consulta `GanhadoresRodada` com LEFT JOIN em `Jogador` e `CadFranquia`, filtrando `ID_Rodada`;
5. para cada vencedor, monta SQL dinâmico que atualiza `Jogador.Premios`.

Limites:
- corpo de `sp_FinalizaRodada` não recuperado;
- consulta de vencedores não mostra filtro explícito `Fl_Cancelada`;
- no bloco observado o campo atualizado é `Premios`, não `PremioLiquido`;
- atomicidade/transação não está demonstrada no cliente;
- SQL dinâmico concatenado no legado não deve ser reproduzido; o novo sistema deve usar parâmetros e operações transacionais.

## 5. Outras procedures identificadas no mapa de binders

| Operação | Procedure/SQL | Evidência do contrato |
|---|---|---|
| Nova rodada | `sp_NovaRodada` | `Cd_Rodada`, `Dt_IniSorteio` |
| Estado de rodada | `UPDATE Rodadas` / contexto `sp_AtuStatusRodada` | `StatusRodada`, `Fl_Interrompida`, `ID_Rodada` |
| Interromper rodada | `sp_InterrompeRodada` | `ID_Rodada` |
| Retomar venda | `sp_RestartaVendaRodada` | `ID_Rodada` |
| Atualizar tempo | `sp_AtuTempoRodada` | `ID_Rodada` |
| Atualizar informações de rodada | `sp_AtuInfoRodada_Config` | `Data`, `Id_Programacao`, `Cd_Rodada` InputOutput |
| Atualizar programação | `UPDATE Programacao` / contexto `sp_AtualizaSituacaoProgramacao` | `Situacao`, `Data` |
| Efetivar compra de cartelas | `sp_EfetivaCompraCartelas` | quatro parâmetros Integer Input |

A existência de nomes/binders não prova o comportamento completo dessas operações. `sp_Creditos` aparece no mapa de propriedades, mas sem caller consolidado; não inferir contrato.

## 6. Correção de associação importante

A chamada reconstruída efetiva é para `sp_SORTEIO`, não `sp_BolaSorteada`. A string `sp_BolaSorteada` aparece no PE sem binder/call site correspondente na listagem VB6 examinada. Não inserir esta procedure no fluxo sem nova evidência.

## 7. Tradução para o domínio novo

| Conceito legado | Domínio proposto |
|---|---|
| `ID_Rodada` | `round_id` |
| Matriz BSTR 1..90 | Sequência de números da rodada |
| Contador `Me+0x9C` | `sequence` / cursor de sorteio |
| `NBolaAtual` | Evento de bola confirmado |
| `FimRodada` | Transição de estado validada no servidor |
| `GanhadoresRodada` | Resultado de validação de ganhadores |
| `Jogador.Premios` | Registro de premiação versionado e auditável |

A tradução é conceitual. Não mapear diretamente nomes ou estruturas SQL antigas sem comparar o schema real.

## 8. Requisitos derivados para o novo sistema

- RE-DRAW-001: números elegíveis sem repetição dentro da rodada.
- RE-DRAW-002: fonte criptograficamente segura para geração.
- RE-DRAW-003: sorteio serializado por rodada.
- RE-DRAW-004: persistir evento e sequência antes de publicar.
- RE-DRAW-005: unicidade de `(round_id, sequence)` e `(round_id, number)`.
- RE-DRAW-006: comando idempotente sob retry/reconexão.
- RE-DRAW-007: recuperar eventos por cursor monotônico.
- RE-DRAW-008: registrar ator, instante UTC, rodada, sequência e hash do evento.
- RE-ROUND-001: transições de estado permitidas por máquina de estados server-side.
- RE-WIN-001: validar padrões contra cartelas e bolas persistidas, nunca contra estado enviado pelo cliente.
- RE-AWARD-001: premiação somente após resultado validado e auditado.
- RE-SEC-001: substituir SQL concatenado por comandos parametrizados.

## 9. Pendências críticas da engenharia reversa

- [ ] Obter os corpos T-SQL de `sp_SORTEIO`, `sp_FinalizaRodada`, `sp_NovaRodada` e procedures auxiliares.
- [ ] Inspecionar schema e constraints de `Rodadas`, `BolasRodada`, `Cartelas`, `GanhadoresRodada`, `Jogador`, `Programacao`.
- [ ] Reconciliar a sequência x86 com os registros reais de uma rodada sintética/histórica em ambiente READ-ONLY.
- [ ] Reconstruir regras de marcação e padrões vencedores.
- [ ] Reconstruir fluxo de distribuição/compra de cartelas, sem habilitar operação financeira.
- [ ] Formalizar estados e transições de rodada.
- [ ] Registrar divergências entre código cliente, procedures e documentação.

## 10. Resultado

**Leitura do algoritmo e do contrato ADO: CONFIRMADA ESTATICAMENTE.**
**Regra completa do jogo e efeitos de banco: PENDENTES.**
**Execução dinâmica do binário: NÃO REALIZADA nesta leitura.**
**Motor online equivalente: NÃO IMPLEMENTADO.**
