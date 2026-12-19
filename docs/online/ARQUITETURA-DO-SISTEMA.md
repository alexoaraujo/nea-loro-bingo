# Fase 01 — arquitetura lógica, componentes e contratos

Projeto: NEA Loto Bingo Online  
Data: 19/12/2026  
Ramificação: `platform/online-foundation`  
Estado: **ARQUITETURA DE REFERÊNCIA — APROVAÇÃO PENDENTE**  
Produção: **BLOQUEADA**

## 1. Decisão arquitetural proposta

Adotar inicialmente um **monólito modular cliente/servidor**, com fronteiras internas explícitas, API REST e comunicação SignalR/WebSocket. Não iniciar com microsserviços: as regras ainda estão em descoberta e a consistência transacional do sorteio é prioridade.

### Tecnologias propostas

| Camada | Tecnologia | Motivo | Estado |
|---|---|---|---|
| Servidor | .NET 10 LTS / ASP.NET Core | API, injeção de dependência, autorização, tarefas em segundo plano e SignalR | Proposta |
| Cliente web | React + TypeScript | Interface adaptável e multiplataforma | Proposta |
| Aplicativo web instalável | Service Worker + manifesto web | Instalação e experiência móvel | Proposta |
| Persistência | PostgreSQL 18 no Neon exclusivo | Transações, restrições, índices e concorrência | Banco provisionado; estrutura pendente |
| Mapeamento objeto-relacional | EF Core + Npgsql | Migrações e persistência tipada; SQL explícito nos pontos críticos | Proposta |
| Tempo real | ASP.NET Core SignalR | Grupos por sala/rodada e reconexão | Proposta |
| Identidade | OIDC/OAuth 2.1 com Authorization Code + PKCE | Provedor externo e padrão aberto | Proposta; provedor pendente |
| Testes do servidor | xUnit + Testcontainers | Testes unitários e integração com PostgreSQL descartável | Proposta |
| Testes web | Vitest + Playwright | Componentes e testes de ponta a ponta por perfil | Proposta |
| Observabilidade | OpenTelemetry e registros estruturados | Métricas, rastreamento e correlação | Proposta |
| Integração contínua | GitHub Actions | Pipeline versionado e evidência por revisão | Proposta |

Fixar versões exatas no início da Fase 02, após validar SDK, drivers e hospedagem. Não usar dependências com versões flutuantes sem arquivo de bloqueio.

## 2. Contexto e fronteiras

Perfis: Administrador, Operador, Jogador, Auditor e Painel público. Os clientes web acessam a API e o canal em tempo real. Aplicativos PySide6 existentes poderão integrar futuramente por contratos HTTP/SignalR. Nenhum cliente acessará diretamente o PostgreSQL.

Componentes:
- Apresentação: controladores REST e hubs SignalR.
- Aplicação: identidade, salas, sessões, rodadas, cartelas, sorteio, marcações, ganhadores, premiações, auditoria e publicação.
- Domínio: regras versionadas, motor CSPRNG, máquina de estados, avaliador de padrões e eventos.
- Infraestrutura: PostgreSQL, migrações, provedor OIDC, caixa de saída e observabilidade.

## 3. Responsabilidades

**Apresentação:** recebe comandos/consultas autenticados e transmite apenas eventos persistidos. Hubs não contêm regras de negócio nem acesso direto às tabelas.

**Aplicação:** orquestra casos de uso, valida identidade, papéis, associação à sala e estado da rodada; controla transações, idempotência e concorrência.

**Domínio:** contém regras determinísticas e versionadas. O motor não depende de interface, HTTP, ORM ou banco. A máquina de estados rejeita transições inválidas.

**Infraestrutura:** implementa repositórios PostgreSQL, migrações, caixa de saída, identidade, observabilidade e integração externa.

## 4. Fronteira transacional do sorteio

Uma única transação deve:
1. validar rodada e estado;
2. serializar comandos pelo identificador da rodada;
3. selecionar número ainda elegível;
4. inserir evento com sequência;
5. registrar a bola;
6. atualizar projeções necessárias;
7. inserir mensagem na caixa de saída;
8. persistir chave idempotente e resposta.

A publicação SignalR ocorre somente após a confirmação da transação. Se o processo cair antes da confirmação, não há evento publicado. Se cair após a confirmação e antes da transmissão, a caixa de saída permite reprocessar. Se houver entrega duplicada, o cliente deduplica por identificador/sequência.

A rede oferece entrega pelo menos uma vez; não presumir entrega exatamente uma vez.

## 5. Contratos REST propostos

Prefixo inicial: `/api/v1`. OpenAPI será a fonte do contrato.

| Método | Rota | Finalidade |
|---|---|---|
| GET | `/me` | Perfil e permissões |
| GET/POST | `/rooms` | Consultar/criar salas |
| GET | `/rooms/{roomId}` | Consultar sala |
| POST | `/rooms/{roomId}/join` | Entrar na sala |
| GET/POST | `/rooms/{roomId}/sessions` | Consultar/criar sessões |
| POST | `/sessions/{sessionId}/rounds` | Criar rodada |
| GET | `/rounds/{roundId}` | Consultar situação da rodada |
| POST | `/rounds/{roundId}/prepare` | Verificar prontidão |
| POST | `/rounds/{roundId}/open` | Abrir rodada |
| POST | `/rounds/{roundId}/draws` | Sortear próxima bola |
| POST | `/rounds/{roundId}/pause` | Pausar |
| POST | `/rounds/{roundId}/resume` | Retomar |
| POST | `/rounds/{roundId}/claims` | Reivindicar vitória |
| GET | `/rounds/{roundId}/events?after={sequence}` | Recuperar eventos |
| GET | `/rounds/{roundId}/cards` | Consultar cartelas próprias |
| GET | `/rounds/{roundId}/winners` | Consultar ganhadores |
| GET | `/audit/rounds/{roundId}` | Consultar auditoria |

