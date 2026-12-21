# Auditoria — papéis e privilégios mínimos PostgreSQL

**Projeto:** NEA Loto Bingo Online  
**Data:** 20/12/2026  
**Branch de referência:** `platform/online-foundation`  
**Estado:** scripts e testes automatizados aprovados em PostgreSQL 18 descartável; Neon persistente sem alterações  
**Produção:** HOLD

## 1. Objetivo

Separar propriedade, migrações, execução da aplicação e leitura de auditoria. A API e os trabalhadores não devem usar credenciais administrativas nem poder apagar ou reescrever trilhas imutáveis.

## 2. Papéis

| Papel | Uso | Privilégio esperado |
|---|---|---|
| `nea_loto_owner` | Administrador/bootstrap do ambiente | LOGIN e CREATEROLE no modelo testado; nunca usado pela API |
| `nea_loto_schema_owner` | Proprietário de schema e objetos | NOLOGIN; assume DDL e ownership |
| `nea_loto_migrator` | Execução controlada de migrations | LOGIN, NOINHERIT; usa `SET ROLE nea_loto_schema_owner` |
| `nea_loto_runtime` | API e trabalhadores | LOGIN, NOINHERIT; SELECT/INSERT e UPDATE explicitamente limitado |
| `nea_loto_audit_reader` | Consulta de auditoria | LOGIN, NOINHERIT; SELECT somente |

Senhas não são definidas pelos scripts nem versionadas. Devem ser criadas e rotacionadas no cofre/console do provedor.

## 3. Matriz de privilégios do runtime

O script `apps/servidor/NeaLotoBingo.Persistencia.PostgreSQL/Seguranca/01_papeis_e_grants_neon.sql` concede:

- `USAGE` no schema `public`, sem `CREATE`.
- `SELECT, INSERT` nas tabelas existentes.
- `UPDATE` somente em:
  - `rodadas`;
  - `outbox_mensagens`;
  - `participantes_rodada`;
  - `jogadores`;
  - `etapas_premiacao_rodada`;
  - `configuracoes_premiacao_rodada`;
  - `salas`;
  - `agendamentos_rodada`.
- Nenhum `DELETE` ou `TRUNCATE` nas tabelas de negócio.
- Nenhum privilégio DDL, ownership ou superusuário.

O leitor de auditoria recebe `USAGE` e `SELECT`, sem INSERT/UPDATE/DELETE. O migrador só executa DDL depois de assumir explicitamente o papel proprietário. O script remove privilégios implícitos de PUBLIC e define privilégios padrão para tabelas futuras.

## 4. Correção encontrada na revisão estática

A comparação dos comandos SQL dos repositórios com a lista de grants encontrou dois UPDATEs operacionais que não estavam autorizados:

1. `agendamentos_rodada`: o trabalhador atualiza estado, lease, tentativas, horário e conclusão do agendamento.
2. `configuracoes_premiacao_rodada`: o apurador congela a configuração de premiação no início da apuração.

Os dois objetos foram adicionados à lista explícita de UPDATE. A correção não concede DELETE. O histórico `eventos_agendamento_rodada` permanece sem UPDATE/DELETE para runtime e tem trigger que rejeita alteração/exclusão.

## 5. Teste automatizado

O teste `PapeisNeonPostgreSQLTests.ScriptDePapeisFuncionaComAdministradorNaoSuperusuario` cria banco e papéis isolados em PostgreSQL 18 descartável, executa as migrations e o script de grants e conecta usando as credenciais de runtime, auditor e migrador.

Asserções adicionais desta revisão:
- runtime possui UPDATE em `agendamentos_rodada` e consegue alterar o horário de um agendamento de teste;
- runtime possui UPDATE em `configuracoes_premiacao_rodada`;
- runtime não possui DELETE em agendamentos;
- runtime não possui UPDATE/DELETE em `eventos_agendamento_rodada`;
- audit reader possui SELECT no histórico, mas não INSERT.

## 6. Evidência de CI

- Commit: `46fa6de402c3e2cf939d6042c822d84577422984`.
- Run: `50673396095` — **SUCCESS**.
- PostgreSQL: 73/73.
- Domínio: 42/42.
- API HTTP: 40/40.
- Total: **155/155**, zero falhas/ignorados.
- Builds: zero warnings e zero errors.
- Backup/restauração PostgreSQL 18 descartável: SUCCESS.

