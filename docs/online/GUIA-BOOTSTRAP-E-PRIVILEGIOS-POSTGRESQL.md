# Guia de bootstrap e privilégios do PostgreSQL

**Idioma oficial:** português do Brasil.  
**Estado:** procedimento técnico em validação; não executar em banco persistente sem autorização formal.

## 1. Objetivo

Definir a ordem segura para preparar o papel proprietário do banco, aplicar as migrations e, depois, conceder os privilégios mínimos aos papéis de migração, runtime e auditoria.

Os scripts não definem senhas. As credenciais de login devem ser criadas e rotacionadas pelo cofre ou console do provedor.

## 2. Papéis

| Papel | Login | Responsabilidade |
|---|---|---|
| `nea_loto_schema_owner` | Não | Proprietário do schema e dos objetos da aplicação. |
| `nea_loto_migrator` | Sim | Assume `nea_loto_schema_owner` com `SET ROLE` durante migrations autorizadas. |
| `nea_loto_runtime` | Sim | Operação da aplicação, sem propriedade de objetos. |
| `nea_loto_audit_reader` | Sim | Leitura das tabelas para auditoria. |

O administrador de bootstrap é uma identidade separada. O teste automatizado usa um administrador com `CREATEROLE`, sem `SUPERUSER`, que também é proprietário do banco e do schema inicial `public`.

## 2.1 Papel administrativo já existente no Neon

A pré-checagem somente leitura do projeto `nea-loto-bingo-online` identificou que `nea_loto_owner` já existe como login proprietário do banco, com atributos administrativos do Neon. Esse papel **não** será renomeado, desativado, reduzido ou usado como identidade da API.

O proprietário de objetos será `nea_loto_schema_owner NOLOGIN`, separado do administrador `nea_loto_owner`. O bootstrap concede ao administrador a associação `SET TRUE` para assumir o proprietário de objetos durante migrations, sem herança permanente. Runtime e audit_reader nunca recebem associação ao administrador.

## 3. Ordem obrigatória

A sequência é importante: o papel owner precisa existir antes da criação das tabelas, para que os objetos sejam pertencentes a `nea_loto_schema_owner`. O script de grants finais depende da função criada pelas migrations.

1. Preparar backup e confirmar que o banco de destino é o correto.
2. Conectar como administrador com `CREATEROLE`, propriedade do banco e autoridade para transferir o schema `public`.
3. Executar `00_bootstrap_proprietario_neon.sql`.
4. Na mesma identidade administrativa, executar `SET ROLE nea_loto_schema_owner` e aplicar, em ordem numérica, as migrations `001` a `019`.
5. Executar `RESET ROLE`.
6. Executar `01_papeis_e_grants_neon.sql` como o administrador.
7. Configurar as credenciais dos papéis de login fora dos scripts SQL.
8. Validar as conexões e permissões efetivas antes de liberar qualquer aplicação.

### 3.1 Bootstrap do proprietário

Arquivo: `apps/servidor/NeaLotoBingo.Persistencia.PostgreSQL/Seguranca/00_bootstrap_proprietario_neon.sql`.

O script cria `nea_loto_schema_owner NOLOGIN` se necessário, concede ao administrador a opção explícita de assumir o papel sem herdar seus privilégios permanentemente, transfere o schema `public` e remove a permissão `CREATE` de `PUBLIC`.

O administrador executor deve:
- possuir `CREATEROLE`;
- ser o criador do papel owner ou possuir `ADMIN OPTION` sobre ele;
- ser proprietário do schema `public` ou ter autorização equivalente para transferir sua propriedade;
- ter permissão para executar os comandos de alteração no banco.

A associação automática recebida por um administrador CREATEROLE ao criar um papel pode nascer com `SET FALSE`. Por isso, o bootstrap concede explicitamente `SET TRUE`, mantendo `INHERIT FALSE`.

### 3.2 Aplicação das migrations

Após o bootstrap, o administrador deve assumir o papel proprietário antes de aplicar as migrations:

```sql
SET ROLE nea_loto_schema_owner;
-- Aplicar Migrations/001_*.sql até Migrations/019_*.sql em ordem.
RESET ROLE;
```

Não aplicar as migrations como `postgres` ou como outro proprietário e depois tentar transferir apenas o schema. Tabelas e funções criadas por outra identidade continuam pertencendo à identidade que as criou; o teste do CI demonstrou que o papel owner não consegue conceder privilégios sobre objetos dos quais não é proprietário.

### 3.3 Grants finais

Arquivo: `apps/servidor/NeaLotoBingo.Persistencia.PostgreSQL/Seguranca/01_papeis_e_grants_neon.sql`.

