# Fase 01 — arquitetura lógica, componentes e contratos

Projeto: NEA Loto Bingo Online
Data: 2026-12-19
Branch: `platform/online-foundation`
Estado: **ARQUITETURA DE REFERÊNCIA — APROVAÇÃO PENDENTE**
Production: **HOLD**

## 1. Decisão de arquitetura

Adotar inicialmente um **monólito modular cliente/servidor**, com fronteiras internas explícitas, API REST e comunicação SignalR/WebSocket. Não iniciar com microserviços distribuídos: o domínio ainda está em descoberta, e consistência transacional do sorteio é prioridade maior do que independência de deploy.

### Stack proposta

| Camada | Tecnologia proposta | Justificativa | Estado |
|---|---|---|---|
| Backend | .NET 10 LTS / ASP.NET Core | API, DI, autorização, background workers e SignalR | Proposta |
| Cliente web | React + TypeScript | UI responsiva e ecossistema multiplataforma | Proposta |
| PWA | Service Worker + Web App Manifest | Instalação e experiência mobile compatível | Proposta |
| Persistência | PostgreSQL 18 no Neon dedicado `nea-loto-bingo-online` | Transações, constraints, índices e concorrência; projeto isolado provisionado em Fase 01 | Banco provisionado; schema de domínio pendente |
| ORM | EF Core + Npgsql | Migrations e persistência tipada; SQL explícito em pontos críticos | Proposta |
| Tempo real | ASP.NET Core SignalR | Grupos por sala/rodada e reconexão | Proposta |
| Identidade | OIDC/OAuth 2.1 Authorization Code + PKCE | Provedor externo e padrão aberto | Proposta; provedor pendente |
| Testes backend | xUnit + Testcontainers | Unitários e integração em PostgreSQL descartável | Proposta |
| Testes web | Vitest + Playwright | Componentes e E2E por papel | Proposta |
| Observabilidade | OpenTelemetry + logs estruturados | Métricas, traces e correlação | Proposta |
| CI/CD | GitHub Actions | Pipeline versionado e evidência por commit | Proposta |

Fixar versões exatas no início da Fase 02, depois de validar SDKs, drivers e suporte do ambiente de hospedagem. Não versionar pacotes com faixas flutuantes sem lockfile.

## 2. Diagrama de contexto

```mermaid
flowchart LR
  Admin[Administrador]
  Operator[Operador]
  Player[Jogador]
  Public[Painel público / TV]
  Desktop[Aplicações PySide6 existentes]
  Web[Cliente React / PWA]
  API[ASP.NET Core API]
  RT[SignalR Hub]
  DB[(PostgreSQL)]
  OIDC[Provedor OIDC]
  Obs[Logs / métricas / tracing]

  Admin --> Web
  Operator --> Web
  Player --> Web
  Public --> Web
  Desktop -. integração futura por API .-> API
  Web --> OIDC
  Web --> API
  Web <--> RT
  API --> DB
  RT --> API
  API --> Obs
  RT --> Obs
```

Os aplicativos desktop existentes não terão conexão direta com PostgreSQL. Integração é futura e dependerá de contratos REST/SignalR versionados.

## 3. Diagrama interno de componentes

```mermaid
flowchart TB
  subgraph Presentation
    REST[REST Controllers]
    HUB[SignalR Hubs]
  end
  subgraph Application
    IAM[Identity / Authorization]
    ROOM[Rooms / Sessions]
    ROUND[Round Orchestration]
    CARD[Card Service]
    DRAW[Draw Command Handler]
    MARK[Mark Projection]
    WIN[Winner Validation]
    AWARD[Award Service]
    AUDIT[Audit Service]
    OUTBOX[Outbox Dispatcher]
  end
  subgraph Domain
    Rules[Versioned Game Rules]
    Engine[CSPRNG Draw Engine]
    State[Round State Machine]
    Pattern[Winning Pattern Evaluator]
    Events[Domain Events]
  end
  subgraph Infrastructure
    PG[(PostgreSQL)]
    IdP[OIDC Provider]
    Telemetry[OpenTelemetry]
  end
  REST --> IAM
  REST --> ROOM
  REST --> ROUND
  REST --> CARD
  REST --> DRAW
  REST --> WIN
  REST --> AWARD
  HUB --> IAM
  DRAW --> Engine
  DRAW --> State
  DRAW --> Events
  WIN --> Pattern
  ROUND --> Rules
  DRAW --> PG
  CARD --> PG
  WIN --> PG
  AWARD --> PG
  AUDIT --> PG
  OUTBOX --> PG
  OUTBOX --> HUB
  IAM --> IdP
  REST --> Telemetry
  HUB --> Telemetry
```