## 7. Limites e pendências

- O teste prova os grants no PostgreSQL 18 descartável, não no Neon persistente.
- Criar/validar credenciais separadas no Neon exige autorização específica.
- Ainda falta executar a API completa usando exclusivamente `nea_loto_runtime`.
- Ainda falta executar consultas de auditoria com `nea_loto_audit_reader`.
- Confirmar no provedor a compatibilidade de ownership, memberships, grants e políticas de banco.
- Preparar backup independente e procedimento de rollback antes de qualquer aplicação.

## 8. Preservação

Nenhuma migration, role, grant ou dado foi alterado no Neon persistente. Nenhum banco legado foi modificado. As branches `development` e `platform/online-foundation` permanecem separadas.

**PRODUCTION: HOLD.**


## 9. Validação operacional do agendador com credencial runtime — 20/12/2026

O teste `ScriptDePapeisFuncionaComAdministradorNaoSuperusuario` foi ampliado para conectar usando a própria connection string de `nea_loto_runtime` e executar o repositório `RepositorioAgendamentoRodadaPostgreSQL`:
1. reagendar uma rodada já agendada;
2. marcar o horário como vencido usando UPDATE permitido;
3. reservar o agendamento com lease via `ReservarVencidosAsync`;
4. finalizar com `MarcarExecutadoAsync`;
5. consultar e confirmar estado `EXECUTADO`.

Essa execução valida os grants no caminho real do repositório e confirma que o papel runtime não precisa de owner para operar o agendador. Os testes ainda verificam ausência de DELETE em agendamentos, ausência de UPDATE/DELETE em `eventos_agendamento_rodada` e SELECT-only para o leitor de auditoria.

CI `50673732807`, commit `7b662f039c71401f9a803cb2a9a610861debb09b`: SUCCESS — PostgreSQL 73/73, domínio 42/42, HTTP 40/40, total 155/155; zero falhas/ignorados; builds sem warnings/errors; backup/restauração PostgreSQL 18 descartável SUCCESS.

**Limite:** ainda não é homologação da API inteira no Neon; não foram criados roles nem grants no banco persistente. Production HOLD.


## 9.1. Configuração de premiação executada com runtime

A mesma suíte usa `nea_loto_runtime` para criar uma rodada por `RepositorioRodadaPostgreSQL.CriarAsync`, alterar as modalidades por `ConfigurarPremiacaoAsync` e reler a configuração. O teste confirma a Quadra habilitada e a configuração ainda não congelada. Isso comprova que o grant UPDATE em `configuracoes_premiacao_rodada` atende ao fluxo real de configuração, não apenas a uma consulta de ACL.

CI `50674000181`, commit `3416929f7cfaad9cd36efd15b62b82cda83c414a`: SUCCESS — PostgreSQL 73/73, domínio 42/42, HTTP 40/40, total 155/155; zero falhas/ignorados; builds sem warnings/errors; backup/restauração descartável aprovado.


## Validação adicional da API com credencial runtime — em execução

Foi adicionado teste de integração HTTP que cria banco e papel LOGIN descartáveis usando o PostgreSQL de segurança do CI, sem conceder SUPERUSER, CREATEDB ou CREATEROLE. A API é iniciada com `NEA_DATABASE_URL` apontando para esse papel; a rota anônima de prontidão executa `SELECT 1` e deve responder HTTP 200. O teste tenta ainda criar tabela com a credencial runtime e exige erro `insufficient_privilege`, além de conferir os atributos de papel.

Commit `3a77e1faf0c63244041b4248797bc7531ee2def6`; CI **50684722062** (run 487) concluiu com **SUCCESS**. PostgreSQL 73/73, domínio 42/42, API HTTP 50/50; total **165/165**, sem falhas/ignorados. O novo teste cria banco/papel descartáveis, inicia a API com `NEA_DATABASE_URL` do papel runtime, confirma HTTP 200 em `/api/v1/prontidao` e comprova que o papel não pode criar tabela nem possui SUPERUSER/CREATEROLE/CREATEDB. Backup/restauração PostgreSQL 18 descartável aprovado. Artefatos: testes `17389697171`; backup/restore `17389583526`. O teste não toca Neon persistente.


