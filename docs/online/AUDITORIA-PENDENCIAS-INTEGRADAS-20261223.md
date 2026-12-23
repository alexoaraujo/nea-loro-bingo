# Auditoria das pendencias integradas — NEA Loto Bingo Online

**Data de verificacao:** 2026-12-23 UTC  
**Branch de codigo avaliada:** `security/auth0-rbac-validation-20261221`  
**Commit de codigo:** `1bcd88f023ba626d7e1b060c976d45f878d42b96`  
**Branch Neon:** `homologacao-neon-20261222` (`br-long-lab-b6tjaf0o`)  
**Banco:** `nea_loto_bingo`, PostgreSQL 18  
**Branch deste documento:** `docs/auditoria-pendencias-integradas-20261223`

## 1. Resultado executivo

A integracao Auth0 + API .NET + PostgreSQL Neon + SignalR possui execucao ponta a ponta aprovada no CI. A regra de minimo de participantes e o ledger transacional foram implementados em PR #20, e o teste autenticado de reconexao/replay passou no CI. Permanecem pendentes a integração das alterações, a prova com o Program.cs completo em múltiplas réplicas e os cenários de falha/recuperação Redis, a reconciliação da baseline Neon e a certificação de backup/restauração real com RPO/RTO. Este documento registra apenas evidencias verificadas; nao autoriza merge, promocao ou deploy.

## 2. Evidencias positivas revalidadas

| Evidencia | Resultado observado |
|---|---|
| Workflow 51215207227 — conexoes Runtime/Auditor e prontidao API | SUCCESS |
| Job 158191399524 — autenticacao Runtime | PASS; TLS VerifyFull; Channel Binding Require |
| Job 158191399524 — autenticacao Auditor | PASS; TLS VerifyFull; Channel Binding Require |
| Job 158191399524 — privilegios Runtime | SELECT=20; INSERT=20; UPDATE=8; DELETE=0; TRUNCATE=0 |
| Job 158191399524 — privilegios Auditor | SELECT=20; INSERT=0; UPDATE=0; DELETE=0; TRUNCATE=0 |
| Job 158191399524 — build API | 0 warnings; 0 errors |
| Job 158191399524 — /api/v1/prontidao | HTTP 200; banco acessivel |
| Workflow 51215207235 — Auth0 + API + Neon + SignalR | SUCCESS |
| Job 158191399825 — matriz integrada | Admin/Operador/Auditor replay HTTP 200; Jogador HTTP 403; WebSocket PASS nos quatro papeis |
| Workflow 51215207433 — Auth0 real e derivacao RBAC | SUCCESS; logins e claims PASS; os endpoints de negocio retornaram 503 quando o banco foi intencionalmente omitido nesse workflow |

As execucoes e logs foram consultados diretamente no GitHub Actions. Os valores de secrets nao foram lidos nem reproduzidos.

## 3. Reconciliacao da divergencia de credenciais

O documento `RESULTADO-TESTE-CREDENCIAIS-NEON-20261222.md` registra uma tentativa anterior com SQLSTATE `28P01` para Runtime e Auditor. Entretanto, a execucao posterior 51215207227, no mesmo commit de codigo, autenticou ambos os papeis, validou TLS/Channel Binding, validou os privilegios e iniciou a API com HTTP 200.

Conclusao: a falha anterior e historica e foi superada pela execucao posterior bem-sucedida. A descricao da PR #18 ainda apresenta a falha sem destacar a revalidacao posterior; deve ser reconciliada para evitar leitura contraditoria. Nao se deve remover o registro historico da falha.

## 4. Inspecao read-only da branch Neon

A branch permaneceu READY durante a consulta. O catalogo retornou 20 tabelas de aplicacao no schema `public`.

Consultas read-only confirmaram:

