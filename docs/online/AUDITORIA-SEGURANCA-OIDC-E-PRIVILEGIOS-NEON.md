# AUD-06 — Auditoria de segurança, OIDC e privilégios do banco

Data: 19/12/2026  
Projeto: NEA Loto Bingo Online  
Branch: `platform/online-foundation`  
Estado: **CONTROLES DE APLICAÇÃO IMPLEMENTADOS; IDENTIDADE REAL E PAPÉIS DO NEON PENDENTES**

## 1. Identidade OIDC

O servidor valida tokens JWT por middleware OIDC/JWT Bearer com:
- validação de emissor;
- validação de audiência;
- validação de assinatura;
- validação de expiração;
- metadados HTTPS obrigatórios;
- claim `sub` como identidade estável;
- claim de papéis configurável por `NEA_OIDC_ROLE_CLAIM_TYPE`, padrão `role`.

O frontend usa Authorization Code + PKCE como cliente público; não deve conter segredo de cliente.

**Pendente:** nenhum tenant real foi homologado nesta etapa. Emissor, audiência, nomes de claims e papéis devem ser validados contra tokens reais de homologação.

## 2. Políticas atuais

| Política | Papéis aceitos |
|---|---|
| Administrador | administrador |
| Operador | administrador, operador |
| Jogador | administrador, operador, jogador |
| Auditor | administrador, auditor |

A política global de fallback exige autenticação. Saúde e prontidão são explicitamente públicas.

Rotas examinadas:
- sorteio e transições: Operador;
- reivindicação de ganhador: Jogador;
- auditoria de reivindicações e marcações: Auditor;
- painel público: somente leitura, com payload minimizado;
- Hub SignalR: autenticado.

O endpoint de reivindicação deriva o jogador do claim `sub`, não do corpo enviado pelo navegador. O repositório confirma a propriedade da cartela e a participação ativa.

## 3. Comunicação em tempo real

- O Hub usa o claim `sub` como identificador do cliente.
- A Outbox é a fonte de eventos a publicar.
- Os destinatários são consultados no PostgreSQL e limitados a participantes ativos.
- A recuperação por cursor permite replay após desconexão.
- O token em query string é aceito somente no caminho do Hub, por limitação do handshake; exige HTTPS/WSS e redação da query nos logs.

**Pendente:** homologação com tenant real, duas instâncias, desconexão/reconexão, revogação com conexão ativa e testes de transporte em navegadores/dispositivos.

## 4. Estado real do Neon

O projeto dedicado `nea-loto-bingo-online` está provisionado com PostgreSQL 18 e banco `nea_loto_bingo`. A inspeção documentada encontrou esquema de negócio vazio e zero bytes de escrita da aplicação.

Papel existente: `nea_loto_owner`. Papéis planejados, ainda não criados:
- `nea_loto_migrator`;
- `nea_loto_runtime`;
- `nea_loto_audit_reader`.

O pipeline usa PostgreSQL 18 efêmero. Os testes de integração não apontam para o Neon nem para bancos legados.

## 5. Privilégios mínimos exigidos

| Papel | Responsabilidade | Limite obrigatório |
|---|---|---|
| Owner | Propriedade administrativa controlada | Nunca usado pela API |
| Migrator | Aplicar migrations revisadas | Credencial temporária; sem uso em runtime |
| Runtime | API e worker | Sem DDL, sem superusuário, sem alterar/apagar trilha imutável |
| Audit reader | Consultas de auditoria | Somente SELECT nos objetos autorizados |

As grants precisam ser definidas por tabela e operação. A Outbox exige atualização de reserva/tentativa; eventos, ganhadores e reivindicações devem permanecer sem UPDATE/DELETE pelo runtime. Cartelas e estados operacionais precisam de permissões restritas ao fluxo de domínio.

**Bloqueio:** ainda não há evidência de que a aplicação funcione com papel runtime de privilégio mínimo nem de que o leitor de auditoria seja somente leitura.

## 6. Migrations e banco