## Rotas de negócio da API com schema migrado e papel runtime — em validação

A suíte foi ampliada além da rota de prontidão. O novo cenário cria banco descartável, executa bootstrap, todas as migrations sob `SET ROLE nea_loto_schema_owner`, aplica grants, configura senha do papel `nea_loto_runtime` e inicia a API com `NEA_DATABASE_URL` usando esse papel.

O fluxo HTTP previsto:
1. operador autenticado cria sala pública via `POST /api/v1/salas`;
2. jogador autenticado lista salas via `GET /api/v1/salas`;
3. a resposta deve conter a sala criada;
4. runtime deve receber `insufficient_privilege` ao tentar `DELETE FROM salas`.

Arquivos SQL de migrations e segurança foram incluídos na saída dos testes. Commit `9f39f65e9c2a0507358c9d9679a78d9a5baf571e`; CI **50685099098** (run 489) concluiu com **SUCCESS**: PostgreSQL 73/73, domínio 42/42, API HTTP 51/51; total **166/166**, sem falhas/ignorados. O fluxo criou sala via API com papel operador e consultou a lista via API com papel jogador, ambos usando `nea_loto_runtime` e schema migrado; DELETE em `salas` foi negado. Backup/restauração PostgreSQL 18 descartável aprovado. Artefatos: testes `17389298354`; backup/restore `17388844462`. A compilação dos testes apresentou warning CS8625 por atribuições redundantes de null em `MetadataAddress`/`ConfigurationManager`; removidas no commit `95db63bd4837630399a0da9d56eb28af2ed91082`, com novo CI em execução. Nenhuma alteração é feita no Neon persistente.


### CI 490 — rotas de negócio com papel runtime, sem warnings

CI **50685285219** (run 490), commit `95db63bd4837630399a0da9d56eb28af2ed91082`: **SUCCESS** — PostgreSQL **73/73**, domínio **42/42**, API HTTP **51/51**; total **166/166**, sem falhas/ignorados. Quatro compilações concluídas com `Build succeeded`, zero erros e **zero warnings**. Backup/restauração PostgreSQL 18 descartável aprovado.

O cenário completo executou migrations sob `nea_loto_schema_owner`, aplicou grants, iniciou a API com conexão de `nea_loto_runtime`, criou sala pública pela rota HTTP autenticada de operador, listou-a pela rota HTTP autenticada de jogador e confirmou que `DELETE FROM salas` é negado ao runtime. Artefatos: testes `17390087417`; backup/restore `17390395055`.

**Limite:** a API foi exercitada em duas rotas de sala com credencial runtime e schema migrado. Não representa homologação de todas as rotas, do papel `nea_loto_audit_reader` nem do Neon persistente.


## API de auditoria com papel nea_loto_audit_reader — em validação

A suíte foi ampliada para validar o papel somente leitura pela API, não apenas por consultas SQL diretas. O cenário:
- usa o mesmo banco descartável com migrations e grants;
- cria sala e gera eventos de mudança de estado via API sob `nea_loto_runtime`;
- troca `NEA_DATABASE_URL` para `nea_loto_audit_reader`;
- consulta `GET /api/v1/auditoria/salas/{salaId}/eventos` com token de papel auditor;
- exige HTTP 200 e os eventos esperados;
- tenta UPDATE direto em `salas` com auditor_reader e exige `insufficient_privilege`.

Commit `fd819532fba75a85bf3605a3dfe1418ecbc75b4d`; CI **50685520791** (run 491) concluiu com **SUCCESS**: PostgreSQL 73/73, domínio 42/42, API HTTP 51/51; total **166/166**, sem falhas/ignorados. Quatro compilações aprovadas, zero erros e zero warnings. O papel `nea_loto_audit_reader` consultou eventos de sala pela rota HTTP autenticada de auditoria após o runtime criar os eventos; UPDATE direto em `salas` foi negado. Backup/restauração PostgreSQL 18 descartável aprovado. Artefatos: testes `17389004978`; backup/restore `17390480348`. Neon persistente não é usado.