- Nenhuma tabela de ledger/historico de migrations foi encontrada entre as tabelas de aplicacao.
- A tabela `participantes_rodada` tem PK composta por `(rodada_id, usuario_sub)`, FK para `rodadas`, campos obrigatorios e checks de integridade textual/revogacao.
- As constraints existentes em `participantes_rodada` nao expressam cardinalidade minima de dois participantes por rodada.
- A consulta retornou dois registros de participantes na branch de homologacao. A existencia desses registros sinteticos nao comprova rejeicao de rodadas com zero ou um participante.
- Inventario read-only do catalogo: 20 tabelas, 258 constraints (incluindo NOT NULL, PK, FK, UNIQUE, CHECK e triggers de constraint), 59 indexes, 7 funcoes e 24 triggers de usuario; 0 views e 0 sequences.
- Fingerprint canonico do esquema publico (colunas/defaults, constraints, indexes, funcoes, triggers e views): `54327526075d8b5802e8415b909e473a` (MD5 do inventario catalogal). Este hash foi capturado na homologacao e ainda precisa ser comparado automaticamente com o schema gerado pelas 22 migrations em PostgreSQL descartavel; nao e checksum das migrations.
- Revisao dos 22 arquivos de migration confirmou que os indices `ix_eventos_rodada_historico` e `ix_eventos_sala_sala_data` criados em etapas anteriores sao removidos/substituidos na migration 017, portanto sua ausencia no catalogo atual e esperada.
- Nenhuma escrita foi executada nesta inspecao.

## 5. Pendencias P0 — bloqueiam aceite integral

### P0.1 — Ledger de migrations

**Implementado na PR #20 (Draft), com CI PASS:** 

1. Identificador estável por arquivo numerado.
2. SHA-256 do conteúdo exato do arquivo.
3. Registro de versão, checksum, instante UTC, duração e executor.
4. Cadeia transacional única: DDL e ledger confirmados juntos.
5. Lock consultivo transacional para serializar execuções concorrentes.
6. Divergência de checksum rejeitada em modo fail-closed.
7. Reexecução idempotente.
8. Falha injetada após DDL: rollback comprovado e retomada posterior PASS.
9. Ledger protegido de PUBLIC, Runtime, Auditor e Migrator; executor assume schema_owner.
10. CLI separado, sem auto-migration no startup da API, com TLS VerifyFull e Channel Binding Require.