O script:
- exige que `nea_loto_schema_owner` já exista;
- cria os papéis de aplicação ausentes;
- habilita `SET ROLE` para o administrador e para o migrador, sem herança automática;
- executa revogações e concessões de schema, tabelas, funções e privilégios padrão assumindo explicitamente `nea_loto_schema_owner`;
- mantém concessões de `CONNECT` no banco fora do `SET ROLE`, para serem feitas pelo proprietário do banco;
- remove privilégios de conexão temporária de `PUBLIC` e concede conexão aos papéis previstos.

## 4. Matriz de privilégios

- **Runtime:** `SELECT` e `INSERT` nas tabelas existentes e futuras; `UPDATE` somente em `rodadas`, `outbox_mensagens`, `participantes_rodada`, `jogadores`, `etapas_premiacao_rodada` e `salas`. Não recebe `DELETE`, `TRUNCATE` ou `CREATE` no schema.
- **Audit reader:** `SELECT` nas tabelas existentes e futuras. Não recebe escrita nem criação de objetos.
- **Migrator:** acesso ao schema e associação `SET TRUE` com owner; não recebe `CREATE` diretamente. Deve executar `SET ROLE nea_loto_schema_owner` na janela de migration.
- **Owner:** papel sem login que detém o schema e os objetos da aplicação.

As migrations 001–019 revisadas não criam sequences `SERIAL`, `IDENTITY` ou `CREATE SEQUENCE`. Se uma migration futura introduzir sequences, os privilégios de uso/leitura correspondentes devem ser projetados e testados antes da integração.

## 5. Evidência automatizada

O workflow `.github/workflows/servidor-dotnet.yml` mantém um segundo serviço PostgreSQL 18 descartável, separado do banco de integração principal, para evitar colisões entre papéis globais do cluster.

O CI 357 validou a versão anterior do script; o CI 361 validou a sequência completa com o nome anterior do papel proprietário. Após a pré-checagem somente leitura do Neon, foi confirmado que `nea_loto_owner` já existe como administrador/login proprietário do banco. O código foi ajustado para preservar esse papel e usar `nea_loto_schema_owner` como proprietário NOLOGIN dos objetos. Essa versão foi aprovada no CI 368, commit `7ae6503f2e8ec18d0c238c4b4e85f9ccdfa5c1b2`, e revalidada no CI 371, commit `c138e88864355b5e54309fc4b1eb0cf7018be11a`, que também confirmou que runtime, audit_reader e migrator não recebem associação ao administrador `nea_loto_owner` e que o administrador permanece LOGIN/CREATEROLE sem SUPERUSER.
- criou administrador CREATEROLE não-superusuário;
- executou `00_bootstrap_proprietario_neon.sql`;
- aplicou migrations 001–019 com a mesma identidade administrativa sob `SET ROLE nea_loto_schema_owner`;
- executou `01_papeis_e_grants_neon.sql`;
- abriu conexões reais como runtime, audit_reader e migrator;
- verificou permissões positivas e negativas, inclusive privilégios padrão de uma tabela criada depois;
- removeu o banco e os papéis temporários.

O CI 368 aprovou 52 testes PostgreSQL, 36 de domínio e 18 HTTP, além do job de backup/restauração sintéticos. O teste criou o administrador `nea_loto_owner` com CREATEROLE e sem SUPERUSER, executou o bootstrap `00`, aplicou as migrations 001–019 sob `SET ROLE nea_loto_schema_owner`, executou os grants `01` e validou conexões reais como runtime, audit_reader e migrator. A validação demonstra o comportamento no PostgreSQL 18 descartável sob o modelo de nomes atual.

## 6. Limites e bloqueios

A aprovação do CI não comprova compatibilidade operacional específica do Neon. A inspeção somente leitura identificou `nea_loto_owner` como administrador/login proprietário do banco, com CREATEROLE, e o schema `public` pertencente a `pg_database_owner`; o usuário atual tem CREATE/USAGE no schema e CREATE no banco. Ainda é necessário confirmar novamente, imediatamente antes de qualquer DDL, sem executar alterações:
- qual papel administrativo real tem `CREATEROLE`;
- se ele é proprietário do banco e pode transferir o schema `public`;
- se possui `ADMIN OPTION` sobre o papel owner, quando este já existir;
- se o provedor permite as opções `INHERIT` e `SET` utilizadas;
- se há backup válido e procedimento de restauração testado para o banco de destino.

Não executar os scripts no SQL Server legado, no Neon do projeto `sorteio`, no clone `dbBingo` ou em qualquer banco persistente sem autorização explícita.

**PRODUCTION: HOLD.**
