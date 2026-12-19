# Banco novo — baseline e isolamento de legado

Projeto: NEA Loto Bingo Online  
Data: 2026-12-19  
Estado: **PROVISIONADO — INSPEÇÃO INICIAL READ-ONLY — SEM SCHEMA DE NEGÓCIO**  
Production: **HOLD**

## 1. Regra de isolamento obrigatória

O novo NEA Loto Bingo Online utiliza exclusivamente o projeto Neon dedicado abaixo. É proibido conectar o backend, ferramentas de migração, testes ou clientes do NEA ao SQL Server legado, ao projeto Neon `sorteio` ou ao clone de auditoria `dbbingo`.

O legado será fonte de evidência documental: código recuperado, relatórios SQL exportados, TypeLib, formulários, ASM, páginas ASP e relatórios de schema já produzidos. Comparações não devem abrir conexão com bancos legados.

## 2. Projeto Neon dedicado

| Campo | Valor |
|---|---|
| Projeto | `nea-loto-bingo-online` |
| Project ID | `red-violet-87288642` |
| Região | `aws-sa-east-1` |
| PostgreSQL | 18 |
| Branch | `main` |
| Branch ID | `br-fragrant-bird-b6uvmxao` |
| Database | `nea_loto_bingo` |
| Papel inicial | `nea_loto_owner` |
| Compute inicial | 0.25–1 CU |
| Histórico PITR configurado | 21.600 segundos (6 horas) |
| Estado da branch | ready |
| Proteção da branch | Não disponível no plano Neon atual |

Console: https://console.neon.tech/app/projects/red-violet-87288642/branches/br-fragrant-bird-b6uvmxao

Não registrar senha, connection string ou token em Git, documentação, logs ou artefatos.

## 3. Inspeção executada

Consultas de catálogo/read-only em 2026-12-19:
- branch `main` existe e está pronta;
- database `nea_loto_bingo` existe;
- schema `public` existe;
- nenhuma tabela ou view de negócio foi encontrada;
- nenhum dado de aplicação foi inserido;
- nenhum DDL/DML foi executado.

A tentativa de habilitar proteção de branch foi recusada pelo plano Neon atual. Nenhuma alteração foi aplicada por essa tentativa.

## 4. Fronteiras de privilégio pretendidas

- `nea_loto_owner`: dono administrativo para migrations controladas; não usar na aplicação.
- `nea_loto_migrator`: papel futuro para executar migrations, limitado ao necessário.
- `nea_loto_runtime`: papel futuro da API, sem DDL e sem privilégios de proprietário.
- `nea_loto_audit_reader`: papel futuro de leitura de auditoria, sem escrita.

Os três últimos papéis ainda não foram criados. Criá-los somente com migration revisada na fase de dados.

## 5. Comparação sem conexão ao legado

A comparação é feita entre:
1. metadados já exportados e documentados do schema legado;
2. contratos de dados observados em código recuperado;
3. novo modelo lógico proposto;
4. inspeção read-only do novo Neon, que neste marco está vazio.

Não copiar tabelas/colunas automaticamente. Não executar SQL legado, stored procedures ou scripts de origem no projeto novo.

## 6. Política de alteração

- Fase 01: somente inspeção, modelo lógico e documentação.
- Fase 02: solução compilável e contratos, sem migrations de domínio.
- Fase 03: migrations aditivas no novo Neon, testadas primeiro em branch temporária e revisadas.
- Nunca apontar migrations para projeto `sorteio`, banco `dbbingo` ou servidor SQL Server.
- Nenhuma migration destrutiva sem autorização explícita e backup verificado.
- Production permanece HOLD.

## 7. Limitações conhecidas

- Neon Free não permite proteger branches neste projeto/plano.
- Histórico PITR configurado para 6 horas; isso não substitui backup lógico independente.
- A aplicação ainda não existe; nenhum teste de aplicação ou de conectividade foi executado.