Evidência: workflow [51221101005](https://github.com/alexoaraujo/nea-loto-bingo/actions/runs/51221101005) SUCCESS; 76/76 testes de integração PostgreSQL 18, incluindo ledger/checksum/concorrência/rollback; build do CLI PASS. A PR #20 ainda está em Draft e não foi integrada.

**Limite de adoção:** a branch Neon de homologação existente recebeu as 22 migrations manualmente e não possui ledger. O CLI não deve ser executado nessa branch até a baseline ser reconciliada e aprovada. Nenhuma escrita foi feita no Neon.

### P0.2 — Minimo de dois participantes

**Revisao do codigo concluida:** a regra ja esta implementada no backend. `RepositorioRodadaPostgreSQL.TransicionarAsync` bloqueia a linha da rodada com `FOR UPDATE` e conta participantes distintos com `revogado_em_utc IS NULL` antes de permitir `SORTEANDO`. `RepositorioSorteioPostgreSQL.PersistirProximaBolaAsync` tambem protege o primeiro sorteio. Portanto, a constraint SQL isolada nao expressa a cardinalidade, mas a regra de negocio nao depende da interface.

A cobertura automatizada para zero/um/dois participantes na transição e na primeira bola passou no workflow 51230313010. Permanecem necessários testes adicionais de concorrência e revogação em cenários de múltiplas instâncias.

Casos obrigatorios:
- zero participantes: inicio rejeitado;
- um participante: inicio rejeitado;
- dois participantes distintos e ativos: inicio permitido;
- participante duplicado: nao aumenta a contagem;
- participante revogado/inativo: nao conta;
- duas requisicoes concorrentes de inicio: apenas uma transicao valida;
- participantes alterados apos inicio: regra de estado deve impedir inconsistencias.

Aceite verificado no PostgreSQL 18 descartável: o teste existente de primeira bola e o novo teste da transição para `SORTEANDO` cobrem zero, um e dois participantes; ambos PASS no workflow 51221101005. O conjunto de integração passou 76/76. A implementação permanece em PR #20 Draft, sem merge.

## 6. Pendencias P1 — necessarias antes da homologacao integral

### P1.1 — SignalR e recuperacao de eventos

**Cobertura existente revalidada no codigo:** o cliente web usa reconexao automatica e, em `onreconnected`, consulta novamente a API a partir do cursor; os eventos sao deduplicados por `eventoId`. O backend oferece replay persistido paginado. A suite PostgreSQL ja inclui `RecuperacaoDeEventosEmPaginasNaoPerdeNemDuplicaEventos` e `OutboxReservaMilMensagensEmDezPublicadoresSemDuplicidade`; a suite API inclui `ClienteReconectaReinscreveGrupoERecebeEstadoAtualizado` para o painel publico.

A cobertura foi ampliada na PR #20 com um teste Kestrel que autentica o cliente SignalR, captura o cursor inicial, interrompe a primeira instância, persiste quatro eventos durante a desconexão, reconecta e consulta o replay persistido com o mesmo `sub`. O teste compara as quatro sequências posteriores ao cursor inicial e verifica IDs distintos. O teste passou no workflow [51230313010](https://github.com/alexoaraujo/nea-loto-bingo/actions/runs/51230313010), no commit `35bbf6e9d159f12728c99b5ded2747ec8e35f6ca`. Resultado do CI: PostgreSQL integração 76/76, domínio 42/42, API HTTP 55/55; total 173/173, sem falhas ou skips. O job separado de backup/restauração PostgreSQL 18 descartável também passou; não é restauração Neon.

**Atualização PR #21 — backplane Redis e Outbox em dois hosts:** a branch `infra/signalr-redis-outbox-multinstancia-20261223` adicionou o provider Redis SignalR 10.0.16, configuração `NEA_API_INSTANCE_MODE=multi` fail-closed sem connection string e prefixo de canal isolado. O CI [51232835620](https://github.com/alexoaraujo/nea-loto-bingo/actions/runs/51232835620) passou com PostgreSQL 18.7 + Redis 7.4.12: build sem warnings/erros e 2/2 testes PASS. O teste Outbox cria uma bola real via `RepositorioSorteioPostgreSQL`, executa dois hosts com `PublicadorOutboxSignalR` real compartilhando PostgreSQL e Redis e confirma que o cliente conectado ao Hub B recebe o evento publicado por um dos workers. O teste também confirma a mensagem como publicada. A PR #21 está Draft, sem merge. A suíte completa do servidor passou em [51234449049](https://github.com/alexoaraujo/nea-loto-bingo/actions/runs/51234449049), SHA `659f7fa1241ce230747415852fa302b5a0cbafbe`: PostgreSQL 76/76, domínio 42/42, API HTTP 61/61; total 179/179, zero falhas/skips, build sem warnings/erros. O TRX confirma os quatro testes `ConfiguracaoSignalRTests`, o teste Outbox multi-host e o teste de reconexão autenticada como PASS. O CI dedicado Redis passou em [51234449050](https://github.com/alexoaraujo/nea-loto-bingo/actions/runs/51234449050) (2/2). O E2E Auth0 + Neon + SignalR 51233441799 e Auth0 live RBAC 51233441789 também passaram. O backup/restore continua restrito a PostgreSQL descartável.

**Limite restante:** os dois hosts de teste registram os Hubs e trabalhadores reais, mas não iniciam o `Program.cs` completo com OIDC, todos os middlewares e rotas. Ainda faltam os cenários de queda entre envio/ack, deduplicação após crash, indisponibilidade/recuperação Redis, telemetria e validação de TLS/autenticação contra Redis gerenciado. O fail-closed foi coberto por quatro testes no CI completo 51234449049. Portanto, a prova de backplane e Outbox entre hosts de integração passou, mas a homologação de produção multi-instância continua pendente.

Adicionar cenarios automatizados:
- validar o teste de reconexão/replay fortalecido, incluindo espera do estado Connected, PASS no CI 51234449049 (commit `659f7fa1241ce230747415852fa302b5a0cbafbe`);
- desconectar durante publicacao e reconectar com ultimo cursor confirmado;
- recuperar eventos perdidos sem lacunas;
- nao duplicar efeitos ao receber evento repetido;
- ordenar eventos por sequencia persistida;
- dois clientes concorrentes na mesma rodada;
- reiniciar API durante uma publicacao;
- Program.cs completo com duas instâncias API, OIDC/middlewares/rotas, Outbox compartilhada e distribuição coordenada via backplane SignalR; o teste atual usa dois hosts de integração com Hubs e publicadores reais;
- publicar com jogador conectado em replica diferente da que reservou a mensagem;
- validar isolamento de grupos/salas e autorizacao apos reconexao.

Aceite: demonstrar continuidade do cursor, ausencia de perda e idempotencia com logs correlacionados por rodada/evento.

### P1.2 — Backup e restore Neon real

**Validacao PITR isolada executada apos autorizacao operacional:** a API Neon recusou `create_snapshot` para a branch de homologacao por ser uma branch nao-raiz (`not allowed to snapshot non-root branch`). Para nao alterar a origem, foi criada a branch filha `nea-homologacao-pitr-restore-lab-20261223` (`br-royal-night-b6dtugm1`) a partir da homologacao, usando recuperacao point-in-time. A branch de origem permaneceu READY e sem escrita.

A branch restaurada ficou READY em PostgreSQL 18.7. A comparacao read-only de todas as 20 tabelas publicas encontrou as mesmas contagens e hashes MD5 agregados de linhas nas 20/20 tabelas; 24 linhas no total foram comparadas. A branch restaurada tambem nao possui `public.nea_schema_migrations`, como a origem.

**Limites:** o timestamp efetivo retornado pela Neon foi `2026-12-23T01:37:09Z`, diferente do timestamp solicitado (`2026-12-23T01:47:31Z`). Portanto, esta evidencia valida a criacao de uma branch PITR isolada e a igualdade do conteudo no ponto retornado, mas nao certifica RPO/RTO, nao e uma restauracao de snapshot Neon, e nao autoriza troca/finalizacao de branch. A API de snapshots nao permite snapshot da branch nao-raiz; nenhum snapshot foi criado. O restore finalizado permanece proibido; a branch de origem e `main` nao foram substituidas.

Aceite ainda pendente: definir ponto de recuperacao verificavel, medir RPO/RTO, validar dados/invariantes de negocio e documentar o procedimento suportado pela Neon para backup/restauracao de branch nao-raiz.

### P1.3 — Concorrencia e integridade do sorteio

Testar chamadas concorrentes de sorteio, persistencia antes da publicacao, ausencia de numeros repetidos, sequencia monotona, recuperacao apos falha entre commit e broadcast, e consistencia do outbox.

### P1.4 — Acessibilidade e multiplataforma

Executar matriz em navegadores desktop/mobile e dispositivos reais; validar teclado, leitor de tela, contraste, zoom, orientacao, conexao instavel e telas de painel.

## 7. Governanca e limites desta etapa

- Nenhuma migration ou dado foi escrito na branch Neon de homologacao; a consulta e a comparacao foram somente leitura.
- Foi criada somente a branch isolada PITR `br-royal-night-b6dtugm1`; nenhum dado foi escrito nela.
- Nenhuma alteracao foi feita na branch Neon `main`.
- PR #19 permanece aberta para revisão documental; PR #20 e PR #21 permanecem Draft. Nenhum merge foi realizado.
- Nenhum deploy foi iniciado.
- Production permanece **HOLD**.

## 8. Proxima sequencia tecnica

1. Preservar evidência do teste autenticado de reconexão/replay PASS no workflow 51230313010; ampliar o teste para duas instâncias completas.
2. Completar a validação do backplane/Outbox na PR #21: Program.cs completo, crash entre envio e ack, deduplicação, indisponibilidade/recuperação Redis e fail-closed automatizado.
3. Validar Redis gerenciado com TLS/autenticação em ambiente isolado, revisar telemetria e executar a suíte completa de regressão.
4. Preparar baseline auditável das 22 migrations manuais na homologação; não executar o CLI até a comparação de catálogo/checksums e autorização específica.
5. Resolver o procedimento PITR/snapshot suportado para branch não-raiz e medir RPO/RTO.
6. Executar testes de acessibilidade e dispositivos reais.
7. Manter Production HOLD até todos os critérios e aceite formal.

**Status final desta auditoria: integracao basica PASS; homologacao integral PENDENTE; Production HOLD.**


## 9. Atualização — PR #21, baseline Neon e regressão multi-instância (2026-12-23)

A PR #21 permanece Draft, sem merge ou deploy. A branch isolada agora possui as seguintes evidências:

- CI Redis dedicado [51241050524](https://github.com/alexoaraujo/nea-loto-bingo/actions/runs/51241050524): **5/5 PASS**. Inclui publicação cruzada, Outbox compartilhada, pausa temporária do Redis, reentrega após crash entre envio/ACK com mesmo \`eventoId\`, e duas instâncias de \`Program.cs\` completo via WebApplicationFactory/TestServer.
- CI completo do servidor [51241058402](https://github.com/alexoaraujo/nea-loto-bingo/actions/runs/51241058402): **184/184 PASS** (PostgreSQL 78/78, domínio 42/42, API 64/64), zero falhas/skips, build sem warnings/erros. Backup/restore deste workflow é PostgreSQL descartável, não Neon.
- Os testes de reconexão do painel público e de reconexão autenticada/replay passaram na suíte completa. Testes que compartilham o banco/Redis descartável foram serializados na coleção \`BancoRuntime\` para evitar interferência entre cenários concorrentes.

### Baseline Neon — somente leitura

Na branch \`homologacao-neon-20261222\`, PostgreSQL 18, a inspeção do catálogo confirmou:
- 20 tabelas, 151 colunas, 258 constraints, 59 índices, 7 funções e 31 registros de evento de trigger.
- Fingerprint normalizado: \`91aa7b5027f248f89d7762f5009eb726\`.
- Papéis Runtime e Auditor com privilégios mínimos; Runtime 20 SELECT/20 INSERT/8 UPDATE/0 DELETE/0 TRUNCATE; Auditor 20 SELECT/0 escrita.
- As 22 migrations produzem o mesmo fingerprint no PostgreSQL 18 descartável; os testes \`BaselineCatalogoPublicoCorrespondeAsVinteEDuasMigrations\` e \`VerificadorBaselineEReadOnlyEReconheceLedgerCompleto\` passaram.
- CLI de migrations agora exige \`--validar-baseline\` para inspeção read-only ou \`--aplicar\` explícito para DDL. Não foi executado contra Neon; o ledger segue ausente e não houve escrita na branch.

### Pendências restantes

- Redis gerenciado com TLS/autenticação, falha prolongada/failover e telemetria operacional.
- Deduplicação precisa ser integrada aos clientes reais; o teste atual valida o contrato com consumidor de referência.
- A prova do Program completo usa TestServer e autenticação de teste, não dois processos do SO nem OIDC real no mesmo teste.
- Adoção do ledger Neon requer revisão final de checksums/ACLs e autorização específica.
- PITR Neon, RPO/RTO, acessibilidade e dispositivos reais continuam pendentes.

**Production permanece HOLD. Nenhuma migration foi executada no Neon e nenhum deploy foi realizado.**
