# Relatório de revalidação integrada — NEA Loto Bingo Online

**Data de referência:** 2026-12-23 UTC  
**Branch de evidência:** `security/auth0-rbac-validation-20261221`  
**Commit validado:** `1bcd88f023ba626d7e1b060c976d45f878d42b96`  
**Branch deste relatório:** `docs/relatorio-integracao-neon-20261223`

## 1. Resultado

A revalidação de credenciais PostgreSQL, prontidão da API e integração Auth0/Neon/SignalR foi concluída com sucesso nos workflows abaixo. Esta evidência não constitui autorização de merge ou promoção.

| Execução | Escopo | Resultado |
|---|---|---|
| [51215207227](https://github.com/alexoaraujo/nea-loto-bingo/actions/runs/51215207227) | Runtime/Auditor PostgreSQL e API | SUCCESS |
| [51215207235](https://github.com/alexoaraujo/nea-loto-bingo/actions/runs/51215207235) | Auth0 + API + PostgreSQL Neon + SignalR | SUCCESS |
| [51215207433](https://github.com/alexoaraujo/nea-loto-bingo/actions/runs/51215207433) | Auth0 real e RBAC | SUCCESS |
| [51215207437](https://github.com/alexoaraujo/nea-loto-bingo/actions/runs/51215207437) | Servidor .NET 10 e backup/restore descartável | SUCCESS |
| [51215207192](https://github.com/alexoaraujo/nea-loto-bingo/actions/runs/51215207192) | Web React/PWA | SUCCESS |

## 2. PostgreSQL Neon — autenticação e privilégios

Logs do job 158191399524 confirmam:

- `nea_loto_runtime`: conexão PASS.
- `nea_loto_audit_reader`: conexão PASS.
- TLS cliente-Neon via Npgsql `VerifyFull`: PASS para ambos.
- Channel Binding Require: aplicado para ambos.
- Runtime: SELECT em 20 tabelas; INSERT=20; UPDATE=8; DELETE=0; TRUNCATE=0.
- Auditor: SELECT em 20 tabelas; INSERT=0; UPDATE=0; DELETE=0; TRUNCATE=0.
- CREATE DB/schema negado e atributos administrativos negados.
- API compilada: 0 Warning(s), 0 Error(s).
- Endpoint `/api/v1/prontidao`: HTTP 200; `{"estado":"pronto","detalhe":"Banco de dados acessível."}`.

Os valores das credenciais não são registrados neste documento.

## 3. Integração ponta a ponta

Logs dos jobs 158191399825 e 158191400349 confirmam o escopo Auth0 real + API .NET + PostgreSQL Neon + SignalR WebSocket.

- Admin: identidade API PASS, replay autorizado HTTP 200, um evento retornado, WebSocket PASS.
- Operador: identidade API PASS, replay autorizado HTTP 200, um evento retornado, WebSocket PASS.
- Jogador: identidade API PASS, replay administrativo negado HTTP 403, sem eventos retornados, WebSocket PASS.
- Auditor: identidade API PASS, replay autorizado HTTP 200, um evento retornado, WebSocket PASS.

O workflow 51215207433 também confirma login Auth0, validação issuer/audience/expiração, claim permissions e identidade da API para as quatro identidades de teste.

## 4. Regressão de premiações especiais

A execução [50646171574](https://github.com/alexoaraujo/nea-loto-bingo/actions/runs/50646171574), associada à branch `test/premiacao-especial-e2e`, terminou SUCCESS.

Testes observados nos logs:

| Suíte | PASS | FAIL | SKIP |
|---|---:|---:|---:|
| Persistência PostgreSQL 18 | 66 | 0 | 0 |
| Domínio | 42 | 0 | 0 |
| API | 33 | 0 | 0 |
| **Total** | **141** | **0** | **0** |

O teste `RodadaEspecialApuraQuadraDuplaLinhaBingoEConsolacaoNaOrdemCorreta` validou a sequência de Quadra (bola 4), Linha (7), Dupla-Linha (12), Bingo principal (15) e Consolação (16), além de confirmar o resultado do acumulado como elegível na bola 15. A execução inclui PostgreSQL 18 descartável e o job separado de backup/restauração descartável.

Este teste cobre o cenário de premiação especial da branch indicada; não substitui a homologação de todas as regras funcionais e combinações de empate.

## 5. Limites e pendências remanescentes

1. Ledger persistente de migrations com versão, SHA-256, execução transacional, bloqueio concorrente e detecção de checksum divergente ainda não foi comprovado como implementado.
2. A cadeia completa das 22 migrations deve ter uma execução única e rastreável em PostgreSQL 18 descartável, com relatório de constraints, triggers e rollback.
3. A regra de mínimo de dois jogadores por rodada precisa de evidência específica no domínio/API e teste negativo com zero e um participante. O teste especial usa dois jogadores, mas isso isoladamente não comprova a regra de bloqueio.
4. Reconexão/replay persistido em uma instância passou no CI 51230313010. A PR #21 também comprovou no CI 51232835620 o backplane Redis e o fluxo Outbox entre dois hosts de integração com PostgreSQL e Redis compartilhados (2/2 PASS). A prova ainda não inicia o Program.cs completo com OIDC/todas as rotas e não cobre crash entre envio/ack, deduplicação pós-crash ou indisponibilidade/recuperação Redis; homologação de produção multi-instância permanece pendente.
5. Backup/restore real da branch Neon, com medição RPO/RTO, permanece pendente. O job de backup/restore aprovado opera somente em bancos descartáveis do CI.
6. Homologação multiplataforma, acessibilidade e dispositivos reais permanece pendente.

## 6. Segurança e governança

- Nenhuma migration ou dado foi aplicado à branch Neon `main` nesta revalidação.
- Nenhuma alteração foi feita no SQL Server legado, no projeto Sorteio ou no clone dbBingo.
- A PR #18 permanece Draft.
- A PR #16 permanece Draft.
- Não foi realizado merge, promoção ou deploy de produção.

**PRODUCTION: HOLD até homologação integral e aceite formal.**


## 7. Atualização posterior — PR #20 e CI 51230313010

Após a consolidação deste relatório, a PR #20 recebeu teste autenticado de reconexão e replay persistido. O cliente captura o cursor inicial, perde a conexão com a primeira instância, enquanto quatro eventos são persistidos, reconecta e recupera os eventos posteriores ao cursor via HTTP com o mesmo `sub`. O teste passou.

Workflow [51230313010](https://github.com/alexoaraujo/nea-loto-bingo/actions/runs/51230313010), HEAD `35bbf6e9d159f12728c99b5ded2747ec8e35f6ca`: PostgreSQL integração 76/76; domínio 42/42; API HTTP 55/55; total 173/173, sem falhas ou skips. O job independente de backup/restauração PostgreSQL 18 descartável também passou. Essa evidência não é backup/restore real do Neon.

O ledger transacional e a regra de mínimo de dois participantes também estão implementados/testados na PR #20, ainda Draft e não integrada. O backplane Redis e o fluxo Outbox entre dois hosts de integração passaram na PR #21/CI 51232835620; a validação com Program.cs completo, falhas/recuperação Redis e configuração gerenciada permanecem pendentes. A reconciliação da baseline das 22 migrations manuais no Neon e a certificação PITR/RPO/RTO também permanecem pendentes. PR #21 está Draft e sem merge. Production continua HOLD.


## 8. Atualização — regressão do backplane/Outbox na PR #21

A branch isolada da PR #21 concluiu:
- CI Redis dedicado [51233441793](https://github.com/alexoaraujo/nea-loto-bingo/actions/runs/51233441793): 2/2 PASS.
- CI completo do servidor [51233441782](https://github.com/alexoaraujo/nea-loto-bingo/actions/runs/51233441782): PostgreSQL 76/76, domínio 42/42, API HTTP 57/57; total 175/175, zero falhas/skips; build sem warnings/erros.
- E2E integrado Auth0 + Neon + SignalR [51233441799](https://github.com/alexoaraujo/nea-loto-bingo/actions/runs/51233441799): SUCCESS.

A prova Redis/Outbox continua em dois hosts de integração com os componentes reais Hub e PublicadorOutboxSignalR; não inicia o Program.cs completo com OIDC e todas as rotas. Crash entre envio/ack, deduplicação pós-crash, indisponibilidade/recuperação Redis, fail-closed automatizado e Redis gerenciado TLS permanecem pendentes. PR #21 Draft, sem merge. O backup/restore do CI é PostgreSQL descartável, não Neon. Production HOLD.


## 9. Atualização posterior — validação multi-instância e baseline (2026-12-23)

A PR #21 concluiu a prova ampliada:
- CI Redis dedicado [51241050524](https://github.com/alexoaraujo/nea-loto-bingo/actions/runs/51241050524): 5/5 PASS.
- CI completo [51241058402](https://github.com/alexoaraujo/nea-loto-bingo/actions/runs/51241058402): PostgreSQL 78/78, domínio 42/42, API 64/64; total **184/184 PASS**, sem falhas/skips, build 0 warnings/0 errors.
- O teste da API completa instancia duas fábricas \`Program.cs\` com o pipeline e rotas reais, esquema de autenticação de teste, Outbox/Redis compartilhados e cliente conectado a uma instância. Não representa dois processos de SO nem OIDC real dentro desse teste.
- Cenário de crash entre envio e ACK demonstrou reentrega com o mesmo \`eventoId\`; a deduplicação foi simulada em consumidor de referência, ainda pendente no cliente real.
- Pausa temporária do Redis seguida de publicação PASS; failover/indisponibilidade prolongada não foi certificado.

A baseline da branch Neon foi examinada sem escrita. Catálogo: 20 tabelas, 151 colunas, 258 constraints, 59 índices, 7 funções, 31 eventos de trigger e fingerprint \`91aa7b5027f248f89d7762f5009eb726\`. Os papéis Runtime/Auditor foram verificados como mínimos. O fingerprint das 22 migrations foi reproduzido em PostgreSQL 18 descartável e o verificador read-only passou no CI. O ledger \`nea_schema_migrations\` continua ausente no Neon; não foi adotado e o CLI não foi executado contra essa branch.

Permanecem pendentes: Redis gerenciado TLS/autenticação e failover, telemetria Outbox, deduplicação no cliente real, adoção autorizada do ledger Neon, certificação PITR/RPO/RTO, dispositivos reais e acessibilidade. Nenhuma migration foi executada no Neon. Production continua HOLD.
