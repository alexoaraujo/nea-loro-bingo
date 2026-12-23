# Plano de homologação do banco Neon — NEA Loto Bingo Online

## Estado verificado em 19/12/2026

- Projeto Neon: nea-loto-bingo-online.
- Project ID: red-violet-87288642.
- Branch padrão: main.
- Branch ID: br-fragrant-bird-b6uvmxao.
- Banco: nea_loto_bingo.
- PostgreSQL: 18.
- Estado da branch: ready.
- Estrutura pública: sem tabelas/views da aplicação.
- Bytes escritos: 0.
- Nenhuma migration 001–017 foi aplicada.
- Nenhum papel de aplicação foi criado nesta etapa.
- Nenhuma senha ou connection string foi adicionada ao repositório.

Console: https://console.neon.tech/app/projects/red-violet-87288642/branches/br-fragrant-bird-b6uvmxao

## Política de isolamento

A aplicação nova deve conectar exclusivamente ao projeto NEA Loto Bingo. São proibidas conexões a SQL Server legado, projeto Neon Sorteio ou clone dbBingo. Comparações com legado são documentais e usam artefatos exportados.

## Ordem de migrations

1. 001_fundacao_sorteio.sql
2. 002_outbox_transacional.sql
3. 003_reserva_outbox.sql
4. 004_auditoria_rodada.sql
5. 005_participantes_rodada.sql
6. 006_jogadores_cartelas.sql
7. 007_apuracao_tradicional.sql
8. 008_salas.sql
9. 009_marcacao_manual_auditavel.sql
10. 010_reivindicacoes_ganhador.sql
11. 011_auditoria_salas.sql
12. 012_integridade_marcacao_manual.sql
13. 013_integridade_rodada_idempotencia_cartela.sql
14. 014_integridade_proprietario_cartela.sql
15. 015_integridade_bola_sequencia_resultado.sql
16. 016_imutabilidade_registros_auditaveis.sql
17. 017_indices_consultas_auditoria.sql

As migrations devem ser executadas na ordem acima, com registro do checksum SHA-256, versão PostgreSQL, resultado de cada script e consulta de verificação pós-aplicação. Não copiar o schema do legado.

## Papéis planejados

- nea_loto_owner: propriedade e administração do schema; não usado pela aplicação.
- nea_loto_migrator: execução controlada de migrations.
- nea_loto_runtime: privilégios mínimos para a API e workers.
- nea_loto_audit_reader: leitura de eventos, resultados e relatórios, sem escrita.

Os papéis ainda não existem no Neon. O modelo e o script de privilégios foram implementados e testados no PostgreSQL 18 efêmero (CI 270, 86/86), mas não foram aplicados ao Neon. Revisar a propriedade do schema e os privilégios do provedor antes de qualquer aplicação. O runtime não deve receber CREATE/ALTER/DROP nem poder alterar a trilha de auditoria.

## Configuração de aplicação

- NEA_DATABASE_URL: conexão da API/worker com o papel nea_loto_runtime.
- NEA_MIGRATION_DATABASE_URL: conexão temporária do executor de migrations com nea_loto_migrator.
- NEA_OIDC_AUTHORITY, NEA_OIDC_AUDIENCE e NEA_OIDC_ROLE_CLAIM_TYPE: configuração de identidade.
- NEA_TEST_DATABASE_URL: somente PostgreSQL descartável de CI; nunca apontar para Neon.

Nenhuma dessas strings deve ser commitada. Segredos devem ser adicionados diretamente ao cofre de ambiente após validação e autorização do responsável.

## Critérios antes de aplicar no Neon

- CI das migrations 001–017 verde em PostgreSQL 18 descartável.
- Revisão de constraints, triggers, chaves estrangeiras e privilégios.
- AUD-14 aprovada no CI e política operacional de backup/restore, RPO/RTO, retenção, custódia e restauração do provedor documentadas.
- Backup/branch de recuperação e procedimento de rollback documentado.
- Papéis separados criados com grants mínimas e credenciais provisionadas no cofre.
- Connection string runtime testada sem privilégios DDL.
- Aplicação de homologação isolada de Production.
- Verificação pós-migration: tabelas, índices, constraints, triggers, funções e permissões.
- Smoke tests de prontidão e transações.

## Estado

**APLICAÇÃO NO NEON: PENDENTE.** O banco permanece vazio e isolado. A implementação e os testes (CI 277: 86/86) continuam no PostgreSQL 18 efêmero; o script de papéis também foi testado, mas não aplicado ao Neon. **PRODUCTION: HOLD.**


## Atualização de inventário — 22/12/2026

Esta seção substitui as contagens e a sequência parcial de migrations descritas acima. A inspeção da branch de homologação encontrou **22 migrations**, não 17. A branch Neon main foi consultada em modo somente leitura: banco `nea_loto_bingo` sem tabelas da aplicação, sem migrations aplicadas e sem dados escritos. Existe somente o papel `nea_loto_owner`; os três papéis de aplicação planejados ainda não existem.

Ordem completa observada no repositório:

18. `018_politica_retentativa_outbox.sql`
19. `019_reprocessamento_auditavel_outbox.sql`
20. `020_configuracao_premiacao_rodada.sql`
21. `021_resultado_acumulado_rodada.sql`
22. `022_agendamento_rodadas.sql`

As migrations 001–017 permanecem na ordem já listada acima. A aplicação de todas as 22 continua pendente e exige revisão dos checksums, privilégios e plano de recuperação em branch isolada antes de tocar qualquer ambiente compartilhado.

## Atualização CI — 22/12/2026

Commit validado: `5e08e7780fb89ba6ba2b420916453ced7f36000a`.

- Web React/PWA: PASS, execução [51186445308](https://github.com/alexoaraujo/nea-loto-bingo/actions/runs/51186445308), incluindo E2E de agendamento após correção de fuso horário.
- Servidor .NET: PASS, execução [51186445311](https://github.com/alexoaraujo/nea-loto-bingo/actions/runs/51186445311).
- Auth0/RBAC real: PASS, execução [51186445331](https://github.com/alexoaraujo/nea-loto-bingo/actions/runs/51186445331).
- Backup e restauração: PASS em PostgreSQL 18 descartável de CI; isso não representa backup/restore real do projeto Neon.

A aprovação de CI não equivale à homologação integrada com Neon/SignalR. Não executar migrations no branch main nem provisionar papéis sem autorização operacional explícita. Production permanece HOLD.
