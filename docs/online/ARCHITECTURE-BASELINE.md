# NEA Loto Bingo Online — baseline arquitetural e ADRs

Data: 2026-12-19
Estado: **PROPOSTA TÉCNICA PARA REVISÃO** — não representa implementação existente.
Production: **HOLD**

## ADR-001 — Backend e API

**Decisão proposta:** .NET 10 LTS + ASP.NET Core Web API.

Motivos:
- Tipagem forte e contratos explícitos entre módulos.
- ASP.NET Core oferece REST, autenticação, autorização, health checks e hosting de serviços de background.
- Separação natural entre Domain/Application/Infrastructure/Api.
- Testabilidade com testes unitários, integração e concorrência.
- Ecossistema adequado a aplicações cliente/servidor com operação contínua.

Alternativa considerada: Python + FastAPI. É tecnicamente viável, mas a escolha proposta prioriza um backend fortemente tipado e o uso integrado de SignalR, DI, middleware e hosted services.

**Status:** proposta; confirmar versão do SDK, runtime e dependências no início da Fase 02.

## ADR-002 — Cliente multiplataforma

**Decisão proposta:** React + TypeScript como cliente web responsivo e PWA.

- Navegadores desktop e mobile como primeira plataforma.
- Layout adaptável para tablets, painéis e Smart TVs com navegador compatível.
- Instalação PWA onde suportada.
- Acessibilidade por teclado, foco, contraste e leitores de tela.
- Os aplicativos PySide6 existentes permanecem separados e poderão consumir a API por adaptadores HTTP/SignalR após estabilização dos contratos.

Aplicativos nativos Android/iOS só serão considerados após validar a experiência PWA e os requisitos de notificações/distribuição. Não duplicar regras de jogo no cliente.

## ADR-003 — Persistência

**Decisão proposta:** PostgreSQL, versão suportada e fixada no ambiente de execução.

- EF Core + Npgsql ou SQL parametrizado em repositórios específicos.
- Migrations versionadas e revisadas.
- Papéis separados: owner/migrator/runtime/audit-reader.
- Runtime sem privilégios DDL.
- TLS obrigatório fora de ambientes locais descartáveis.
- Constraints e transações como última linha de integridade.
- Backup com teste de restauração, não apenas confirmação de job.

A escolha final da versão do PostgreSQL será registrada na Fase 02 após validar suporte de driver, runtime e ambiente gerenciado.

## ADR-004 — Tempo real

**Decisão proposta:** ASP.NET Core SignalR, com WebSockets como transporte preferencial e fallback conforme plataforma.

REST permanece responsável por comandos e consultas duráveis. SignalR publica notificações derivadas de eventos já confirmados no banco.

Não publicar uma bola antes do commit da transação que registra o evento.

Cada evento tem identificador, rodada, sequência monotônica, tipo, timestamp UTC, versão do schema e hash anterior/hash atual. O cliente reconecta enviando o último número de sequência conhecido e recupera lacunas via endpoint REST antes de retomar o stream.

## ADR-005 — Motor de sorteio

Motor como biblioteca de domínio independente, sem dependência de UI, HTTP ou ORM.

- CSPRNG via API criptográfica do runtime.
- Permutação sem reposição para o conjunto configurado da rodada.
- Limites e regras definidos por modalidade versionada.
- A sequência/evento é gravada em transação serializada por rodada.
- Constraint única `(round_id, sequence)` e `(round_id, number)`.
- Bloqueio/controle de concorrência no servidor para impedir dois sorteios simultâneos.
- Persistir antes de publicar.
- Evento append-only e encadeamento SHA-256 para detectar alteração posterior.
- Reexecução idempotente de comandos por chave de idempotência.
- Recuperação de clientes por cursor de eventos.

O cliente nunca escolhe, calcula ou confirma o número sorteado. Não expor endpoint de sorteio ao papel jogador.

## ADR-006 — Arquitetura inicial

Monólito modular no início, com fronteiras internas claras. Separar em serviços independentes somente quando carga, isolamento ou operação justificarem.

Módulos de domínio:
1. Identity & Access
2. Players
3. Rooms
4. Sessions
5. Rounds
6. Cards
7. Draw Engine
8. Marks
9. Winning Patterns
10. Winners & Awards
11. Realtime
12. Audit
13. Reporting
14. Administration

Infraestrutura:
- API REST
- SignalR hubs
- PostgreSQL
- worker de tarefas agendadas
- observabilidade (logs estruturados, métricas e tracing)
- CI/CD e ambientes Development, Preview/Staging e Production (HOLD)

## 1. Fluxo crítico de sorteio