Comandos de alteração devem aceitar `Idempotency-Key`, validar estado/versão e retornar identificador de correlação. Rotas são propostas; não implementar antes da aprovação dos requisitos.

## 6. Contratos SignalR propostos

Hub: `/hubs/bingo`.

Grupos:
- `room:{roomId}`
- `round:{roundId}`
- grupo privado do jogador, quando necessário.

Eventos servidor → cliente:
- `round.state.changed`
- `draw.committed`
- `card.updated`
- `winner.claimed`
- `winner.validated`
- `award.recorded`
- `participant.presence.changed`
- `snapshot.required`

Envelope de evento: identificador, rodada, sequência, tipo, versão do esquema, instante UTC, conteúdo mínimo, hash anterior e hash atual. Nunca transmitir dados privados no grupo público.

## 7. Modelo lógico de dados

Identidade: usuários, papéis, associações e sessões.  
Jogadores: perfis e participação em salas.  
Jogo: modalidades, versões de regras, salas, sessões e rodadas.  
Cartelas: modelos, cartelas, posições, atribuições e marcações.  
Sorteio: eventos, eventos de rodada e registros de idempotência.  
Apuração: reivindicações, resultados e premiações.  
Confiabilidade: caixa de saída.  
Auditoria: eventos imutáveis.

Restrições pretendidas:
- chaves primárias e estrangeiras explícitas;
- unicidade de sequência e número por rodada;
- unicidade de posição por cartela;
- limites e cardinalidade conforme versão da regra;
- índices para rodada/sequência, sala/estado e jogador/rodada;
- transações serializadas em alterações críticas.

Não fixar geometria nem limites numéricos das posições antes da decisão formal. Evitar JSONB para dados que exigem chave estrangeira, unicidade ou consulta frequente.

## 8. Identidade e sessão

Fluxo proposto:
- OIDC Authorization Code + PKCE.
- API valida emissor, público, assinatura, expiração e permissões.
- Preferir sessão BFF com cookie HttpOnly/Secure/SameSite quando a hospedagem permitir; alternativa SPA exige avaliação de armazenamento e rotação de tokens.
- SignalR autentica conexão e autoriza entrada em cada grupo.
- Revogação remove conexões e invalida sessões.
- Painel público recebe acesso somente de leitura e conteúdo minimizado.

Provedor, autenticação multifator, recuperação de conta e retenção de sessão dependem de aprovação.

## 9. Hospedagem e ambientes

Hospedagem ainda não escolhida. O provedor deverá suportar processo persistente ASP.NET Core, WebSocket, verificações de saúde, escala horizontal, PostgreSQL com TLS, cópias de segurança testáveis, rede protegida, gestão de segredos e ambientes segregados.

Não hospedar SignalR em função de curta duração sem suporte explícito a conexões persistentes e estratégia de escala.

Ambientes: local, integração contínua, prévia, homologação e produção. Dados sintéticos em CI/prévia. Nenhum segredo ou dado real será copiado para esses ambientes.

## 10. Estratégia de testes

- Unitários: motor, regras, estados e padrões.
- Propriedades: limites, ausência de repetição e invariantes.
- Integração: PostgreSQL efêmero, restrições, transações e caixa de saída.
- Concorrência: duas instâncias solicitando a próxima bola.
- Recuperação: falhas antes/depois do commit.
- Tempo real: reconexão, cursor, ordenação e duplicidade.
- Segurança: permissões, CSRF, XSS, injeção SQL, limitação e revogação.
- Ponta a ponta: todos os perfis.
- Compatibilidade: matriz de navegadores e dispositivos.

Testes estatísticos auxiliares não substituem a revisão do uso de CSPRNG nem provam aleatoriedade criptográfica.

## 11. Riscos e decisões pendentes

Riscos críticos: regras da cartela não fechadas; corpos SQL antigos ausentes; publicação antes do commit; sorteio duplicado por concorrência/repetição; autorização insuficiente em WebSocket; hospedagem incompatível.

Aprovações necessárias: .NET 10, React/TypeScript/PWA, PostgreSQL/driver, SignalR, provedor OIDC, hospedagem, metas de escala, cópias de segurança, retenção, RTO/RPO, identificadores e matriz de permissões.

## 12. Banco Neon exclusivo

Projeto `nea-loto-bingo-online`, identificador `red-violet-87288642`, PostgreSQL 18.7, região `aws-sa-east-1`, ramificação `main`, banco `nea_loto_bingo`. Inspeção somente de leitura confirmou esquema público sem tabelas ou visões de negócio.

A aplicação, migrações, testes e operações do NEA não podem conectar ao SQL Server legado, projeto Neon `sorteio` ou clone `dbbingo`. A proteção da ramificação não está disponível no plano atual. O banco permanece sem estrutura de negócio; migrações ficam para a Fase 03, após revisão. O papel proprietário nunca será usado pela API.

**Resultado:** arquitetura lógica documentada; contratos propostos, não implementados; modelo conceitual, sem migrações; hospedagem e provedor OIDC pendentes; produção bloqueada.
