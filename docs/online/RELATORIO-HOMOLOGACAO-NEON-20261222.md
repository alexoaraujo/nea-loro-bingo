# Relatório de homologação Neon — 22/12/2026

## Estado

**Resultado desta fase: PASS com pendências de integração.**

Projeto Neon: `nea-loto-bingo-online`  
Project ID: `red-violet-87288642`  
PostgreSQL: 18 · Região: `sa-east-1`  
Banco: `nea_loto_bingo`

| Item | Valor |
|---|---|
| Branch isolada | `homologacao-neon-20261222` |
| Branch ID | `br-long-lab-b6tjaf0o` |
| Branch de origem | `main` |
| Branch de origem ID | `br-fragrant-bird-b6uvmxao` |
| Posição de origem | `0/1C37B48` |
| Commit das migrations | `87586fe7ba945df5b894119cb922b60e908b2571` |

A branch isolada foi criada a partir do estado da branch `main`. Nenhuma migration, criação de papel ou gravação foi realizada em `main`.

## Execução

1. Criada a branch isolada e aguardado estado `ready`.
2. Executado `00_bootstrap_proprietario_neon.sql`.
3. Executadas, em ordem, as 22 migrations do commit informado.
4. Executado `01_papeis_e_grants_neon.sql`.
5. Consultados catálogos PostgreSQL para verificar objetos, ownership, privilégios e papéis.
6. Executados testes de privilégios e smoke tests com dados sintéticos.

Os arquivos SQL foram separados respeitando strings, comentários e blocos dollar-quoted do PL/pgSQL. Os comandos `BEGIN`/`COMMIT` originais foram removidos para executar cada lote como transação única pelo executor de transações do Neon. Três lotes de migrations terminaram sem erro: 001–008, 009–016 e 017–022.

### Migrations executadas

- `001_fundacao_sorteio.sql`
- `002_outbox_transacional.sql`
- `003_reserva_outbox.sql`
- `004_auditoria_rodada.sql`
- `005_participantes_rodada.sql`
- `006_jogadores_cartelas.sql`
- `007_apuracao_tradicional.sql`
- `008_salas.sql`
- `009_marcacao_manual_auditavel.sql`
- `010_reivindicacoes_ganhador.sql`
- `011_auditoria_salas.sql`
- `012_integridade_marcacao_manual.sql`
- `013_integridade_rodada_idempotencia_cartela.sql`
- `014_integridade_proprietario_cartela.sql`
- `015_integridade_bola_sequencia_resultado.sql`
- `016_imutabilidade_registros_auditaveis.sql`
- `017_indices_consultas_auditoria.sql`
- `018_politica_retentativa_outbox.sql`
- `019_reprocessamento_auditavel_outbox.sql`
- `020_configuracao_premiacao_rodada.sql`
- `021_resultado_acumulado_rodada.sql`
- `022_agendamento_rodadas.sql`

## Inventário PostgreSQL verificado

| Tipo | Quantidade |
|---|---:|
| Tabelas no schema public | 20 |
| Índices | 59 |
| Constraints | 258 |
| Triggers não internos | 24 |
| Funções | 7 |

Todas as 20 tabelas e as 7 funções do schema `public` pertencem a `nea_loto_schema_owner`.

## Papéis e privilégios

Papéis criados:
- `nea_loto_schema_owner`: NOLOGIN, proprietário do schema e objetos.
- `nea_loto_migrator`: LOGIN, NOINHERIT, pode assumir explicitamente o schema owner para migrations.
- `nea_loto_runtime`: LOGIN, NOINHERIT, privilégios mínimos de execução.
- `nea_loto_audit_reader`: LOGIN, NOINHERIT, somente leitura.

Consulta de catálogo confirmou que os três papéis de aplicação não são superusuários e não têm `CREATEROLE`, `CREATEDB`, `REPLICATION`, `BYPASSRLS` nem permissão CREATE no schema public.

Matriz de privilégios efetivos verificada:
- Runtime: SELECT e INSERT; UPDATE somente nas tabelas operacionais explicitamente concedidas; sem DELETE, TRUNCATE ou CREATE.
- Auditor: SELECT; sem INSERT, UPDATE, DELETE ou CREATE.
- Migrator: sem privilégios de DML em objetos; uso de schema e associação SET explícita ao schema owner.
- Runtime e auditor não são membros do schema owner.

### Teste de papéis no banco isolado

Foi criada uma tabela temporária de prova sob o schema owner, com privilégios padrão aplicados. Em uma transação de teste:
- Runtime inseriu e leu registro.
- Runtime teve UPDATE, DELETE, TRUNCATE e CREATE negados.
- Auditor leu os registros.
- Auditor teve INSERT e UPDATE negados.
- As associações SET temporárias usadas pelo executor foram restauradas para SET FALSE.
- A tabela temporária foi removida.

As senhas dos papéis de aplicação não foram definidas nem exibidas.

## Smoke test funcional no banco isolado

Foram inseridos registros sintéticos identificados pelo prefixo `test:homologacao`:
- 1 rodada de teste;
- 2 participantes;
- 1 cartela com 15 números em estrutura 3×9;
- 1 bola persistida;
- 1 resultado elegível de acumulado;
- 1 evento de auditoria.

Validações executadas:
- A função `validar_matriz_cartela_90` aceitou a cartela válida.
- Duplicidade de sequência de bola foi rejeitada.
- Alteração da configuração de premiação após a primeira bola foi rejeitada.
- UPDATE e DELETE de evento de auditoria foram rejeitados pelo trigger de imutabilidade.
- Cartela inexistente/inválida foi rejeitada pela função de validação.

Os dados sintéticos permanecem exclusivamente na branch de homologação. Eles não representam uma rodada real nem dados de jogadores reais.

## Integridade da branch main

Consulta final confirmou:
- `main` continua como branch default e primária.
- `main` não recebeu tabelas, migrations, papéis ou dados desta execução.
- Métrica de bytes escritos reportada para `main`: zero.
- Toda a estrutura e os dados sintéticos desta homologação estão na branch `homologacao-neon-20261222`.

## Pendências — não homologadas

1. Definir credenciais seguras para runtime e audit reader e armazená-las no cofre/ambiente de homologação. Nenhuma senha foi criada nesta execução.
2. Executar a API .NET real contra essa branch usando a connection string de runtime, incluindo os repositórios e os testes de integração existentes.
3. Executar Auth0 + API + PostgreSQL + SignalR de ponta a ponta com persistência real.
4. Testar recuperação/replay após desconexão com banco compartilhado e, posteriormente, múltiplas instâncias.
5. Executar backup/restore do banco Neon isolado e medir RPO/RTO. O backup/restore do CI descartável não substitui este teste.
6. Introduzir/confirmar um ledger de migrations versionado com checksum e política de execução idempotente. Os scripts atuais não registram por si próprios uma tabela de histórico de migrations; a evidência desta aplicação está no relatório e nos logs da execução.
7. Repetir testes de segurança e concorrência integrados e obter aceite formal.

**Production permanece HOLD.** Esta execução não autoriza merge da PR #18, promoção da branch, alteração da branch `main` ou deploy de produção.