1. Operador autenticado solicita o próximo sorteio para uma rodada aberta.
2. API valida papel, estado da rodada, modalidade, limite e idempotency key.
3. Application Service obtém lock transacional da rodada.
4. Engine gera número elegível com CSPRNG e valida ausência de repetição.
5. Transação grava evento, número, sequência e auditoria.
6. Banco confirma commit.
7. Outbox/event dispatcher publica evento pelo SignalR.
8. Clientes atualizam painel/cartelas; clientes desconectados recuperam por cursor.
9. Validação de ganhador consulta somente números e marcações persistidos.

Falha antes do commit: nenhum evento é publicado. Falha depois do commit e antes da publicação: outbox/retry publica o mesmo evento, sem novo sorteio. Repetição de comando com a mesma idempotency key retorna o resultado já persistido.

## 2. Modelo de dados inicial (conceitual)

- `users`: identidade interna, status e timestamps.
- `roles`, `user_roles`: papéis e permissões.
- `players`: perfil de jogador ligado a user.
- `rooms`: sala, modalidade, capacidade e status.
- `room_memberships`: participação e papel na sala.
- `sessions`: sessão de jogo/atividade, calendário e estado.
- `rounds`: sala, sessão, modalidade/versionamento, estado e timestamps.
- `card_templates`: definição/versionamento da cartela.
- `cards`: instância de cartela, jogador e rodada.
- `card_cells`: posição e número; posição livre explicitamente representada.
- `draw_events`: sequência imutável de números sorteados.
- `round_events`: log de transição de estado e ações operacionais.
- `card_marks`: marcações derivadas/solicitadas com origem e ator.
- `winning_patterns`: padrões versionados por modalidade.
- `winner_claims`: reivindicações e resultado de validação.
- `awards`: premiações não monetárias ou registro configurável, sem pressupor dinheiro.
- `audit_events`: trilha append-only de segurança e administração.
- `outbox_messages`: publicação confiável após commit.

Constraints essenciais:
- unicidade de número e sequência por rodada;
- unicidade da posição por cartela;
- unicidade de número por cartela quando a regra da modalidade exigir;
- FK entre cartela, jogador e rodada;
- FK de evento para rodada;
- CHECK de estados e limites;
- índices por `room_id/status`, `round_id/sequence`, `player_id/round_id`, `created_at`;
- transações serializadas nas mudanças críticas.

O esquema físico dependerá das regras formais da cartela e da modalidade. Não congelar colunas antes de validar as variações do legado.

## 3. Segurança e threat model inicial

| Ameaça | Controle requerido |
|---|---|
| Jogador tentar sortear ou alterar estado | Autorização server-side por papel e estado |
| Número duplicado/concorrente | Lock transacional + constraints únicas |
| Replay de comando | Idempotency key + escopo de ator/rodada |
| Cliente manipular cartela | Cartela e marcação autoritativas no servidor |
| Evento publicado sem persistência | Outbox transacional |
| Alteração de histórico | Append-only, hash chain, papel de auditoria e backup |
| Vazamento de credenciais | Secret manager, rotação, redaction e nunca registrar senhas |
| Abuso de API/WebSocket | Rate limits, quotas, validação de origem e limites de payload |
| Sequestro de sessão | Cookies seguros quando aplicável, expiração, revogação e proteção CSRF |
| Escalada de privilégio | RBAC, menor privilégio e testes negativos |
| Indisponibilidade | Health checks, timeout, retry controlado, backup e restore testado |

## 4. Observabilidade e operação

- Logs JSON com correlation ID, user ID interno e round ID; nunca incluir tokens, senha ou payload sensível.
- Métricas: conexões, latência, falhas de publicação, fila outbox, duração de transação, conflitos de concorrência, eventos por rodada.
- Tracing distribuído para API, banco e publicação.
- Health endpoints separados: liveness e readiness.
- Alertas para divergência de sequência, falha de backup, fila outbox crescente e erro de integridade.
- Retenção de auditoria documentada e testada.

## 5. Pontos pendentes de decisão

- Modalidades e limites numéricos efetivamente suportados.
- Geometria da cartela e regra de casa livre.
- Padrões vencedores e coexistência de ganhadores.
- Política de venda/distribuição: manter distribuição gratuita habilitada por padrão; qualquer compra fica fora do escopo até decisão explícita e revisão jurídica/comercial.
- Regra de empate, reivindicação e prazo de contestação.
- Semântica e permissões de pausa/cancelamento/retomada.
- Infraestrutura de hospedagem e regiões.
- Provedor OIDC e política de sessão.
- Escala alvo, simultaneidade e retenção.
- Estratégia de notificações push e TVs.

## 6. Critério para aprovar os ADRs

Aprovação depende de:
- validação das regras de jogo extraídas do legado;
- revisão de segurança;
- estimativa de carga e orçamento de infraestrutura;
- confirmação de compatibilidade de versões;
- plano de teste e migração;
- aprovação do mantenedor.

Até aprovação, esta arquitetura é uma baseline proposta e não uma implementação funcional.
