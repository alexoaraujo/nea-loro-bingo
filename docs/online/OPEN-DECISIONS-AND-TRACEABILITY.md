# Fase 01 — registro de decisões e rastreabilidade

Projeto: NEA Loto Bingo Online
Data: 2026-12-19
Estado: **OPEN — decisões iniciais de modalidade e estrutura de cartela aprovadas; demais decisões pendentes**
Production: **HOLD**

## 1. Premissas que podem orientar o desenho, mas não viram regra sem aceite

| ID | Premissa provisória | Evidência | Tratamento |
|---|---|---|---|
| ASM-001 | LOTO de 90 bolas é a modalidade exclusiva do MVP; universo 1..90 | Decisão formal do responsável pelo produto em 2026-12-19; compatível com vetor legado 1..90 | **Substituída por DEC-GAME-001 aprovado** |
| ASM-002 | Cartela do MVP possui 15 posições numéricas em três grupos de cinco | Decisão formal do responsável pelo produto em 2026-12-19; TypeLib confirma 15 posições e controle em grupos de cinco | **Substituída por DEC-CARD-001 aprovado**; distribuição numérica permanece pendente |
| ASM-003 | Existem padrões chamados Linha e Bingo | Jogo_Ganhador.asp usa Cd_Jogada 10/11 | Confirmar CadJogada e regra completa |
| ASM-004 | Cliente e servidor legados se comunicam por ADO/stored procedures | Bindings recuperados no VB6 | Corpos T-SQL ausentes; não copiar contratos sem revisão |
| ASM-005 | A nova plataforma inicia com distribuição gratuita | Escopo de entretenimento e sem premissa financeira | Compra/pagamento fora do MVP até autorização explícita |

## 2. Decisões funcionais bloqueadoras

| ID | Decisão necessária | Recomendação técnica provisória | Bloqueia |
|---|---|---|---|
| DEC-GAME-001 | Modalidade do MVP | LOTO de 90 bolas, universo 1..90, sem repetição na rodada | **APPROVED — responsável pelo produto, 2026-12-19**. Engine e cartelas podem adotar esta modalidade; padrões ainda pendentes |
| DEC-CARD-001 | Estrutura da cartela do MVP | 15 posições numéricas organizadas em 3 grupos de 5; distribuição por posição/grupo não presumida | **APPROVED — responsável pelo produto, 2026-12-19** para estrutura; distribuição e geometria visual exata continuam pendentes |
| DEC-PATTERN-001 | Padrões vencedores | Reconstituir Linha/Bingo via CadJogada e procedures/SQL | Marcação e ganhadores |
| DEC-WIN-001 | Empates e múltiplos ganhadores | Registrar todos os vencedores válidos no mesmo evento de apuração; confirmar política | Finalização e prêmio |
| DEC-ROUND-001 | Encerramento da rodada | Encerrar por regra versionada, nunca por contador presumido | Máquina de estados |
| DEC-ROUND-002 | Pausa, interrupção e retomada | Distinguir pausa do jogo e interrupção de distribuição/venda | Operação |
| DEC-CARD-002 | Quantidade máxima de cartelas por jogador | Definir limite por sala/modalidade; sem default arbitrário | Distribuição |
| DEC-DIST-001 | Distribuição | Gratuita e controlada no MVP | Cadastro/atribuição |
| DEC-AWARD-001 | Natureza da premiação | Prêmio simbólico/não monetário configurável | Premiações |
| DEC-ACCESS-001 | Papéis e poderes | Admin, Operador, Auditor, Jogador e Painel público | IAM/RBAC |
| DEC-IAM-001 | Provedor OIDC e MFA | Escolher provedor com Authorization Code + PKCE; MFA obrigatório para admin/operador | Identidade |
| DEC-HOST-001 | Hospedagem backend/SignalR | Host persistente com WebSocket e escala multi-instância | Deploy |
| DEC-SLO-001 | Capacidade, latência e disponibilidade | Aprovar usuários simultâneos, p95, RTO/RPO e retenção | Teste de carga/infra |
| DEC-PRIV-001 | Privacidade e retenção | Minimização de dados e prazos documentados | Dados pessoais |