As migrations versionadas na branch vão de 001 a 011. A lista operacional deve incluir a migration 011 de auditoria de salas.

Antes de aplicar no Neon:
1. testar todas as migrations em PostgreSQL 18 descartável;
2. calcular e registrar SHA-256 de cada script;
3. criar os papéis separados;
4. revisar grants e ownership;
5. executar migrations em branch temporária;
6. validar tabelas, índices, constraints, triggers, funções e permissões;
7. testar API com runtime e consulta de auditoria com audit reader;
8. validar backup/restore e rollback;
9. somente então preparar homologação integrada.

## 7. Pendências críticas de segurança

- [ ] Homologar OIDC real e claims de papel.
- [ ] Criar papéis migrator/runtime/audit reader no Neon dedicado.
- [ ] Definir grants mínimos por objeto e operação.
- [ ] Testar API sem privilégios DDL.
- [ ] Testar auditoria com SELECT-only.
- [ ] Testar acesso negado entre jogadores e cartelas.
- [ ] Testar 401/403 em todas as rotas e Hub.
- [ ] Redigir tokens e query strings dos logs.
- [ ] Definir MFA para administradores e política de revogação.
- [ ] Validar cópias independentes e restauração.

## 8. Produção

Não conectar a aplicação ao papel owner. Não aplicar migrations ao Neon nesta etapa. Não alterar o SQL Server legado, o projeto Neon `sorteio` ou o clone `dbBingo`.

**PRODUCTION: HOLD.** O bloqueio só pode ser retirado após papéis, grants, OIDC real, E2E e recuperação serem homologados.


## 9. Evidência automatizada da camada JWT — 20/12/2026

A branch `platform/online-foundation` inclui `JwtBearerValidacaoTests`, que executa o middleware JwtBearer real com tokens assinados e chave HMAC local de teste. Cenários: token válido; emissor incorreto; audiência incorreta; expiração; assinatura de outra chave; bloqueio de jogador em operação administrativa; ausência de Bearer.

CI `50672958070`, commit `04b12aa3ea267a6620d94ae971c885fd789c2184`: SUCCESS — PostgreSQL 73/73, domínio 42/42, HTTP 40/40; total 155/155; sem falhas/ignorados; compilações sem warnings/errors; backup/restauração PostgreSQL 18 descartável aprovado.

Essa suíte comprova a validação criptográfica e de claims no middleware sob configuração de teste. Não comprova descoberta de metadados OIDC, JWKS remoto, assinatura assimétrica/rotação, MFA ou tenant real. Essas validações continuam obrigatórias antes da homologação.


## 10. Auditoria de grants do runtime e histórico de agendamentos — 20/12/2026

A revisão dos comandos SQL em todos os repositórios de persistência encontrou duas tabelas operacionais que precisam de UPDATE pelo runtime, mas não estavam na lista original de grants: `agendamentos_rodada` e `configuracoes_premiacao_rodada`. A primeira é usada para reserva/lease/reagendamento/conclusão do trabalhador; a segunda é congelada pelo apurador. Ambas foram adicionadas à lista explícita de UPDATE do script de segurança.

A tabela `eventos_agendamento_rodada` permanece sem UPDATE/DELETE para runtime, protegida também por trigger imutável. O leitor de auditoria recebe somente SELECT. A lista de UPDATE do runtime agora inclui somente: `rodadas`, `outbox_mensagens`, `participantes_rodada`, `jogadores`, `etapas_premiacao_rodada`, `configuracoes_premiacao_rodada`, `salas` e `agendamentos_rodada`.

CI `50673396095`, commit `46fa6de402c3e2cf939d6042c822d84577422984`: SUCCESS — PostgreSQL 73/73, domínio 42/42, HTTP 40/40, total 155/155; sem falhas/ignorados; builds sem warnings/errors; backup/restauração PostgreSQL 18 descartável aprovado. O teste usa banco efêmero e não toca no Neon persistente.