## 4. Fronteiras e responsabilidades

### Presentation
- REST recebe comandos e consultas autenticadas.
- SignalR publica somente eventos persistidos e autorizados.
- Hubs não contêm regra de negócio nem acesso direto a tabelas.
- Painel público recebe payload minimizado/read-only.

### Application
- Orquestra casos de uso.
- Verifica identidade, papéis, associação à sala e estado da rodada.
- Abre transações, idempotência e locks.
- Nunca delega autoridade de sorteio ao navegador.

### Domain
- Regras versionadas e determinísticas.
- Engine independente de UI, HTTP, ORM e banco.
- Avaliador de padrões independente do cliente.
- Máquina de estados rejeita transições inválidas.

### Infrastructure
- Repositórios PostgreSQL e migrations.
- Outbox/inbox quando aplicável.
- OIDC, observabilidade e serviços de infraestrutura.
- Segredos injetados por ambiente/secret manager.

## 5. Fronteira transacional do sorteio

A operação crítica deve ter uma única unidade de commit para:
1. validar a rodada e seu estado;
2. obter serialização por round_id;
3. selecionar número ainda elegível;
4. inserir evento com ordinal;
5. inserir o registro de bola;
6. atualizar projeções transacionais necessárias;
7. inserir mensagem na outbox;
8. gravar idempotency key e resposta.

A publicação SignalR acontece somente após commit, por dispatcher que consome outbox. Se o processo cair:
- antes do commit: não existe número publicado nem evento confirmado;
- após commit e antes do broadcast: outbox permanece pendente e será reprocessada;
- após broadcast e antes de marcar outbox como enviada: pode haver entrega duplicada; clientes deduplicam por event_id/sequence.

O cliente deve aceitar entrega pelo menos uma vez, não presumir exactly-once na rede.

## 6. Contratos REST propostos

Prefixo inicial: `/api/v1`. OpenAPI será a fonte de contrato.

| Método | Rota | Caso de uso | Papel típico |
|---|---|---|---|
| POST | `/auth/session` ou callback OIDC | Estabelecer sessão conforme estratégia | Público/Autenticado |
| GET | `/me` | Perfil e permissões | Autenticado |
| GET/POST | `/rooms` | Listar/criar salas | Admin / usuário |
| GET | `/rooms/{roomId}` | Detalhe da sala | Membro |
| POST | `/rooms/{roomId}/join` | Entrar na sala | Jogador |
| GET/POST | `/rooms/{roomId}/sessions` | Listar/criar sessões | Admin/Operador |
| POST | `/sessions/{sessionId}/rounds` | Criar rodada | Admin/Operador |
| GET | `/rounds/{roundId}` | Snapshot da rodada | Membro autorizado |
| POST | `/rounds/{roundId}/prepare` | Validar prontidão | Operador |
| POST | `/rounds/{roundId}/open` | Abrir rodada | Operador |
| POST | `/rounds/{roundId}/draws` | Sortear próxima bola | Operador |
| POST | `/rounds/{roundId}/pause` | Pausar | Operador |
| POST | `/rounds/{roundId}/resume` | Retomar | Operador |
| POST | `/rounds/{roundId}/claims` | Reivindicar vitória | Jogador/Operador conforme política |
| GET | `/rounds/{roundId}/events?after={sequence}` | Recuperar eventos | Membro |
| GET | `/rounds/{roundId}/cards` | Consultar cartelas próprias | Jogador |
| GET | `/rounds/{roundId}/winners` | Consultar ganhadores | Membro autorizado |
| GET | `/audit/rounds/{roundId}` | Auditoria da rodada | Auditor/Admin |