## Revalidação ampliada — API runtime, rodada, painel público e auditoria

CI **50687117226** (run 495), commit `6590b196ada8b530a3a94175ed9028e451c49300`: **SUCCESS**.
- PostgreSQL: **73/73**.
- Domínio: **42/42**.
- API HTTP: **51/51**.
- Total: **166/166**, zero falhas e zero testes ignorados.
- Builds: sucesso; zero warnings de compilador/MSBuild/NuGet.
- Backup/restauração PostgreSQL 18 descartável: sucesso.
- Artefatos: testes `17390428631`; backup/restore `17390846088` (SHA-256 `15526f6e217419ef0013042414cc868732f24022daacba0590dc4924ac3c67cb`).

O teste de integração de API com schema migrado foi ampliado: sob `nea_loto_runtime`, cria sala, altera estado, lista a sala, cria rodada e lê o painel público da rodada; em seguida, sob `nea_loto_audit_reader`, consulta os eventos da sala e confirma que UPDATE direto é negado. O cenário usa banco e papéis descartáveis, executa migrations e scripts de privilégios no próprio CI e remove os recursos ao final.

A cobertura agora comprova esses fluxos específicos com os dois papéis segregados em PostgreSQL descartável. Não comprova todas as rotas da aplicação, nem configura os papéis no Neon persistente. Neon permanece sem alterações; **PRODUCTION: HOLD**.


## Integração Outbox → SignalR em PostgreSQL descartável

A suíte de persistência também contém o cenário `OutboxPublicaBolaSorteadaNoGrupoSignalRDaRodadaPublica`, incluído no CI 495:
- cria sala pública, rodada e dois participantes;
- inicia o publicador Outbox real com PostgreSQL descartável e servidor SignalR Kestrel;
- persiste a primeira bola e aguarda a notificação `PainelAtualizado` via SignalR;
- confirma no banco que a mensagem Outbox foi marcada como publicada;
- verifica que o payload público não contém `usuarioSub` nem `conteudo`;
- cria uma sala privada, associa artificialmente a conexão ao grupo daquela rodada e confirma que o publicador não envia notificação privada ao painel público.

Os testes de Hub adicionais exercitam transporte WebSocket real e reconexão após substituição do host. São cenários distintos do teste integrado Outbox/SignalR: a reconexão entre hosts ainda usa hosts de teste mínimos, não a composição completa da API em reinício de processo. A recuperação de mensagens Outbox após queda do publicador é coberta por testes de reserva/lease/expiração do repositório, mas ainda falta E2E que derrube e reinicie o processo completo e observe a entrega pelo SignalR.

Todos esses testes são executados em ambientes descartáveis de CI. Não há conexão nem escrita no Neon persistente.


## Recuperação integrada da Outbox após lease abandonado — CI aprovado

Foi ampliado o cenário `OutboxPublicaBolaSorteadaNoGrupoSignalRDaRodadaPublica` para simular a interrupção de um publicador após reservar uma mensagem e antes de publicá-la. O teste expira o lease no PostgreSQL descartável, inicia o publicador seguinte e confirma:
- a mensagem é recuperada e enviada ao grupo SignalR da sala pública;
- o registro fica marcado como publicado no banco;
- o publicador antigo não consegue confirmar uma reserva que já perdeu;
- o payload público continua sem conteúdo privado;
- a proteção contra publicação em sala privada continua válida.

CI **50765046070** (run 493), commit `98c727d66f7b9a38bbac5c6fee7fec9f5c54afb5`: **SUCCESS** — PostgreSQL **73/73**, domínio **42/42**, API HTTP **51/51**, total **166/166**, sem falhas/ignorados e sem warnings de compilador/MSBuild/NuGet. Backup/restauração PostgreSQL 18 descartável aprovado. Artefatos: testes `17422830238`; backup/restore `17422371213` (SHA-256 `ac8343ea65b50cdbdec8b662dd1b704feb86a04f98fdc58a9daf56eb412b6706`).

**Limite:** o cenário simula lease abandonado e recuperação por novo publicador, mas não mata/reinicia o processo completo da API em execução nem comprova recuperação de Outbox após reinício real do serviço. Neon persistente não foi usado.
