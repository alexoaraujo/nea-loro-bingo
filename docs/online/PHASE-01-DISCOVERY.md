# NEA Loto Bingo Online — Fase 01: Discovery e Auditoria Inicial

Data: 2026-12-19
Repositório: `alexoaraujo/nea-loro-bingo`
Branch de execução: `platform/online-foundation`
Base imutável desta fase: `main` em `de2675c0f94c1c0ecb40ca1c82f51c7bded2bbeb`
Estado de produção: **HOLD**

## 1. Objetivo e limites

Esta fase estabelece a linha de base verificável do NEA Loto Bingo Online. O escopo é entretenimento. Não se presume apostas, dinheiro real, carteira, depósito ou saque.

A auditoria é documental e de repositório. Não equivale a uma auditoria integral dos binários legados nem a testes de runtime do futuro servidor.

## 2. Estado observado no GitHub

Repositório privado acessível com permissões administrativas.

### Branches observadas em 2026-12-19

| Branch | HEAD observado | Observação |
|---|---|---|
| main | de2675c0f94c1c0ecb40ca1c82f51c7bded2bbeb | Base deste trabalho; não modificar diretamente |
| desktop/alterarconfig-pyside6 | 78d2220641e2add1cbaaf076eb498b1eb28be97e | Linha desktop independente |
| desktop/sorteio-pyside6 | 8cbdb08f96a1d3afc818609b55ff39dce844f9d2 | Linha desktop independente |
| desktop/gerencial-pyside6 | 5523945293ade2b917a2e1b99df8a16f75e9f267 | Linha desktop independente |
| platform/online-foundation | criada nesta execução | Linha isolada para a plataforma online |

PR #1, AlterarConfig, está integrada em main pelo merge commit de2675c0f94c1c0ecb40ca1c82f51c7bded2bbeb. Não foram encontradas outras PRs para este repositório na consulta realizada.

## 3. Inventário técnico existente em main

- Três projetos desktop independentes: `projects/alterarconfig`, `projects/sorteio`, `projects/gerencial`.
- Python + PySide6 + Qt Designer.
- Workflows existentes: `alteraconfig-tests.yml`, `sorteio-tests.yml`, `gerencial-tests.yml` e `desktop-windows-smoke.yml`.
- Documentação de continuidade e evidências do legado em `docs/`.
- A árvore examinada de main não contém solução ASP.NET Core, aplicação web React, API REST, serviço WebSocket/SignalR ou migrations PostgreSQL do Bingo Online.

## 4. Estado dos aplicativos legados reconstruídos

### AlterarConfig
Reconstrução desktop inicial disponível. A equivalência dinâmica do CRIPTO VB6, comportamento de Registro e expansão de StrConexao permanece pendente de comparação byte a byte no Windows isolado. Não habilitar conexão SQL real por inferência.

### Sorteio
Há telas Qt Designer e diálogos recuperados. ActiveX de cartela/painel ainda são placeholders e comandos operacionais estão desabilitados. Não há autorização para executar sorteio real nesta aplicação.

### Gerencial
Há shell MDI e inventário inicial de objetos. Layouts e formulários operacionais ainda aguardam recuperação. Não presumir comportamento de módulos não reconstruídos.

Os três projetos serão preservados; a plataforma online será desenvolvida em módulos próprios. Integração posterior ocorrerá por contratos HTTP/WebSocket, nunca por acesso direto do cliente ao banco.

## 5. Matriz de capacidade da plataforma online

| Capacidade do PROMPT MESTRE | Evidência na árvore main | Estado |
|---|---|---|
| Servidor central | Não localizado | NÃO IMPLEMENTADO |
| API REST | Não localizada | NÃO IMPLEMENTADO |
| WebSocket | Não localizado | NÃO IMPLEMENTADO |
| Motor independente de sorteio online | Não localizado | NÃO IMPLEMENTADO |
| PostgreSQL e migrations | Não localizados | NÃO IMPLEMENTADO |
| Autenticação e papéis | Não localizados | NÃO IMPLEMENTADO |
| Usuários/jogadores | Não localizados | NÃO IMPLEMENTADO |
| Salas e sessões | Não localizadas | NÃO IMPLEMENTADO |
| Rodadas | Apenas reconstrução desktop parcial | NÃO IMPLEMENTADO ONLINE |
| Cartelas e distribuição | Placeholders/contratos legados parciais | NÃO IMPLEMENTADO ONLINE |
| Marcações | Não localizada como serviço online | NÃO IMPLEMENTADO |
| Validação de ganhadores | Não localizada como serviço online | NÃO IMPLEMENTADO |
| Premiações | Regras legadas ainda sob engenharia reversa | NÃO IMPLEMENTADO ONLINE |
| Auditoria append-only | Não localizada | NÃO IMPLEMENTADO |
| Painel público web | Não localizado | NÃO IMPLEMENTADO |
| CI de backend/frontend | Não localizado | NÃO IMPLEMENTADO |

