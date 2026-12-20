# Identidade, autorização e comunicação em tempo real

## Objetivo

A API valida tokens JWT emitidos por um provedor OIDC externo. A API não recebe senhas, não emite tokens e não cria contas locais. O provedor de identidade é a autoridade para autenticação; a API valida emissor, audiência, assinatura, validade e papéis.

## Configuração

Definir no ambiente do servidor, sem versionar segredos:

- `NEA_OIDC_AUTHORITY`: URL HTTPS do emissor OIDC (issuer/authority).
- `NEA_OIDC_AUDIENCE`: audiência exata destinada à API.
- `NEA_OIDC_ROLE_CLAIM_TYPE`: nome da reivindicação que contém papéis; padrão `role`.
- `NEA_DATABASE_URL`: conexão exclusiva do papel de execução da aplicação, nunca do proprietário/migrador.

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

## Limitações e pendências

- A configuração real do tenant/provedor e a emissão de tokens de teste ainda não foram ligadas ao ambiente de homologação.
- Os nomes e a origem exata dos claims de papéis precisam ser confirmados no token real do tenant antes de liberar operações.
- A suíte HTTP mantém testes de 401/403 e SignalR. A CI `50672958070` (commit `04b12aa3ea267a6620d94ae971c885fd789c2184`) acrescentou sete testes pelo middleware `JwtBearer` real, usando tokens assinados com chave exclusiva de teste: token válido, emissor incorreto, audiência incorreta, expirado, assinatura inválida, bloqueio de papel e ausência de Bearer. Resultado: 40/40 testes HTTP. Isso valida a camada JWT, mas não equivale a OIDC real: descoberta de metadados, JWKS assimétrico/rotação e tenant efetivo continuam pendentes.
- A consulta de cartelas próprias exige participação do usuário na rodada; a solicitação de marcação manual é vinculada ao `sub` autenticado e o repositório valida propriedade, cartela e bola já sorteada. A distribuição exige participante ativo e papel Operador/Administrador.
- As migrations 001–019 e o script de papéis mínimos ainda não foram aplicados ao Neon novo. A validação ocorreu em PostgreSQL 18 descartável no CI.
- O publicador SignalR, a consulta dinâmica de destinatários e o endpoint de replay foram implementados. Permanecem pendentes testes de transporte real, reconexão automática, perda de rede e deduplicação no navegador.
- Execução 50572009578 (run 336): SUCCESS, com 52 testes PostgreSQL, 36 de domínio e 18 HTTP — total 106/106 — e backup/restauração descartável aprovado. Os testes também cobrem configuração de banco ausente: identidade e saúde permanecem acessíveis, enquanto prontidão e rotas de negócio retornam 503.

**Estado: implementação funcional no repositório; homologação de identidade real, banco e transporte pendente. Produção: HOLD.**


## Validação JWT Bearer com tokens assinados — 20/12/2026

Foi adicionada a suíte `JwtBearerValidacaoTests`, que executa o middleware `JwtBearer` da aplicação, sem o autenticador por cabeçalhos usado em outros testes HTTP. O ambiente de teste injeta chave HMAC exclusiva e fixa para os testes; nenhum segredo real é usado.

Cenários cobertos:
- token assinado válido e leitura de identidade;
- emissor incorreto;
- audiência incorreta;
- token expirado;
- assinatura feita com outra chave;
- jogador autenticado sem autorização para criar sala;
- requisição sem Bearer.

Evidência: commit `04b12aa3ea267a6620d94ae971c885fd789c2184`, CI `50672958070` SUCCESS. PostgreSQL 73/73, domínio 42/42, HTTP 40/40 — total **155/155**, sem falhas/ignorados. Compilações sem warnings/errors; backup/restauração PostgreSQL 18 descartável SUCCESS.

**Limite da evidência:** os testes usam assinatura HMAC local para testar o pipeline JWT; não verificam descoberta OIDC remota, assinatura RSA/EC com JWKS, rotação de chaves, MFA, login/callback/logout ou tenant real. Esses itens permanecem bloqueadores da homologação de identidade.