Comandos de alteração devem aceitar `Idempotency-Key`, validar versão/estado e responder com correlation ID. Rotas são propostas; não criar todas antes da aprovação dos requisitos.

## 7. Contratos SignalR propostos

Hub: `/hubs/bingo`.

Grupos:
- `room:{roomId}`
- `round:{roundId}`
- grupo privado de jogador, quando necessário.

Eventos server-to-client:
- `round.state.changed`
- `draw.committed`
- `card.updated`
- `winner.claimed`
- `winner.validated`
- `award.recorded`
- `participant.presence.changed`
- `snapshot.required`

Envelope:
```json
{
  "eventId": "uuid",
  "roundId": "uuid",
  "sequence": 42,
  "eventType": "draw.committed",
  "schemaVersion": 1,
  "occurredAtUtc": "2026-12-19T18:00:00Z",
  "payload": {},
  "previousHash": "hex",
  "eventHash": "hex"
}
```

O payload real será tipado por evento e minimizado. Nunca publicar dados privados de outros jogadores no grupo público.

## 8. Modelo lógico de dados

Entidades propostas:
- Identity: `users`, `roles`, `user_roles`, `sessions`.
- Players: `players`, `room_memberships`.
- Game setup: `game_modes`, `game_rule_versions`, `card_templates`, `winning_patterns`.
- Organization: `rooms`, `game_sessions`, `rounds`.
- Cards: `cards`, `card_cells`, `card_assignments`, `card_marks`.
- Draw: `draw_events`, `round_events`, `idempotency_records`.
- Validation: `winner_claims`, `winner_results`, `awards`.
- Reliability: `outbox_messages`.
- Audit: `audit_events`.

Constraints:
- PK UUID ou BIGINT conforme decisão de identidade e estratégia de distribuição;
- FK em todos os relacionamentos de domínio;
- UNIQUE `(round_id, sequence)`;
- UNIQUE `(round_id, number)` para bolas válidas;
- UNIQUE de idempotency key no escopo ator/operação;
- UNIQUE de posição por cartela;
- constraints de faixa e cardinalidade conforme game_rule_version;
- índice de eventos `(round_id, sequence)`;
- índice de membros `(room_id, player_id, status)`;
- índice de cartelas `(round_id, player_id)`;
- índices parciais para estados ativos conforme plano de consulta.

A geometria e os limites das células não podem ser fixados antes da decisão de modalidade. Evitar JSONB para dados que exigem FK, unicidade ou consulta frequente.

## 9. Identidade e sessão

Fluxo proposto:
- OIDC Authorization Code + PKCE para cliente público.
- API valida issuer, audience, assinatura, expiração e scopes/roles.
- Preferir sessão BFF com cookie HttpOnly/Secure/SameSite para web quando a implantação permitir; se SPA direta, avaliar armazenamento e rotação de tokens com threat model.
- SignalR autentica conexão e revalida autorização ao ingressar em grupo.
- Revogação/banimento remove conexões e invalida sessão.
- Painel público usa identidade de leitura restrita ou endpoint público sem segredo compartilhado permanente.

Provedor OIDC, política de MFA, recuperação de conta e retenção de sessão dependem de decisão do produto.

## 10. Deploy e topologia

Não foi escolhida hospedagem nesta fase.

Requisitos para qualquer provedor:
- processo ASP.NET Core com conexões persistentes para SignalR;
- suporte a WebSocket, timeout e health checks;
- escala horizontal com backplane/serviço gerenciado SignalR ou afinidade quando necessária;
- PostgreSQL com TLS, backups e restore testável;
- rede privada entre backend e banco;
- segredos e rotação fora do Git;
- ambientes Development, Preview/Homologação e Production segregados.

Não hospedar SignalR em função serverless de curta duração sem suporte explícito a conexão persistente e estratégia de escala. O frontend pode usar CDN/hosting estático separado.

## 11. Ambientes

