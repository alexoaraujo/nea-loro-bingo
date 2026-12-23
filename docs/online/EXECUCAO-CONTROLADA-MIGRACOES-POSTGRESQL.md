# Execução controlada de migrations PostgreSQL

## Objetivo

O projeto `NeaLotoBingo.Migracoes` é o ponto de entrada explícito para aplicar a cadeia versionada de migrations. A API de runtime não aplica migrations automaticamente.

## Pré-requisitos

- PostgreSQL 18 no banco exclusivo `nea_loto_bingo`.
- Conexão de migração separada da conexão Runtime e da conexão Auditor.
- Papel `nea_loto_migrator` com associação `SET TRUE` ao papel `nea_loto_schema_owner`.
- Connection string em `NEA_MIGRATION_DATABASE_URL`, com `SSL Mode=VerifyFull` e `Channel Binding=Require`.
- Certificados/CA e credenciais fornecidos pelo cofre de segredos; nunca gravar valores no repositório ou em logs.

## Execução

Na raiz do repositório:

```bash
dotnet build apps/servidor/NeaLotoBingo.Migracoes/NeaLotoBingo.Migracoes.csproj --configuration Release
dotnet run --project apps/servidor/NeaLotoBingo.Migracoes/NeaLotoBingo.Migracoes.csproj --configuration Release
```

O executável procura as migrations numeradas no diretório publicado. É possível fornecer outro diretório como primeiro argumento para cenários controlados de teste.

## Garantias implementadas

1. Lock consultivo transacional impede duas aplicações simultâneas.
2. O executor assume `nea_loto_schema_owner` quando conectado como migrator com permissão SET.
3. A cadeia é aplicada em uma transação PostgreSQL única.
4. Ledger `public.nea_schema_migrations` registra identificador, SHA-256, instante UTC, duração e executor.
5. Reexecução com o mesmo checksum é ignorada.
6. Migration já registrada com checksum diferente interrompe a execução.
7. Falha/cancelamento antes do COMMIT reverte DDL e ledger; a próxima execução pode retomar.
8. Runtime, Auditor, Migrator e PUBLIC não recebem privilégios sobre o ledger.

## Restrição importante para a homologação Neon existente

A branch Neon `homologacao-neon-20261222` recebeu anteriormente as 22 migrations por execução manual e **não possui ledger compatível**. Não executar o novo CLI nessa branch: ele não deve presumir que o schema já existente corresponde ao histórico versionado, e tentaria aplicar a cadeia sem baseline.

A adoção do ledger nessa branch exige uma etapa separada de baseline: comparar cada objeto/catálogo com o resultado esperado das 22 migrations, validar checksums do commit exato que originou o schema e inserir o baseline com trilha auditável. Essa operação deve ser preparada e aprovada separadamente; não foi executada.

## Segurança operacional

- Nunca executar migrations em bancos legados ou em `main` Neon.
- Nunca usar a credencial Runtime para migrations.
- Não habilitar auto-migration no startup da API.
- Antes de qualquer execução em ambiente persistente: backup validado, janela operacional, plano de rollback/recuperação e autorização explícita.
- Production permanece HOLD até homologação integrada e aceite formal.