## 6. Decisões de preservação e segurança

1. Não alterar `main` nesta fase.
2. Não mesclar branches desktop entre si nem com a plataforma online.
3. Não alterar ou substituir binários originais do legado.
4. Não conectar o motor a banco legado ou produção.
5. Não tratar pseudocódigo, placeholder ou teste de UI como funcionalidade de negócio pronta.
6. Não versionar credenciais, tokens, cookies ou strings de conexão com segredo.
7. Não publicar resultados de sorteio antes de confirmar persistência transacional.
8. Toda ação operacional deve possuir autorização, idempotência, trilha de auditoria e testes.
9. Production permanece em HOLD até homologação formal.

## 7. Lacunas que bloqueiam implementação funcional

- Distribuição dos números por posição/grupo e geometria visual final da cartela LOTO 90.
- Catálogo de padrões vencedores e prioridade/convivência entre padrões.
- Semântica de rodada: abertura, venda/distribuição, fechamento, sorteio, pausa, encerramento e cancelamento.
- Regras de empate e validação de reivindicações de vitória.
- Regras de premiação sem pressupor dinheiro real.
- Modelo de identidade e papéis.
- Política de reconexão e recuperação de eventos.
- Política de retenção, auditoria, backup e restauração.
- Contratos de interoperabilidade com as aplicações desktop.

As regras do legado devem ser extraídas e reconciliadas com documentação e evidências antes de serem declaradas como regras oficiais do novo produto.

## 8. Critérios de aceite da Fase 01

- [x] Repositório e permissões verificados.
- [x] Branches e HEADs observados registrados.
- [x] Estado de main e PR #1 identificado.
- [x] Inventário de aplicações desktop registrado.
- [x] Ausência de implementação online na árvore main documentada.
- [x] Branch isolada criada a partir de main.
- [ ] Inventário do repositório legado `alexoaraujo/sorteio` conciliado com os contratos de jogo.
- [x] Modalidade do MVP aprovada: LOTO de 90 bolas (1..90), em 2026-12-19.
- [x] Estrutura aprovada: cartela com 15 posições em três grupos de cinco, em 2026-12-19.
- [ ] Distribuição numérica da cartela, geometria visual e padrões vencedores aprovados.
- [ ] ADR de stack e deployment aprovado.
- [ ] Threat model e modelo de dados revisados.

## 9. Resultado

**Fase 01: PARCIALMENTE CONCLUÍDA.**

A linha de base do GitHub e o inventário da árvore main foram verificados. A fase não pode ser declarada concluída enquanto regras de jogo, contratos legados, ADR de stack e threat model não forem reconciliados.

Nenhum teste de backend, banco online, WebSocket ou fluxo de bingo foi executado, pois esses componentes ainda não existem na base auditada.


## 10. Expansão do discovery legado — 2026-12-19

### Repositório SORTEIO

Branch consultada: `decompiler`, HEAD `815a708848501c6039d9c84e9c52fc0d6fef65ac`, árvore com 2.617 caminhos. Foram localizados:
- fontes VB6 recuperadas e formulários `.frm/.frx`;
- desmontagem x86 e contratos COM/ActiveX;
- relatórios SQL em `decompiler/11_SQL/`;
- fluxo x86 de geração/consumo de bolas;
- contratos de TypeLib para `ctrlCartela15.ocx`;
- documentação de estado, timer, programação, finalização e procedures auxiliares.

### Evidências de domínio adicionais

1. **Sorteio:** sequência legada 1..90 e Fisher–Yates descendente usando `Randomize/Rnd` do VB6. Não é CSPRNG.
2. **ADO por bola:** `sp_SORTEIO` recebe `ID_Rodada`, `BolaSorteada`, `Fl_Cancelar` e retorna `Cd_Jogada`, `Qt_JogadoresParaBater`, `Cartela`, `FimRodada`. O corpo T-SQL permanece ausente.
3. **Finalização:** cliente chama `sp_FinalizaRodada(ID_Rodada)`, consulta `GanhadoresRodada` e atualiza `Jogador.Premios` individualmente. Atomicidade e idempotência não comprovadas.
4. **Cartela ActiveX:** `NumerosCartela` aceita SAFEARRAY(BSTR) unidimensional de 15 posições, máscara Integer e BSTR opcional. Isso não revela por si só a geometria, distribuição ou padrão vencedor.
5. **Marcações visuais:** `Sorteado(Long)` usa grupos de cinco para realce visual; não classificar essa lógica visual como regra de premiação.
6. **Padrões ASP:** `Jogo_Ganhador.asp` usa `Cd_Jogada=10` para Linha e `Cd_Jogada=11` para Bingo na página consultada. Não prova catálogo completo nem regras de empate.
7. **Pausa/retomada:** contratos cliente para `sp_InterrompeRodada`, `sp_RestartaVendaRodada` e atualização de status foram identificados; corpos SQL e efeitos internos não foram recuperados.
8. **Compra legada:** `JogarCartelaEfetiva.asp` chama `sp_EfetivaCompraCartelas` com jogador, quantidade, flag de venda antecipada e flag de processamento de pré-reserva. O novo MVP não habilitará compra/pagamento por herança.

