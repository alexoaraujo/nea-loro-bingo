# Identidade, autorização e comunicação em tempo real

## Objetivo

A API valida tokens JWT emitidos por um provedor OIDC externo. A API não recebe senhas, não emite tokens e não cria contas locais. O provedor de identidade é a autoridade para autenticação; a API valida emissor, audiência, assinatura e validade. Para o tenant Auth0, a API também converte permissões RBAC confiáveis do claim `permissions` em papéis internos usados pelas políticas existentes.

## Configuração

Definir no ambiente do servidor, sem versionar segredos:

- `NEA_OIDC_AUTHORITY`: URL HTTPS do emissor OIDC (issuer/authority).
- `NEA_OIDC_AUDIENCE`: audiência exata destinada à API.
- `NEA_OIDC_ROLE_CLAIM_TYPE`: nome da reivindicação de papel; padrão `role`.
- `NEA_DATABASE_URL`: conexão exclusiva do papel de execução da aplicação, nunca do proprietário/migrador.

Configuração Auth0 homologada em nível de tenant/API (não equivale à homologação integrada):

- Tenant: `https://nea-loto-bingo.us.auth0.com/`.
- SPA: `NEA Loto Bingo - Web`, Authorization Code + PKCE, sem client secret.
- API/audience: `https://api.nea-loto-bingo.com`, assinatura RS256, access token de 3.600 segundos.
- API: `enforce_policies=true` e `token_dialect=access_token_authz`; os tokens devem conter o claim `permissions`.
- SPA solicita `openid profile email` e os 18 escopos registrados na API (`read:profile`, `read:rooms`, `create:rooms`, `update:rooms`, `read:rounds`, `create:rounds`, `schedule:rounds`, `start:rounds`, `draw:balls`, `read:cards`, `assign:cards`, `mark:cards`, `validate:winners`, `read:history`, `read:audit`, `manage:users`, `manage:prizes`, `manage:settings`), e envia a audiência da API no parâmetro `audience`. O Auth0 aplica RBAC e limita as permissões efetivamente concedidas ao usuário.
- O exemplo de desenvolvimento usa `http://localhost:5173/`; cadastrar essa URL também em Allowed Callback URLs, Allowed Logout URLs, Allowed Web Origins e Allowed Origins (CORS) na aplicação Auth0 antes de executar o Vite.

### Mapeamento de permissões Auth0 para papéis

A classe `Auth0PermissoesClaimsTransformation` mantém compatibilidade com as políticas legadas. Quando o token não contém um claim `role` confiável, o backend deriva um único papel pelo marcador exclusivo existente na matriz atual de permissões: `manage:settings` → `administrador`; `draw:balls` → `operador`; `read:audit` → `auditor`; `mark:cards` → `jogador`. A precedência é administrador, operador, auditor e jogador. A matriz atual atribui esses marcadores de forma compatível: administrador tem todas as 18 permissões; operador tem `draw:balls`; auditor tem `read:audit`; jogador tem `mark:cards`. Não enviar permissões nem papéis em campos controlados pelo cliente.

O metadata OIDC e as chaves JWKS são obtidos pelo middleware JwtBearer. Metadados HTTPS são obrigatórios. Não desabilitar validação de emissor, audiência, assinatura ou expiração.

## Papéis e políticas

Papéis reconhecidos (minúsculos, sem acentos):

- `administrador`: administração integral.
- `operador`: operações de sala e rodada, sem administração de identidade.
- `jogador`: acesso às próprias cartelas e sessões.
- `auditor`: leitura de trilhas e relatórios, sem comandos de jogo.

Políticas registradas:

- `Administrador`: administrador.
- `Operador`: administrador ou operador.
- `Jogador`: administrador, operador ou jogador.
- `Auditor`: administrador ou auditor.

A política global de fallback exige usuário autenticado. Rotas públicas devem declarar explicitamente `AllowAnonymous`; no momento, somente saúde e prontidão são públicas. Novas rotas não ficam públicas por omissão.

## Endpoints e transporte

- `GET /api/v1/saude`: público; verifica processo HTTP.
- `GET /api/v1/prontidao`: público; verifica conectividade PostgreSQL.
- `GET /api/v1/identidade`: autenticado; retorna identificador `sub`, nome e papéis do token.
- `POST /api/v1/rodadas/{rodadaId}/participantes`: somente administrador/operador; associa o `sub` informado a uma rodada existente e registra quem fez a associação.
- `POST /api/v1/rodadas/{rodadaId}/participantes/revogacoes`: somente administrador/operador; revoga a associação e registra o ator e o instante.
- `GET /api/v1/rodadas/{rodadaId}/eventos?aposSequencia=0&limite=100`: recupera eventos persistidos; jogador precisa estar associado à rodada; administrador, operador e auditor têm leitura privilegiada.
- `/hubs/bingo`: SignalR autenticado; o identificador SignalR do cliente é derivado exclusivamente do claim OIDC `sub`.