**Limite:** a matriz foi validada no PostgreSQL descartável. Ainda falta aplicar e testar os papéis no Neon mediante autorização, e executar a API hospedada com connection string exclusiva do runtime. Production HOLD.


## 11. Complemento — execução do agendador com papel runtime

No commit `7b662f039c71401f9a803cb2a9a610861debb09b`, o teste de privilégios conecta com `nea_loto_runtime` e executa o repositório real de agendamento: reagenda, reserva tarefa vencida com lease, marca como executada e consulta o estado final. CI `50673732807` SUCCESS: PostgreSQL 73/73, domínio 42/42, HTTP 40/40 — 155/155; builds sem warnings/errors; backup/restauração descartável aprovado. Isso comprova o fluxo do agendador no PostgreSQL descartável, não a configuração do Neon persistente. OIDC real e demais testes integrados continuam pendentes; Production HOLD.


## 12. Complemento — configuração de premiação com papel runtime

O teste de privilégios passou a executar o repositório real `RepositorioRodadaPostgreSQL` com `nea_loto_runtime`: cria rodada, chama `ConfigurarPremiacaoAsync` e relê a configuração para confirmar a alteração. CI `50674000181`, commit `3416929f7cfaad9cd36efd15b62b82cda83c414a`: SUCCESS — PostgreSQL 73/73, domínio 42/42, HTTP 40/40 (155/155), sem falhas/ignorados; builds sem warnings/errors; backup/restauração descartável aprovado. O banco utilizado é efêmero; nenhum grant foi aplicado ao Neon persistente. Production HOLD.



## 13. Descoberta OIDC e JWKS com assinatura assimétrica — em validação

Na branch `platform/online-foundation`, foi adicionada a suíte `OidcDiscoveryJwksRsaTests` com um provedor OIDC local e efêmero, servido por um `HttpMessageHandler` de teste. O provedor publica:
- `/.well-known/openid-configuration`, com emissor e endereço JWKS;
- `/jwks.json`, com chave pública RSA (n/e), `kid` e algoritmo RS256;
- tokens de teste assinados com chave privada RSA de 2048 bits.

Cenários cobertos:
- token RS256 válido após descoberta e leitura do JWKS;
- assinatura produzida por outra chave, mesmo com o mesmo `kid`;
- `kid` não publicado e chave privada não correspondente a qualquer chave do JWKS;
- emissor incorreto;
- audiência incorreta;
- token expirado.

A suíte usa o middleware `JwtBearer` e o pipeline padrão de descoberta/metadados. O provedor é local, sem tenant externo e sem tráfego para Auth0.

### Histórico de correção e CI

- Runs **50675472336** e **50675484414**: falharam na compilação dos testes HTTP por ausência de importação do namespace xUnit no novo arquivo.
- Run **50675580963**: repetiu a falha de compilação porque o commit foi produzido antes da correção do import.
- Run **50675656627**: compilou; PostgreSQL **73/73** e domínio **42/42** passaram; HTTP **45/46**. O caso de `kid` desconhecido estava mal formulado: usava a mesma chave privada que já era publicada, e o resolvedor podia tentar as chaves publicadas mesmo sem correspondência de `kid`. O teste foi corrigido para usar chave privada não publicada.
- Commit atual da correção: `9cbc328ec8b240a99fb9be7510388d06cb233783`.
- CI **50675838762** (run 471), commit `9cbc328ec8b240a99fb9be7510388d06cb233783`: **SUCCESS**. PostgreSQL **73/73**, domínio **42/42**, API HTTP **46/46**; total **161/161**, sem falhas ou testes ignorados. Quatro compilações concluíram com `Build succeeded`; nenhum warning de compilador/MSBuild/NuGet foi registrado. Backup/restauração PostgreSQL 18 descartável aprovado; artefato `evidencia-backup-restauracao-postgresql`, ID `17385792393`.

A suíte local de discovery/JWKS/RS256 está aprovada no pipeline. A aprovação cobre somente o provedor OIDC local de teste e o middleware real; não equivale a homologação de tenant externo.

### Limites

