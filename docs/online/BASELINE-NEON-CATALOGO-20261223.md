# Reconciliação read-only da baseline Neon — 2026-12-23

## Escopo e segurança

- Projeto Neon: `red-violet-87288642`.
- Branch de homologação: `br-long-lab-b6tjaf0o` (`homologacao-neon-20261222`).
- Banco: `nea_loto_bingo`, PostgreSQL 18, estado READY.
- Inspeção realizada por consultas de catálogo somente leitura (`information_schema`, `pg_catalog` e `pg_indexes`).
- Nenhuma migration, DDL, DML, criação de ledger ou alteração de role foi executada nesta branch. O registro Neon reportou `written_data_bytes=0` no momento da inspeção.
- Branch principal Neon não foi consultada para escrita ou modificada.

## Inventário observado

| Objeto | Quantidade |
|---|---:|
| Tabelas em `public` | 20 |
| Colunas | 151 |
| Constraints, incluindo NOT NULL | 258 |
| Índices | 59 |
| Funções/procedures | 7 |
| Linhas de evento em `information_schema.triggers` | 31 |
| Views | 0 |
| Sequences | 0 |
| **Objetos catalogados na impressão digital** | **506** |

Os 31 registros de trigger correspondem a combinações de tabela/evento. Não devem ser interpretados como 31 nomes de triggers distintos.

## Impressão digital de catálogo

A consulta de inventário normaliza e ordena:
- nome/ordem/tipo/default/nullability das colunas;
- tipo e definição das constraints;
- definição dos índices;
- definição das funções;
- timing, evento e ação dos triggers;
- definições de views e metadados de sequences.

Resultado observado em Neon:

- Contagem: `506`
- MD5 do inventário normalizado: `91aa7b5027f248f89d7762f5009eb726`

Fingerprints por categoria, também medidos no Neon:
- Colunas: `ffe2ff42dd99c728128ec99072a88afe`.
- Constraints: `54d38e760680fb0cf70b114ec75f484b`.
- Funções: `2f02a697b3c10f56f83143cb225795dd`.
- Índices: `ceece70a237797ad224af0be14c86ab1`.
- Eventos de trigger: `5e03e0dc9b3069a303113fa7a57d8c27`.

Esta impressão digital é um comparador de catálogo, não substitui os SHA-256 dos arquivos de migration e não prova equivalência de dados, ownership, grants, policies ou configurações externas.

## Cadeia versionada

O commit desta branch contém 22 arquivos SQL numerados, de `001_fundacao_sorteio.sql` a `022_agendamento_rodadas.sql`. A tabela `public.nea_schema_migrations` ainda não existe na branch Neon inspecionada.

Foi acrescentado ao conjunto de testes PostgreSQL 18 o teste `BaselineCatalogoPublicoCorrespondeAsVinteEDuasMigrations`, que:
1. executa o mesmo inventário no PostgreSQL descartável após aplicar a cadeia versionada;
2. exclui somente a futura tabela de ledger `nea_schema_migrations` da impressão digital;
3. exige 506 objetos e o fingerprint `91aa7b5027f248f89d7762f5009eb726`.

O teste de baseline e a comparação por categoria passaram em PostgreSQL 18 descartável no run 51239797918; o workflow completo teve falha independente no teste de reconexão do painel público. O TRX confirmou PASS específico do teste de baseline.

Também foi implementado `VerificadorBaselinePostgreSQL`, em transação READ ONLY, com visibilidade integral via `SET ROLE nea_loto_schema_owner` quando permitido. O CLI agora exige `--validar-baseline` para validar e `--aplicar` para executar DDL; sem modo explícito apenas mostra ajuda. O novo teste `VerificadorBaselineEReadOnlyEReconheceLedgerCompleto` está em CI.

## Auditoria read-only de papéis e privilégios

Consulta de catálogo em 2026-12-23 na mesma branch:

- Os quatro papéis de aplicação existem e não possuem SUPERUSER, CREATEDB, CREATEROLE, REPLICATION ou BYPASSRLS.
- `nea_loto_schema_owner`: NOLOGIN, NOINHERIT, sem atributos administrativos.
- `nea_loto_migrator`: LOGIN, NOINHERIT, associação a `nea_loto_schema_owner` com `SET TRUE` e `INHERIT FALSE`.
- `public` e as 20 tabelas pertencem a `nea_loto_schema_owner`; as 7 funções também pertencem a esse papel e nenhuma é SECURITY DEFINER.
- Runtime: SELECT em 20/20 tabelas, INSERT em 20/20, UPDATE em 8/20, DELETE em 0 e TRUNCATE em 0.
- Auditor: SELECT em 20/20 tabelas e nenhum privilégio de escrita.
- Runtime e Auditor têm USAGE no schema `public`, sem CREATE.
- Não existem políticas RLS em `public`; a autorização de negócio permanece na API e nas consultas de participação.
- Única extensão instalada: `plpgsql`.
- O owner de banco `nea_loto_owner` é uma identidade administrativa separada, com atributos elevados do provedor; não é concedido à aplicação. O banco concede CONNECT aos quatro papéis operacionais e ao owner.

A inspeção é read-only. Não foram alterados roles, grants, defaults ou ACLs.

## Estado das branches Neon e PITR

Releitura read-only do estado do provedor:
- `main` (`br-fragrant-bird-b6uvmxao`): PostgreSQL 18, READY, branch primária/default, `written_data_bytes=0`.
- `homologacao-neon-20261222` (`br-long-lab-b6tjaf0o`): PostgreSQL 18, READY, `written_data_bytes=0`.
- `nea-homologacao-pitr-restore-lab-20261223` (`br-royal-night-b6dtugm1`): PostgreSQL 18, READY, filha da homologação, `written_data_bytes=0`; timestamp PITR efetivo `2026-12-23T01:37:09Z`.

Nenhuma dessas branches recebeu escrita nesta continuação. O timestamp efetivo PITR divergiu do solicitado; por isso, a branch restaurada não certifica RPO/RTO. A medição formal continua pendente de objetivos de RPO/RTO aprovados, um ponto de recuperação controlado e validação de invariantes dos dados.

## Procedimento seguro pendente para adoção do ledger

Não executar o CLI atual contra a branch Neon: sem ledger, ele tentaria executar DDL sobre objetos que já existem.

Sequência obrigatória antes de qualquer adoção:
1. Obter PASS do teste de fingerprint em PostgreSQL 18 descartável.
2. Comparar também as definições de roles, grants, ownership, triggers, policies e extensões; o fingerprint acima não cobre esses itens.
3. Gerar e revisar o manifesto SHA-256 dos 22 arquivos no commit aprovado.
4. Implementar/testar um modo explícito de adoção de baseline que valide fingerprint e checksums e registre os 22 IDs no ledger sem executar DDL.
5. Revisar o plano e obter autorização específica antes de executar qualquer gravação no Neon.
6. Depois da adoção, executar o CLI em modo de verificação/idempotência e comprovar que nenhuma migration é reaplicada.

**Estado atual: baseline parcialmente reconciliada por inventário; adoção do ledger e execução do CLI em Neon permanecem bloqueadas.**