## Autorização de destinatários SignalR

A migration `005_participantes_rodada.sql` cria `participantes_rodada`, com chave composta rodada/usuário e trilha de associação e revogação. O repositório oferece associação idempotente, revogação e consulta de participantes ativos.

A trilha `eventos_rodada` reúne transições e bolas sorteadas em sequência única e crescente por rodada. O endpoint de recuperação pagina por `aposSequencia`, permitindo que o cliente recupere eventos perdidos após reconexão. A bola mantém também sua sequência própria de sorteio.

O publicador da Outbox consulta a lista de participantes ativos no PostgreSQL para cada mensagem e envia por `Clients.Users`. Reserva até cinco mensagens por lote por até dez minutos, para que o backoff limitado não ultrapasse a reserva durante o processamento sequencial do lote. Não usa grupo público por rodada nem aceita que o cliente escolha a própria audiência. A consulta de destinatários é refeita a cada evento; uma revogação impede entregas consultadas depois da revogação. Uma mensagem já em trânsito no instante da revogação pode completar sua entrega.

Quando não há participantes ativos, a mensagem permanece pendente e é tentada novamente, em vez de ser descartada. O publicador utiliza reserva concorrente, registro de falhas e backoff exponencial limitado. A entrega é pelo menos uma vez: clientes devem deduplicar usando o identificador de evento contido no payload e reconciliar lacunas por sequência.

Para clientes WebSocket que não conseguem enviar cabeçalho de autorização durante o handshake, o middleware aceita `access_token` na query string somente no caminho do Hub. Exigir HTTPS/WSS, redigir query strings dos logs e nunca registrar tokens. Não enviar tokens a outros caminhos.

## Contrato do provedor

O provedor deve emitir tokens de acesso destinados à audiência configurada, com `iss`, `aud`, `exp`, `sub` e papéis confiáveis. O mapeamento do claim de papéis é configurável. Não aceitar papel enviado pelo cliente em corpo, query string, cabeçalho personalizado ou cookie não validado.

O cadastro e a atribuição de papéis devem ser feitos no provedor OIDC ou por processo administrativo confiável. A API não promove usuários nem confia em metadados de perfil editáveis pelo próprio jogador.

## Evidência de homologação Auth0 real — 22/12/2026

A execução GitHub Actions `51128243089` utilizou o tenant `nea-loto-bingo.us.auth0.com`, a SPA real e o middleware OIDC da API:

- Preflight dos oito GitHub Secrets: PASS.
- Build e inicialização da API .NET 10: PASS.
- Inicialização da SPA e navegador Chromium: PASS.
- Conta Administrador: login Auth0 concluído; consentimento inicial concedido; validação local de `iss`, `aud`, `exp`, claim `permissions`, `GET /api/v1/identidade`, papel derivado e matriz das três políticas protegidas passou. A ausência intencional de PostgreSQL foi tratada como HTTP 503 para operações autorizadas.
- Conta Operador: autenticação recusada pelo Auth0 com `Wrong email or password`. Não classificar como falha de RBAC; revisar a credencial armazenada no secret `NEA_AUTH0_E2E_OPERATOR_PASSWORD`.
- Jogador e Auditor: não executados nessa tentativa, pois o teste interrompe ao primeiro login recusado.
- A matriz dos quatro papéis permanece incompleta; não declarar homologação real aprovada.

A instrumentação de diagnóstico registra apenas origem/caminho e texto de erro sanitizado; não registra senha nem access token. Commits de correção da automação: `ff8a407b`, `8b1441ff`, `117f67ab`, `cd4f91af` e `e7d2a003`. PR #18 permanece aberto, sem merge.

## Limitações e pendências