Mesmo após a aprovação local, permanecem pendentes: tenant Auth0/IdP real, HTTPS/TLS externo, RS256/JWKS remoto, rotação de chaves com janela de sobreposição, revogação de sessão, MFA, login/callback/logout de navegador e E2E com claims reais. O teste local comprova o caminho de descoberta e validação do middleware, mas não certifica o provedor de identidade de homologação.

Neon persistente não foi alterado. **PRODUCTION: HOLD.**


A revisão posterior do run 471 confirmou que os seis cenários OIDC adicionais executaram dentro dos 46 testes HTTP: token RS256 válido via discovery/JWKS, assinatura de chave alternativa, chave não publicada com `kid` desconhecido, emissor incorreto, audiência incorreta e token expirado. O teste corrigido para `kid` desconhecido usa uma chave privada não publicada, evitando classificar como falha um comportamento válido do resolvedor que tenta chaves JWKS disponíveis.


## 14. JWKS com sobreposição de chaves durante rotação — validado localmente

A suíte foi ampliada para publicar simultaneamente duas chaves RSA no JWKS: chave atual e chave seguinte, cada uma com seu próprio identificador kid. O novo teste assina um token RS256 com a chave seguinte e exige que o middleware valide o token durante a janela em que ambas as chaves estão publicadas.

Histórico:
- Run 50676078336 (run 472): falha de compilação no teste novo, causada pelo delimitador incorreto de string raw interpolada no JSON JWKS.
- Correção: uso de string raw interpolada com dois sinais de dólar, preservando as chaves JSON literais e interpolando somente os objetos JWK.
- Commit corrigido:  a4630652d42044efa64eee9addad007914564a23.
- Run 50676208536 (run 473): SUCCESS — PostgreSQL 73/73, domínio 42/42, API HTTP 47/47, total 162/162, sem falhas/ignorados. Compilações concluídas com Build succeeded; backup/restauração PostgreSQL 18 descartável aprovado; artefato evidencia-backup-restauracao-postgresql, ID 17385977432.

**Escopo comprovado:** o middleware aceita uma chave seguinte já publicada em JWKS durante sobreposição. Isso não comprova sozinho o refresh automático após rotação, remoção da chave antiga, expiração de cache ou rotação feita por provedor externo. Esses cenários permanecem pendentes, assim como homologação de tenant real.

Neon persistente sem alterações. **PRODUCTION: HOLD.**


## 15. Refresh automático de JWKS após rotação — em validação

Commit de implementação: `a19a0bc4e5661a3ca7841e970b75f2269dcf7022` na branch `platform/online-foundation`.

O provedor OIDC local foi ampliado para responder dinamicamente com:
1. somente a chave RSA atual, usada para aquecer discovery/cache JWKS;
2. após a troca controlada do conjunto publicado, somente a chave RSA seguinte, com novo `kid`.

O novo teste envia primeiro token válido com a chave atual; em seguida altera a resposta JWKS e envia token assinado pela chave seguinte. O resultado esperado é que o middleware solicite atualização dos metadados/JWKS ao encontrar a chave de assinatura desconhecida e aceite o token após o refresh.

A execução CI **50682319938** falhou antes dos testes HTTP por erro de compilação na interpolação do JSON JWKS (CS1056). A implementação foi corrigida para construir objetos JWK tipados e serializar com `System.Text.Json`, commit `9dd7cbbd3ffa646e3d29562d6320727a555abfb9`. CI **50682540489** (run 475) concluiu com **SUCCESS**: PostgreSQL 73/73, domínio 42/42, API HTTP 48/48, total **163/163**, sem falhas/ignorados; backup/restauração PostgreSQL 18 descartável aprovado. O teste aquece o JWKS com somente a chave atual, substitui o conjunto pela chave seguinte e confirma que um token RS256 assinado pela nova chave é aceito após o refresh. Artefato de backup/restauração: `17388995864`.