### Repositório LOTO / Lotogames legado

Branch `main`, HEAD `d994f92119cf7caa7dd91dc8c374771aeb25dbd2`, 891 caminhos. A árvore contém aplicação ASP clássica, páginas de jogo e módulos .asmx/.NET de BingoNet, CrazyBingo, SuperBingo e VideoBingo, além de DLLs.

Páginas relevantes localizadas:
- `lotogames/jogarbgo/Jogo_Ganhador.asp`
- `lotogames/jogarbgo/JogarCartelaEfetiva.asp`
- `lotogames/jogarbgo/cartela.asp`
- `lotogames/resultados/detalherodada.asp`
- `lotogames/BingoNet.asmx`, `CrazyBingo.asmx`, `SuperBingo.asmx`, `VideoBingo.asmx`

A presença desses artefatos demonstra que o legado contém mais de um subsistema/modalidade. Não presumir que contratos de uma modalidade sejam intercambiáveis. A página `Jogo_Ganhador.asp` concatena parâmetros da query string em SQL dinâmico; o novo backend deverá usar SQL parametrizado e validação estrita. Esta é uma observação de risco no legado, não uma afirmação de vulnerabilidade explorada.

### Reconciliação do banco dbBingo

O banco Neon `dbbingo` consultado é um clone PostgreSQL schema-only: 177 tabelas, 788 constraints (261 CHECK e 527 NOT NULL), zero PK/FK/UNIQUE, zero índices e zero routines no catálogo consultado. As tabelas críticas verificadas estavam vazias.

Os relatórios SQL Server no repositório legado documentam contratos ADO e DDL parcial, mas não disponibilizam os corpos T-SQL das procedures centrais. Portanto, "zero routines" descreve somente o clone PostgreSQL consultado, não prova que a instância SQL Server original não possua procedures.

## 11. Artefatos da Fase 01 publicados nesta branch

- `REQUIREMENTS-CATALOG.md` — requisitos funcionais/não funcionais, prioridade, estado e critérios.
- `BUSINESS-FLOWS-AND-ROUND-STATES.md` — fluxos e máquina de estados proposta.
- `SYSTEM-ARCHITECTURE.md` — componentes, stack, contratos REST/SignalR, modelo lógico e topologia.
- `SECURITY-THREAT-MODEL.md` — STRIDE, papéis, controles e riscos.
- `LEGACY-CARD-CONTROL-EVIDENCE.md` — contrato COM e evidência das 15 posições/3 grupos de cinco.
- `OPEN-DECISIONS-AND-TRACEABILITY.md` — decisões pendentes e rastreabilidade requisito → módulo → teste.

Os documentos são especificações propostas; não são implementação nem evidência de testes executados.

## 12. Revisão de critérios e status

- [x] Inventário inicial do repositório NEA Loto Bingo.
- [x] Inventário inicial do repositório SORTEIO e seus artefatos relevantes.
- [x] Inventário inicial do repositório LOTO/Lotogames.
- [x] Evidências legadas de sorteio, contrato ADO, controle de cartela e finalização organizadas.
- [x] Requisitos funcionais e não funcionais catalogados.
- [x] Fluxos e máquina de estados proposta documentados.
- [x] Arquitetura lógica e contratos propostos documentados.
- [x] Threat model inicial documentado.
- [x] Evidência específica do controle legado de cartela documentada.
- [x] Registro de decisões pendentes e rastreabilidade inicial publicado.
- [x] Modalidade LOTO 90 e estrutura de cartela 15 posições/3 grupos de cinco aprovadas pelo responsável do produto.
- [ ] Distribuição numérica/visual da cartela, padrões vencedores, empates e transições aprovados.
- [ ] Matriz de papéis e permissões aprovada.
- [ ] ADRs de stack, OIDC, hospedagem, SLO, RTO/RPO e retenção aprovados.
- [ ] Threat model revisado e aceito.
- [ ] Matriz de rastreabilidade requisito → teste → evidência aprovada.