- A configuração real do tenant/provedor e a emissão de tokens de teste ainda não foram ligadas ao ambiente de homologação.
- A transformação de permissões Auth0 para papéis foi adicionada na branch de integração. A execução CI 50849212032 concluiu com sucesso 73 testes de persistência PostgreSQL, 42 testes de domínio e 54 testes HTTP da API; isso valida tokens sintéticos assinados pela suíte, não a emissão do tenant Auth0 real.
- A presença e o conteúdo do claim `permissions` ainda precisam ser inspecionados em token real emitido pelo tenant, sem compartilhar o token. A validação de descoberta/JWKS com o tenant real e testes negativos de emissor, audiência, expiração, assinatura e rotação JWKS continuam necessários.
- A suíte HTTP atual contém testes de acesso anônimo (401), validação de emissor/audiência/expiração/assinatura, mapeamento RBAC Auth0 simulado, separação de papéis (403), indisponibilidade do banco (503) e negociação SignalR. Na execução CI 50849212032, os 54 testes HTTP passaram. Ainda faltam testes negativos com tokens reais do tenant, rotação JWKS e validação integrada com o Auth0 efetivo.
- A consulta de cartelas próprias exige participação do usuário na rodada; a solicitação de marcação manual é vinculada ao `sub` autenticado e o repositório valida propriedade, cartela e bola já sorteada. A distribuição exige participante ativo e papel Operador/Administrador.
- As migrations 001–019 e o script de papéis mínimos ainda não foram aplicados ao Neon novo. A validação ocorreu em PostgreSQL 18 descartável no CI.
- O publicador SignalR, a consulta dinâmica de destinatários e o endpoint de replay foram implementados. Permanecem pendentes testes de transporte real, reconexão automática, perda de rede e deduplicação no navegador.
- Execução CI 50849212032: SUCCESS, com 73 testes de persistência PostgreSQL, 42 de domínio e 54 HTTP — total 169/169 — e backup/restauração PostgreSQL 18 descartável aprovado. Execução Web 50849212107: SUCCESS, com 17 testes unitários, build Vite e 3 testes Playwright E2E — total geral de 189 testes aprovados. Os testes também cobrem configuração de banco ausente: identidade e saúde permanecem acessíveis, enquanto prontidão e rotas de negócio retornam 503.

**Estado: implementação funcional no repositório; homologação de identidade real, banco e transporte pendente. Produção: HOLD.**


## Atualização da automação — 22/12/2026

Commit `003e1a361e840e579f6aed137a4ff060a911f719`: o script `scripts/auth0-live-rbac.mjs` foi ajustado para isolar falhas por perfil, registrar o resultado individual, fechar cada contexto do navegador e continuar a matriz até o auditor. A execução permanece com status global FAIL quando qualquer perfil falha. A alteração foi confirmada na branch, mas ainda aguarda execução GitHub Actions; não constitui evidência de teste aprovado. A matriz real continua pendente até execução com os quatro logins válidos.


## Resultado final da matriz Auth0 real — 22/12/2026

Esta seção atualiza e substitui, para o estado atual, as pendências de login descritas nas evidências anteriores.

Execução GitHub Actions **51137383284** (workflow_dispatch), commit `cb733c5fd61c744d2021b24f4950a9396608e75d`, concluída com `success`. Job: `Login real, permissions e matriz dos quatro papéis`.

| Verificação | Administrador | Operador | Jogador | Auditor |
|---|---|---|---|---|
| Login no Auth0 real | PASS | PASS | PASS | PASS |
| Validação issuer/audience/expiração | PASS | PASS | PASS | PASS |
| Claim permissions | PASS | PASS | PASS | PASS |
| Endpoint de identidade | PASS | PASS | PASS | PASS |
| Papel interno derivado | administrador | operador | jogador | auditor |

Matriz de políticas observada com PostgreSQL intencionalmente ausente:
- Administrador: política Operador=503, Auditor=503, Jogador=503.
- Operador: política Operador=503, Auditor=403, Jogador=503.
- Jogador: política Operador=403, Auditor=403, Jogador=503.
- Auditor: política Operador=403, Auditor=503, Jogador=403.

Interpretação: HTTP 403 comprova negação da política; HTTP 503 comprova que a requisição autorizada alcançou a camada que depende do banco, que estava deliberadamente indisponível neste teste. Portanto, a execução comprova autenticação real, validação dos claims e comportamento das políticas nos endpoints exercitados, mas não comprova persistência nem funcionamento integrado com PostgreSQL.

A automação executou os quatro perfis em sequência, sem expor credenciais ou tokens nos resultados. A execução anterior 51134527177 e a execução de pull_request 51134547582 falharam antes desta execução final; não representam o estado atual da matriz.

**Estado atualizado:** autenticação Auth0 real e matriz RBAC dos quatro perfis: PASS. Homologação integrada PostgreSQL/SignalR: pendente. PR #18 permanece aberto em Draft e sem merge. Production permanece HOLD.