Na sequência, foi adicionada a asserção de rejeição de token assinado pela chave antiga após o refresh, no commit `ddd3d5f486705b43b6f9d1208bc11ebefe040e09`. CI **50682740580**, **50682936814** e **50683155109** falharam na expectativa de rejeição imediata da chave antiga: a instrumentação confirmou uma nova leitura do JWKS, mas o token antigo continuou aceito. A causa foi identificada no comportamento padrão do IdentityModel: `BaseConfigurationManager.UseLastKnownGoodConfiguration` é verdadeiro por padrão e mantém configuração anteriormente validada como fallback (LKG), com validade padrão de uma hora. Referências: documentação/API Microsoft IdentityModel (`BaseConfigurationManager`, `UseLastKnownGoodConfiguration`).

O teste agora configura explicitamente `UseLastKnownGoodConfiguration=false` para o cenário de revogação estrita, mantendo `RefreshOnIssuerKeyNotFound=true`, no commit `1a250a3cadd8bdba31185b8231fef5bb86f33841`. CI **50683379436** (run 479) concluiu com **SUCCESS**: PostgreSQL 73/73, domínio 42/42, API HTTP 48/48, total **163/163**, zero falhas/ignorados; backup/restauração PostgreSQL 18 descartável aprovado. A asserção confirma que o token antigo é rejeitado quando LKG está desabilitado e o JWKS atualizado contém somente a chave seguinte.

**Política da aplicação:** o `Program.cs` ainda não altera o padrão do framework; sem configuração explícita, o IdentityModel mantém LKG habilitado. Próxima ação: expor configuração operacional `NEA_OIDC_USE_LAST_KNOWN_GOOD_CONFIGURATION`, com default compatível `true` e opção `false` para revogação estrita. A decisão de implantação desse valor deve ser feita antes da homologação. LKG ligado favorece resiliência/disponibilidade; LKG desligado favorece retirada imediata de chave, mas reduz tolerância a falhas transitórias de descoberta/JWKS.

A retirada da chave antiga será validada separadamente após confirmação de que a atualização para a chave seguinte foi efetivamente aplicada. O provedor é local e efêmero; não representa integração Auth0/IdP externa. Neon persistente permanece intocado. **PRODUCTION: HOLD.**


## 16. Política LKG configurável no servidor

O servidor passou a ler `NEA_OIDC_USE_LAST_KNOWN_GOOD_CONFIGURATION`:
- ausente: mantém `true`, comportamento padrão do IdentityModel e maior tolerância a falhas transitórias do provedor;
- `true`: permite fallback para a última configuração OIDC que validou token;
- `false`: desabilita LKG para priorizar revogação/retirada imediata de chave;
- qualquer valor diferente de `true`/`false`: falha na inicialização, sem fallback silencioso.

A aplicação configura o `BaseConfigurationManager.UseLastKnownGoodConfiguration` via `PostConfigure<JwtBearerOptions>`. Commit de implementação `8b96592236ca06dc22e965f9bfcc753fd9df39ba`; testes de default e configuração estrita no commit `7a48ee16399ebdb6b268266e0024b1ef0cdddab1`. CI **50683609672** está em execução para validar implementação e testes.

A configuração não foi aplicada em nenhum ambiente persistente. Antes de homologação/implantação, o valor deve ser definido deliberadamente conforme a política de disponibilidade versus revogação. **PRODUCTION: HOLD.**


### Ajuste de fixture xUnit na configuração LKG

O CI `50683609672` encontrou falha nos 9 testes OIDC porque a fixture xUnit exige construtor sem parâmetros; o construtor opcional `bool? usarLkg = null` não satisfaz a descoberta da fixture. Corrigido adicionando construtor público sem parâmetros que delega ao construtor parametrizado. Commit `27280fea3c7d0dc94aae13054e53867a1e546083`; nova execução CI automática pendente.


### Segundo ajuste de fixture xUnit

