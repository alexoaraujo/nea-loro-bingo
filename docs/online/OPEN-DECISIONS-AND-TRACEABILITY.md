# Fase 01 — registro de decisões pendentes e premissas

Projeto: NEA Loto Bingo Online
Data: 2026-12-19
Estado: **OPEN — requer validação do responsável pelo produto**
Production: **HOLD**

## 1. Premissas que podem orientar o desenho, mas não viram regra sem aceite

| ID | Premissa provisória | Evidência | Tratamento |
|---|---|---|---|
| ASM-001 | Primeira modalidade candidata usa 90 números (1..90) | Sorteio.exe gera vetor 1..90 | Validar se será o MVP exclusivo |
| ASM-002 | Controle de cartela legado tem 15 posições | TypeLib e chamador de ctrlCartela15 | Três grupos de cinco confirmados; distribuição por número pendente |
| ASM-003 | Existem padrões chamados Linha e Bingo | Jogo_Ganhador.asp usa Cd_Jogada 10/11 | Confirmar CadJogada e regra completa |
| ASM-004 | Cliente e servidor legados se comunicam por ADO/stored procedures | Bindings recuperados no VB6 | Corpos T-SQL ausentes; não copiar contratos sem revisão |
| ASM-005 | A nova plataforma inicia com distribuição gratuita | Escopo de entretenimento e sem premissa financeira | Compra/pagamento fora do MVP até autorização explícita |

## 2. Decisões funcionais bloqueadoras

| ID | Decisão necessária | Recomendação técnica provisória | Bloqueia |
|---|---|---|---|
| DEC-GAME-001 | Modalidade do MVP | Bingo 90 bolas legado-compatible | Engine, cartelas, padrões |
| DEC-CARD-001 | Layout e distribuição da cartela | 15 posições em 3 grupos de 5 como template inicial; não gerar até validar faixas | Gerador e validador |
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

A Fase 01 não será marcada ACCEPTED enquanto DEC-GAME-001, DEC-CARD-001, DEC-PATTERN-001, DEC-WIN-001, DEC-ROUND-001 e DEC-ROUND-002 não tiverem resposta formal.

As demais decisões de identidade, hospedagem e SLO podem ser aprovadas no mesmo gate ou antes do início da Fase 02, desde que não se inicie deploy externo.

## 6. Registro de respostas

As respostas devem ser registradas por ID, com data, responsável e justificativa. Alterações posteriores criam nova versão de decisão e não sobrescrevem evidência histórica.
