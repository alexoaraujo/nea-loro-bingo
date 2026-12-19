# NEA Loto Bingo Online — análise técnica do fluxo legado da rodada

Data da análise: 19/12/2026  
Fonte: `alexoaraujo/sorteio`, ramificação `decompiler`, revisão `815a708848501c6039d9c84e9c52fc0d6fef65ac`.  
Relatório principal: `decompiler/09_SORTEIO/FLUXO_X86_SortearTodasBolas_SP_SORTEIO.md`.

## 1. Escopo e limitações

A análise é estática, baseada em código recuperado, desmontagem x86 e vínculos ADO. Não houve execução dinâmica do binário nem conexão a banco legado. Os corpos T-SQL centrais não foram recuperados; portanto, os efeitos internos das procedures permanecem desconhecidos.

## 2. Preparação da sequência

O código recuperado prepara os números de 1 a 90 e converte os valores para BSTR. A desmontagem indica chamadas a `rtcRandomize` e `rtcRandomNext`, com embaralhamento Fisher–Yates descendente. O cursor de consumo é mantido em memória.

O método legado não usa CSPRNG e não será reutilizado no NEA.

## 3. Consumo por bola

O consumidor avança o cursor, obtém o próximo elemento e chama o vínculo ADO configurado para `sp_SORTEIO`.

Contrato recuperado:
- entradas: `ID_Rodada`, `BolaSorteada`, `Fl_Cancelar`;
- saídas: `Cd_Jogada`, `Qt_JogadoresParaBater`, `Cartela`, `FimRodada`.

O corpo T-SQL não foi recuperado. Não é possível afirmar quais validações, gravações, bloqueios ou transações a procedure executa.

## 4. Finalização da rodada

O cliente chama `sp_FinalizaRodada`, envia `ID_Rodada`, consulta `GanhadoresRodada` associada a `Jogador` e `CadFranquia`, e atualiza `Jogador.Premios` individualmente por SQL montado no cliente.

Limitações:
- corpo de `sp_FinalizaRodada` não recuperado;
- consulta observada não demonstra filtro explícito de cancelamento;
- bloco examinado atualiza `Premios`, não `PremioLiquido`;
- atomicidade/transação não demonstrada;
- SQL concatenado não deve ser reproduzido; novo sistema usará parâmetros e transações.

## 5. Outros vínculos e procedimentos identificados

| Operação | Procedimento/SQL | Dados observados |
|---|---|---|
| Nova rodada | `sp_NovaRodada` | `Cd_Rodada`, `Dt_IniSorteio` |
| Estado da rodada | Atualização de `Rodadas` / `sp_AtuStatusRodada` | Estado, interrupção, identificador |
| Interromper rodada | `sp_InterrompeRodada` | Identificador da rodada |
| Retomar venda | `sp_RestartaVendaRodada` | Identificador da rodada |
| Atualizar tempo | `sp_AtuTempoRodada` | Identificador da rodada |
| Atualizar informações | `sp_AtuInfoRodada_Config` | Data, programação, código |
| Atualizar programação | Atualização de `Programacao` | Situação e data |
| Efetivar cartelas | `sp_EfetivaCompraCartelas` | Quatro parâmetros inteiros de entrada |

A existência de nomes/vínculos não comprova o comportamento integral. `sp_Creditos` aparece em mapa de propriedades sem chamador consolidado; não inferir contrato.

## 6. Correção de associação

A chamada reconstruída efetiva é `sp_SORTEIO`, não `sp_BolaSorteada`. A cadeia `sp_BolaSorteada` aparece em uma desmontagem sem vínculo/chamada correspondente na listagem VB6 examinada. Não inserir esse procedimento no fluxo sem nova evidência.

## 7. Tradução conceitual para o novo domínio

| Conceito antigo | Conceito novo proposto |
|---|---|
| `ID_Rodada` | `round_id` |
| Matriz BSTR de 1..90 | Sequência de números da rodada |
| Contador em memória | Sequência/cursor de sorteio |
| `NBolaAtual` | Evento de bola confirmado |
| `FimRodada` | Transição de estado validada no servidor |
| `GanhadoresRodada` | Resultado da validação de ganhadores |
| `Jogador.Premios` | Registro versionado e auditável de premiação |

A tradução é conceitual. Não mapear estruturas SQL antigas diretamente sem comparar evidências e regras.

## 8. Requisitos derivados

- RE-DRAW-001: números elegíveis sem repetição na rodada.
- RE-DRAW-002: fonte criptograficamente segura.
- RE-DRAW-003: sorteio serializado por rodada.
- RE-DRAW-004: persistir evento e sequência antes da transmissão.
- RE-DRAW-005: unicidade de rodada/sequência e rodada/número.
- RE-DRAW-006: comando idempotente sob repetição/reconexão.
- RE-DRAW-007: recuperar eventos por cursor monotônico.
- RE-DRAW-008: registrar ator, UTC, rodada, sequência e hash.
- RE-ROUND-001: transições autorizadas por máquina de estados no servidor.
- RE-WIN-001: validar padrões contra cartelas e bolas persistidas.
- RE-AWARD-001: premiação somente após resultado validado e auditado.
- RE-SEC-001: substituir SQL concatenado por consultas parametrizadas.

## 9. Pendências críticas da engenharia reversa

- [ ] Recuperar corpos T-SQL de `sp_SORTEIO`, `sp_FinalizaRodada`, `sp_NovaRodada` e auxiliares.
- [ ] Reconciliar estrutura de Rodadas, BolasRodada, Cartelas, GanhadoresRodada, Jogador e Programacao com DDL original disponível.
- [ ] Reconciliar sequência x86 com registros de rodada sintética/histórica somente se houver artefato exportado e autorizado; não conectar bancos legados.
- [ ] Reconstruir regras de marcação e padrões vencedores.
- [ ] Reconstruir distribuição de cartelas sem habilitar fluxo financeiro.
- [ ] Formalizar estados e transições.
- [ ] Registrar divergências entre cliente, procedures e documentação.

## 10. Resultado

**Algoritmo e contrato ADO: confirmados estaticamente.**  
**Regras completas e efeitos no banco: pendentes.**  
**Execução dinâmica do binário: não realizada.**  
**Motor on-line equivalente: não implementado.**