O CI `50683788821` falhou porque xUnit exige que a classe usada como class fixture tenha um único construtor público; a inclusão de sobrecarga parametrizada também não é aceita. Corrigido no commit `bf0f15a474260516737cc272b8993aeb1c5f191d`: a fixture mantém construtor implícito único e recebe o override LKG por propriedade definida antes de `CreateClient()`. Nova execução CI automática pendente.


### Ajuste do teste de configuração antes do host

O CI `50683981094` confirmou que xUnit não aceita múltiplos construtores públicos em class fixtures. A fixture voltou a ter somente construtor implícito sem parâmetros. O teste de configuração LKG agora define temporariamente a variável de ambiente antes de criar o `WebApplicationFactory`, garantindo que `WebApplication.CreateBuilder` a leia no momento correto; o valor anterior é restaurado em `finally`. Commit `9bc138d51fd90b9d1ca94db179ec672e688bfe41`; CI `50684234752` em execução.


## 17. CI final da configuração LKG e testes de rotação — aprovado

CI **50684234752** (run 484), commit `9bc138d51fd90b9d1ca94db179ec672e688bfe41`: **SUCCESS**.
- Persistência PostgreSQL: **73/73**.
- Domínio: **42/42**.
- API HTTP: **49/49**.
- Total: **164/164**, sem falhas ou testes ignorados.
- Quatro compilações concluídas com `Build succeeded`, zero erros e nenhum warning de compilador/MSBuild/NuGet. Os únicos avisos de log foram do `initdb` do serviço PostgreSQL de teste sobre autenticação local `trust`.
- Backup/restauração PostgreSQL 18 descartável: aprovado.
- Artefato dos testes: `17389691470`.
- Artefato de evidência backup/restauração: `17389153486`.

Os testes validam:
1. LKG habilitado por padrão quando a variável não está definida.
2. Configuração `NEA_OIDC_USE_LAST_KNOWN_GOOD_CONFIGURATION=false` lida antes da inicialização do host.
3. Refresh do JWKS quando a chave nova aparece.
4. Aceitação do token RS256 assinado pela nova chave após nova leitura do JWKS.
5. Rejeição do token assinado pela chave retirada quando LKG está desabilitado.

**Política operacional ainda deliberada:** o default da aplicação permanece `true` para compatibilidade e resiliência. O valor `false` habilita revogação estrita e reduz tolerância a indisponibilidade transitória do provedor. Nenhum ambiente persistente recebeu essa variável. Deve ser definida explicitamente por ambiente antes da homologação.

O teste local não substitui tenant externo Auth0/IdP, rotação remota, login/callback/logout, MFA, revogação de sessões e validação de claims reais. Neon persistente sem alterações. **PRODUCTION: HOLD.**


## 18. Revalidação da suíte OIDC e integração de API com credenciais segregadas

CI **50687117226** (run 495), commit `6590b196ada8b530a3a94175ed9028e451c49300`: **SUCCESS** — PostgreSQL **73/73**, domínio **42/42**, API HTTP **51/51**, total **166/166**, sem falhas/ignorados e sem warnings de compilador/MSBuild/NuGet. O pipeline também aprovou backup/restauração PostgreSQL 18 descartável.

A branch contém a suíte local OIDC discovery/JWKS RSA/RS256, inclusive:
- configuração LKG padrão e leitura da variável antes da inicialização do host;
- refresh forçado do JWKS quando uma nova chave aparece;
- aceitação de token RS256 da chave nova após nova leitura do JWKS;
- rejeição do token assinado pela chave retirada quando LKG está desabilitado;
- validação de emissor, audiência, expiração e assinatura.

O mesmo CI revalidou o teste HTTP que executa a API com `nea_loto_runtime` e `nea_loto_audit_reader` em banco descartável, incluindo criação de sala, criação de rodada, consulta do painel público e leitura de eventos de auditoria; UPDATE do papel auditor é negado.

Artefatos: testes `17390428631`; backup/restore `17390846088`. O teste OIDC continua usando provedor local efêmero, não tenant Auth0/IdP real. Os testes de papéis continuam usando banco descartável, não Neon persistente. **PRODUCTION: HOLD**.