## 3. Decisões técnicas propostas

| ID | Proposta | Estado |
|---|---|---|
| ADR-001 | .NET 10 LTS + ASP.NET Core | Proposta; aprovação pendente |
| ADR-002 | React + TypeScript + PWA | Proposta; aprovação pendente |
| ADR-003 | PostgreSQL + EF Core/Npgsql | Proposta; versão e grants pendentes |
| ADR-004 | SignalR com WebSocket preferencial | Proposta; topologia pendente |
| ADR-005 | Engine de domínio independente com CSPRNG | Proposta |
| ADR-006 | Monólito modular inicialmente | Proposta |
| ADR-007 | Outbox transacional para broadcast confiável | Proposta |
| ADR-008 | Eventos append-only com hash chain | Proposta; gestão de chave/ancoragem pendente |
| ADR-009 | Banco dedicado Neon `nea-loto-bingo-online`, PostgreSQL 18, sem conexão ao legado | Provisionado em 2026-12-19; isolamento aprovado como restrição de arquitetura |
| ADR-010 | Modelo relacional novo e normalizado; legado usado somente por evidência documental | Proposta documentada; migrations pendentes |
| ADR-011 | Catálogo de componentes responsivos e códigos de domínio próprios | Proposta UX/domínio; implementação pendente |

## 4. Rastreabilidade inicial

| Requisito | Módulo | Teste obrigatório | Evidência |
|---|---|---|---|
| FR-IAM-001..005 | Identity & Access | E2E login, logout, revogação e RBAC | SECURITY-THREAT-MODEL |
| FR-ROOM-001..002 | Rooms | ciclo de vida e concorrência de membros | BUSINESS-FLOWS-AND-ROUND-STATES |
| FR-ROUND-001..004 | Rounds | máquina de estados, restart e idempotência | BUSINESS-FLOWS-AND-ROUND-STATES; LEGACY-ROUND-FLOW |
| FR-CARD-001..006 | Cards | propriedade, unicidade, faixa e associação | LEGACY-CARD-CONTROL-EVIDENCE |
| FR-DRAW-001..009 | Draw Engine | permutação, CSPRNG, concorrência, crash/retry | LEGACY-ROUND-FLOW |
| FR-MARK-001..002 | Marks | projeção determinística e autorização de correção | LEGACY-CARD-CONTROL-EVIDENCE |
| FR-PATTERN-001 / FR-WIN-001..003 | Winning Patterns / Winners | vitória, não vitória, empate e simultaneidade | Jogo_Ganhador.asp; catálogo CadJogada pendente |
| FR-AWARD-001..003 | Awards | duplicidade, retificação e acesso | LEGACY-ROUND-FLOW |
| FR-RT-001..004 | Realtime | outbox, reconexão, cursor, duplicidade | SYSTEM-ARCHITECTURE |
| NFR-SEC-* | Security | SAST/DAST e testes negativos | SECURITY-THREAT-MODEL |
| NFR-DATA-* | Persistence/Audit | migrations, constraints, restore e cadeia hash | SYSTEM-ARCHITECTURE |

## 5. Gate de aprovação

DEC-GAME-001 e DEC-CARD-001 foram respondidas e aprovadas em 2026-12-19. A Fase 01 não será marcada ACCEPTED enquanto DEC-PATTERN-001, DEC-WIN-001, DEC-ROUND-001 e DEC-ROUND-002 não tiverem resposta formal. A distribuição numérica da cartela permanece um subitem bloqueador de DEC-CARD-001 e deve ser formalizada antes de implementar o gerador/validador.

As demais decisões de identidade, hospedagem e SLO podem ser aprovadas no mesmo gate ou antes do início da Fase 02, desde que não se inicie deploy externo.

## 6. Registro de respostas