**Status da Fase 01: PARTIAL.** O discovery documental e os artefatos de especificação estão publicados. A fase permanece aberta por decisões funcionais e operacionais que não podem ser inventadas pela equipe técnica.


## 13. Decisões do produto recebidas — 2026-12-19

O responsável pelo produto aprovou a modalidade **LOTO de 90 bolas (1..90)** para o MVP e a estrutura da cartela com **15 posições numéricas em três grupos de cinco**. Essas escolhas foram incorporadas ao `REQUIREMENTS-CATALOG.md` e ao `OPEN-DECISIONS-AND-TRACEABILITY.md`. Não se presume distribuição por coluna/faixa nem padrão vencedor a partir dessa aprovação. A Fase 01 permanece **PARTIAL**.


## 14. Banco novo Neon e política de isolamento — 2026-12-19

Foi provisionado projeto Neon exclusivo `nea-loto-bingo-online` (`red-violet-87288642`), PostgreSQL 18, região `aws-sa-east-1`, branch `main` (`br-fragrant-bird-b6uvmxao`), database `nea_loto_bingo`. SQL read-only confirmou versão 18.7, schema `public`, zero tabelas e zero views de aplicação. Nenhum DDL/DML foi executado.

**Proibição explícita:** não conectar a plataforma online, migrações, testes ou clientes ao SQL Server legado, ao Neon `sorteio` ou ao clone de auditoria `dbbingo`. A comparação é documental, usando relatórios já extraídos e contratos recuperados, contra o modelo novo e a inspeção do banco novo vazio.

Foram publicados `NEW-NEON-DATABASE-BASELINE.md`, `DATABASE-COMPARISON-AND-NEW-MODEL.md` e `MVP-UI-COMPONENT-CATALOG.md`. O modelo normaliza cartelas em 15 posições e separa eventos, padrões, reivindicações e validações. Códigos e componentes estão catalogados como propostas, sem regras vencedoras inventadas.

A proteção da branch foi tentada e não está disponível no plano atual do Neon. A tentativa não alterou a branch. Nenhum teste de aplicação foi executado. Fase 01 continua PARTIAL.


## 15. Revisão de evidências de cartela, sorteio e padrões — 2026-12-19

Foi concluída nova leitura estática de fontes recuperadas da branch `decompiler` do repositório `alexoaraujo/sorteio` e de páginas ASP da branch `main` do repositório `alexoaraujo/loto`. A síntese está em [LEGACY-CARD-DRAW-WINNING-RULES-EVIDENCE.md](LEGACY-CARD-DRAW-WINNING-RULES-EVIDENCE.md).

### Conclusões adicionais

- O vetor legado é inicializado com 1..90 e embaralhado por Fisher–Yates descendente usando `Randomize/Rnd` do VB6, sem argumento explícito. O legado não usa CSPRNG e não será reutilizado como motor do NEA.
- O consumidor da sequência chama o binder ADO configurado para `sp_SORTEIO`; o corpo T-SQL permanece ausente.
- O contrato TypeLib de `ctrlCartela15.ocx` declara 15 posições; o dump de `NumerosCartela` percorre três blocos de cinco. Isso reforça a estrutura lógica 3×5 aprovada, mas não aprova distribuição numérica nem layout responsivo final.
- `Sorteado(Long)` executa realce visual por grupo. O realce de quatro/cinco posições restantes não é evidência de vitória.
- `Jogo_Ganhador.asp` apresenta Linha/Bingo para códigos 10/11 naquele fluxo. Não revela as máscaras, geometria, progressão, empate ou catálogo completo.
- `Jogo_MostraCartelas.asp` apresenta `Bola01..Bola15`; não demonstra distribuição numérica por faixa/coluna.
- Foi registrado risco de concatenação de parâmetros da query string em SQL na página ASP de ganhadores; o NEA usará consultas parametrizadas.

### Critérios atualizados

- [x] Algoritmo de embaralhamento legado identificado estaticamente e classificado como não reutilizável.
- [x] Contrato de 15 posições e processamento lógico em três grupos de cinco reconciliados.
- [x] Comportamento visual de marcação separado formalmente da apuração de ganhadores.
- [x] Rótulos Linha/Bingo e códigos 10/11 identificados como evidência local, não regra universal.
- [ ] Distribuição numérica da cartela e restrições por grupo aprovadas.
- [ ] Máscaras/padrões vencedores e progressão aprovados.
- [ ] Política de empate, reivindicação e encerramento aprovada.

**Resultado permanece PARTIAL.** A leitura estática foi documentada; não foram executados binários, testes dinâmicos, testes do futuro motor ou consultas a bancos legados. Nenhuma migration foi aplicada.
