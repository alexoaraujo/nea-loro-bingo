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
- `/hubs/bingo`: SignalR autenticado; conexões são associadas ao grupo privado `usuario:{sub}`.

Para clientes WebSocket que não conseguem enviar cabeçalho de autorização durante o handshake, o middleware aceita `access_token` na query string somente no caminho do Hub. Exigir HTTPS/WSS, redigir query strings dos logs e nunca registrar tokens. Não enviar tokens a outros caminhos.

O Hub não expõe métodos de entrada em salas ou rodadas nesta etapa. A associação a grupos de rodada depende de autorização de propriedade no servidor e será implementada antes de publicar eventos privados de jogo.

## Contrato do provedor

O provedor deve emitir tokens de acesso destinados à audiência configurada, com `iss`, `aud`, `exp`, `sub` e papéis confiáveis. O mapeamento do claim de papéis é configurável. Não aceitar papel enviado pelo cliente em corpo, query string, cabeçalho personalizado ou cookie não validado.

O cadastro e a atribuição de papéis devem ser feitos no provedor OIDC ou por processo administrativo confiável. A API não promove usuários nem confia em metadados de perfil editáveis pelo próprio jogador.

## Limitações e pendências

- A configuração real do tenant/provedor e a emissão de tokens de teste ainda não foram ligadas ao ambiente de homologação.
- Os nomes e a origem exata dos claims de papéis precisam ser confirmados no token real do tenant antes de liberar operações.
- Ainda faltam testes automatizados de 401, 403, emissor/audiência incorretos, token expirado, assinatura inválida e papéis.
- A autorização por propriedade (jogador só acessa suas próprias cartelas) será aplicada nos serviços/consultas, além da política por papel.
- O Hub está autenticado, mas não publica eventos de jogo nem permite ingresso em salas/rodadas até a autorização de associação estar pronta.

**Estado: implementação inicial; homologação de identidade e transporte pendente. Produção: HOLD.**