| Data | Responsável | ID | Resposta | Justificativa/limite |
|---|---|---|---|---|
| 2026-12-19 | Responsável pelo produto | DEC-GAME-001 | Aprovado: LOTO de 90 bolas (1..90) para o MVP | Alinha o MVP ao fluxo legado de 90 números; não valida por si só todos os padrões legados |
| 2026-12-19 | Responsável pelo produto | DEC-CARD-001 | Aprovado: 15 posições numéricas em três grupos de cinco | Confirma estrutura; não define distribuição numérica, geometria visual exata ou padrões vencedores |

As respostas devem ser registradas por ID, com data, responsável e justificativa. Alterações posteriores criam nova versão de decisão e não sobrescrevem evidência histórica.


## 7. Nova regra de isolamento e registro técnico — 2026-12-19

O responsável pelo produto determinou que o banco legado não será utilizado e que a comparação será feita com o banco novo no Neon. Foi provisionado `nea-loto-bingo-online` (`red-violet-87288642`), PostgreSQL 18, database `nea_loto_bingo`, branch `main` (`br-fragrant-bird-b6uvmxao`). Inspeção read-only: versão 18.7, zero tabelas/views de aplicação.

A aplicação não pode conectar ao SQL Server legado, projeto Neon `sorteio` ou clone `dbbingo`. A auditoria legada permanece restrita a documentação e artefatos exportados. ADR-009 registra o banco dedicado; ADR-010 registra o modelo novo; ADR-011 registra o catálogo UX/componentes.

A Fase 03 deverá criar papéis separados (owner, migrator, runtime e audit reader), aplicar migrations somente no projeto dedicado e provar que runtime não tem DDL. O plano Neon atual não permite proteger branch; essa limitação foi registrada.


## 9. Revisão das evidências de cartela e apuração — 2026-12-19

A evidência detalhada está em [LEGACY-CARD-DRAW-WINNING-RULES-EVIDENCE.md](LEGACY-CARD-DRAW-WINNING-RULES-EVIDENCE.md).

Atualizações de interpretação:
- O Fisher–Yates VB6 com `Randomize/Rnd` foi identificado estaticamente, mas não atende ao requisito CSPRNG do novo motor; não reutilizar código legado.
- O controle ActiveX percorre três grupos de cinco posições; isso confirma a estrutura 3×5, não a distribuição numérica nem o layout final em dispositivos.
- O estado “armado” do controle é realce visual. Não pode disparar vitória nem ser mapeado automaticamente para `PATTERN_LINE`.
- `Cd_Jogada=10/11` com rótulos Linha/Bingo foi encontrado na página ASP específica. Máscaras, geometria, progressão, coexistência, prioridade e empate continuam desconhecidos.
- O cliente chama `sp_SORTEIO`, mas o corpo T-SQL não foi recuperado. Persistência e atomicidade legadas permanecem não comprovadas.

### Decisões ainda bloqueadoras

| ID | Pergunta | Estado após evidência | Próxima evidência/aceite |
|---|---|---|---|
| DEC-CARD-003 | Como os 90 números são distribuídos nas 15 posições e nos 3 grupos? | OPEN | Contrato de geração recuperado ou regra nova aprovada, com exemplos e propriedades |
| DEC-CARD-004 | Qual a geometria visual final? | OPEN | Aprovar 3 grupos/linhas, ordem de leitura, acessibilidade e renderizações |
| DEC-PATTERN-001 | Quais posições formam Linha e Bingo? | OPEN | Máscaras/algoritmo de apuração e casos positivos/negativos aprovados |
| DEC-PATTERN-002 | Há progressão, coexistência ou precedência entre padrões? | OPEN | Regra de produto versionada |
| DEC-WIN-001 | Como resolver empate e múltiplos ganhadores? | OPEN | Política de simultaneidade e reivindicações concorrentes aprovada |
| DEC-ROUND-003 | O que acontece se todas as 90 bolas forem sorteadas sem padrão válido? | OPEN | Regra de encerramento/cancelamento aprovada |

Nenhuma dessas regras deve ser inferida do estado visual do ActiveX ou dos códigos legados sem corpo de procedure.