| Ambiente | Dados | Banco | Deploy |
|---|---|---|---|
| Local | sintéticos | PostgreSQL container/local | manual |
| CI | sintéticos efêmeros | PostgreSQL Testcontainers | automático |
| Preview | sintéticos e contas de teste | branch/database isolado | PR aprovado |
| Homologação | massa sintética controlada | instância isolada | aprovação |
| Production | dados reais minimizados | gerenciado e protegido | HOLD até aceite |

Nenhum segredo ou dado real será copiado para Preview/CI.

## 12. Estratégia de testes arquiteturais

- Unit: engine, regras, máquina de estados, avaliador de padrões.
- Property-based: sem repetição, limites, permutação e invariantes de cartela.
- Integration: PostgreSQL real efêmero, constraints, transações e outbox.
- Concurrency: duas instâncias solicitando DrawNext para mesma rodada.
- Recovery: crash antes/depois do commit e reprocessamento da outbox.
- Realtime: reconexão, cursor, ordenação e duplicidade.
- Security: RBAC, CSRF, XSS, SQLi, rate limit, token/session revocation.
- E2E: administrador, operador, jogador, auditor e painel público.
- Compatibility: browser/device matrix.

Testes estatísticos do RNG são auxiliares; não substituem revisão do uso de CSPRNG nem provam aleatoriedade criptográfica.

## 13. Riscos arquiteturais

| Risco | Nível | Mitigação |
|---|---|---|
| Regras de cartela não fechadas | Crítico | Bloquear geração/validação até especificação |
| Corpos SQL legados ausentes | Alto | Obter backup/script/catálogo ou documentar comportamento desconhecido |
| SignalR multi-instância sem backplane | Alto | Definir topologia e executar teste distribuído |
| Broadcast antes do commit | Crítico | Outbox transacional |
| Duplo sorteio por retry/concorrrência | Crítico | Lock, unique constraints e idempotência |
| Sessão e WebSocket sem autorização contínua | Alto | Autenticação e autorização no hub/grupos |
| Hospedagem serverless incompatível | Alto | Selecionar host de processo persistente |
| Herança de fluxo financeiro legado | Alto | Fora do escopo e módulos segregados |

## 14. Decisões que precisam de aprovação

- Confirmar backend .NET 10 + ASP.NET Core.
- Confirmar React + TypeScript + PWA.
- Confirmar PostgreSQL e driver/ORM.
- Confirmar SignalR.
- Escolher provedor OIDC.
- Escolher hospedagem para API/SignalR e PostgreSQL.
- Aprovar metas de escala e SLO.
- Aprovar estratégia de backup, retenção e RTO/RPO.
- Aprovar modelo de identidade (UUID ou BIGINT).
- Aprovar papéis e matriz de permissões.

## 15. Banco Neon dedicado e isolamento do legado

O projeto Neon exclusivo foi provisionado em 2026-12-19: `nea-loto-bingo-online` (`red-violet-87288642`), PostgreSQL 18, região `aws-sa-east-1`, branch `main` (`br-fragrant-bird-b6uvmxao`) e database `nea_loto_bingo`. Inspeção SQL read-only confirmou PostgreSQL 18.7, schema `public`, zero tabelas e zero views de aplicação.

**Regra mandatória:** a aplicação, migrations, testes e operações do NEA não podem conectar ao SQL Server legado, ao projeto Neon `sorteio` ou ao clone `dbbingo`. O legado é consultado apenas por evidências documentais/exportadas. Ver `NEW-NEON-DATABASE-BASELINE.md` e `DATABASE-COMPARISON-AND-NEW-MODEL.md`.

A branch não pôde ser protegida porque o plano Neon atual não oferece proteção de branch. O banco segue sem schema de negócio; migrations ficam para a Fase 03, depois de revisão. O papel owner nunca será usado pela API.

## 16. Resultado

**Arquitetura lógica: documentada.**
**Contratos REST/SignalR: propostos, não implementados.**
**Modelo de dados: conceitual, não migrations.**
**Hospedagem e OIDC: pendentes.**
**Production: HOLD.**
