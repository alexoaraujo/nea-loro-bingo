# AUD-10 — Modelo de papéis e privilégios mínimos do PostgreSQL

**Projeto:** NEA Loto Bingo Online  
**Branch:** `platform/online-foundation`  
**Escopo:** proprietário, migrador, runtime e leitor de auditoria.  
**Estado:** MODELO E SCRIPT IMPLEMENTADOS; CI 267 APROVADO; NÃO APLICADO AO NEON.  
**Idioma:** português do Brasil.

## 1. Objetivo

Separar as credenciais e responsabilidades do banco, impedindo que a API execute DDL, apague trilhas auditáveis ou use privilégios de proprietário. O leitor de auditoria deve consultar dados sem poder alterá-los.

## 2. Papéis

| Papel | Tipo | Responsabilidade |
|---|---|---|
| `nea_loto_owner` | NOLOGIN no provisionamento de teste; papel administrativo existente no Neon | Propriedade do schema e objetos; não usado pela API |
| `nea_loto_migrator` | LOGIN, NOINHERIT | Conexão de migração; assume explicitamente `nea_loto_owner` durante janela controlada |
| `nea_loto_runtime` | LOGIN, NOINHERIT | API e workers |
| `nea_loto_audit_reader` | LOGIN, NOINHERIT | Consultas de auditoria somente leitura |

O script não define senhas. Credenciais devem ser criadas e rotacionadas pelo console/cofre do provedor. O migrador deve executar `SET ROLE nea_loto_owner` antes de aplicar migrations. Sem assumir esse papel, não deve criar objetos.

## 3. Matriz de privilégios

### Runtime
- `USAGE` no schema `public`; sem `CREATE`.
- `SELECT, INSERT` nas tabelas existentes.
- `UPDATE` somente em `rodadas`, `outbox_mensagens`, `participantes_rodada`, `jogadores`, `etapas_premiacao_rodada` e `salas`.
- Sem `DELETE`, `TRUNCATE`, `CREATE`, `ALTER`, `DROP`, ownership ou superusuário.
- As trilhas protegidas pela migration 016 continuam imutáveis mesmo em operações permitidas por tabela; etapas só aceitam ABERTA → ENCERRADA.
- Privilégios padrão de tabelas futuras: somente SELECT e INSERT; UPDATE exige concessão explícita.

### Audit reader
- `USAGE` no schema.
- `SELECT` nas tabelas existentes e futuras.
- Sem INSERT, UPDATE, DELETE, TRUNCATE, DDL ou ownership.

### Migrator
- LOGIN sem privilégios herdados automaticamente.
- Não recebe CREATE no schema diretamente.
- Pode assumir `nea_loto_owner` explicitamente por associação de papel com `INHERIT FALSE, SET TRUE`.
- As migrations devem ser executadas sob `SET ROLE nea_loto_owner`; depois da janela, encerrar a sessão.

### Owner
- Responsável por ownership, DDL e migrations.
- Nunca configurar como credencial da API, painel público ou worker.
- Credencial administrativa deve permanecer protegida e fora do repositório.

## 4. Artefato

Script versionado:
`apps/servidor/NeaLotoBingo.Persistencia.PostgreSQL/Seguranca/01_papeis_e_grants_neon.sql`.

O script:
- cria papéis somente quando ainda não existem;
- não grava nem redefine senhas;
- transfere a propriedade do schema `public` para `nea_loto_owner`;
- revoga privilégios de PUBLIC, inclusive CONNECT/TEMPORARY no banco, CREATE/USAGE no schema e EXECUTE em funções;
- concede privilégios explícitos ao runtime e ao leitor;
- define privilégios padrão mínimos para novas tabelas;
- não executa migrations nem modifica registros de negócio.

O script deve ser revisado no contexto real do projeto Neon antes da aplicação. Não usar em outros bancos ou projetos.

## 5. Teste automatizado

O projeto de testes copia o script para a saída e o executa no PostgreSQL 18 efêmero do CI. O teste `PapeisDoBancoAplicamPrivilegiosMinimos` verifica:

1. runtime consegue consultar dados;
2. runtime não consegue criar tabela;
3. runtime não consegue excluir rodada;
4. audit reader não consegue inserir;
5. migrator não consegue criar objetos sem assumir owner;
6. migrator consegue criar e remover objeto de teste somente após `SET ROLE nea_loto_owner`.

Falhas intermediárias:
- Run 266 — ID `50558194658` — falhou por delimitador incorreto no bloco DO que concedia CONNECT ao banco atual. Causa identificada: substituição textual interpretou `$$` como marcador de substituição e reduziu para `$`.
- Correção: restauração dos delimitadores `DO $$ ... $$;` no script.
- Run 267 — ID `50558327710` — SUCCESS.

## 6. Evidência de CI

### Run 267
- Commit: `c18cc6e1aa7d656da5e98b878711f445361b7b47`.
- Resultado: **SUCCESS**.
- Persistência PostgreSQL: 42/42; domínio: 36/36; API HTTP: 7/7.
- Total: 85/85 testes aprovados.

### Endurecimento de PUBLIC e Run 277
- Revogados CONNECT e TEMPORARY de PUBLIC no banco atual, mantendo concessão explícita aos quatro papéis.
- Revogados todos os privilégios de PUBLIC no schema e EXECUTE em funções; runtime recebe EXECUTE somente na função de validação necessária.
- Privilégios padrão futuros também revogam acesso implícito de PUBLIC.
- O teste verifica ACLs em `pg_database` e `pg_proc`, além de confirmar operações permitidas e negadas para cada papel.
- Run 274 falhou por delimitador `DO $` reduzido a `DO # AUD-10 — Modelo de papéis e privilégios mínimos do PostgreSQL

**Projeto:** NEA Loto Bingo Online  
**Branch:** `platform/online-foundation`  
**Escopo:** proprietário, migrador, runtime e leitor de auditoria.  
**Estado:** MODELO E SCRIPT IMPLEMENTADOS; CI 267 APROVADO; NÃO APLICADO AO NEON.  
**Idioma:** português do Brasil.

## 1. Objetivo

Separar as credenciais e responsabilidades do banco, impedindo que a API execute DDL, apague trilhas auditáveis ou use privilégios de proprietário. O leitor de auditoria deve consultar dados sem poder alterá-los.

## 2. Papéis

| Papel | Tipo | Responsabilidade |
|---|---|---|
| `nea_loto_owner` | NOLOGIN no provisionamento de teste; papel administrativo existente no Neon | Propriedade do schema e objetos; não usado pela API |
| `nea_loto_migrator` | LOGIN, NOINHERIT | Conexão de migração; assume explicitamente `nea_loto_owner` durante janela controlada |
| `nea_loto_runtime` | LOGIN, NOINHERIT | API e workers |
| `nea_loto_audit_reader` | LOGIN, NOINHERIT | Consultas de auditoria somente leitura |

O script não define senhas. Credenciais devem ser criadas e rotacionadas pelo console/cofre do provedor. O migrador deve executar `SET ROLE nea_loto_owner` antes de aplicar migrations. Sem assumir esse papel, não deve criar objetos.

## 3. Matriz de privilégios

### Runtime
- `USAGE` no schema `public`; sem `CREATE`.
- `SELECT, INSERT` nas tabelas existentes.
- `UPDATE` somente em `rodadas`, `outbox_mensagens`, `participantes_rodada`, `jogadores`, `etapas_premiacao_rodada` e `salas`.
- Sem `DELETE`, `TRUNCATE`, `CREATE`, `ALTER`, `DROP`, ownership ou superusuário.
- As trilhas protegidas pela migration 016 continuam imutáveis mesmo em operações permitidas por tabela; etapas só aceitam ABERTA → ENCERRADA.
- Privilégios padrão de tabelas futuras: somente SELECT e INSERT; UPDATE exige concessão explícita.

### Audit reader
- `USAGE` no schema.
- `SELECT` nas tabelas existentes e futuras.
- Sem INSERT, UPDATE, DELETE, TRUNCATE, DDL ou ownership.

### Migrator
- LOGIN sem privilégios herdados automaticamente.
- Não recebe CREATE no schema diretamente.
- Pode assumir `nea_loto_owner` explicitamente por associação de papel com `INHERIT FALSE, SET TRUE`.
- As migrations devem ser executadas sob `SET ROLE nea_loto_owner`; depois da janela, encerrar a sessão.

### Owner
- Responsável por ownership, DDL e migrations.
- Nunca configurar como credencial da API, painel público ou worker.
- Credencial administrativa deve permanecer protegida e fora do repositório.

## 4. Artefato

Script versionado:
`apps/servidor/NeaLotoBingo.Persistencia.PostgreSQL/Seguranca/01_papeis_e_grants_neon.sql`.

O script:
- cria papéis somente quando ainda não existem;
- não grava nem redefine senhas;
- transfere a propriedade do schema `public` para `nea_loto_owner`;
- revoga privilégios de PUBLIC, inclusive CONNECT/TEMPORARY no banco, CREATE/USAGE no schema e EXECUTE em funções;
- concede privilégios explícitos ao runtime e ao leitor;
- define privilégios padrão mínimos para novas tabelas;
- não executa migrations nem modifica registros de negócio.

O script deve ser revisado no contexto real do projeto Neon antes da aplicação. Não usar em outros bancos ou projetos.

## 5. Teste automatizado

O projeto de testes copia o script para a saída e o executa no PostgreSQL 18 efêmero do CI. O teste `PapeisDoBancoAplicamPrivilegiosMinimos` verifica:

1. runtime consegue consultar dados;
2. runtime não consegue criar tabela;
3. runtime não consegue excluir rodada;
4. audit reader não consegue inserir;
5. migrator não consegue criar objetos sem assumir owner;
6. migrator consegue criar e remover objeto de teste somente após `SET ROLE nea_loto_owner`.

Falhas intermediárias:
- Run 266 — ID `50558194658` — falhou por delimitador incorreto no bloco DO que concedia CONNECT ao banco atual. Causa identificada: substituição textual interpretou `$$` como marcador de substituição e reduziu para `$`.
- Correção: restauração dos delimitadores `DO $$ ... $$;` no script.
- Run 267 — ID `50558327710` — SUCCESS.

## 6. Evidência de CI

 durante atualização textual; corrigido com substituição literal segura.
- Run 276 falhou na compilação por escopo da conexão de teste; corrigido.
- Run 277 — ID `50559074405`, commit `8ebe074b192b48bbf95197a60b2fb16c067f20a8` — **SUCCESS**.
- Persistência 43/43; domínio 36/36; API 7/7 — **86/86 testes**; zero avisos e zero erros de compilação.

O teste executou o script de papéis no PostgreSQL efêmero. Isso comprova a matriz no ambiente de teste, não a configuração real do Neon.

## 7. Pendências e restrições

- Não aplicar o script ao Neon sem revisão e autorização.
- Confirmar se o papel atual `nea_loto_owner` do Neon pode assumir ownership do schema e conceder associação ao migrator conforme a política do provedor.
- Criar credenciais sem senha no Git; definir senhas pelo console/cofre.
- Testar login real de cada papel usando suas próprias connection strings.
- Testar a API completa usando somente `nea_loto_runtime`.
- Testar relatórios e auditoria usando somente `nea_loto_audit_reader`.
- Registrar evidências de 42501 para DDL e escrita do leitor.
- Verificar privilégios de extensões/funções e políticas do provedor.
- Preparar backup independente e teste de restauração antes de aplicar migrations.

## 8. Preservação e produção

Nenhum papel ou grant foi criado no Neon. O script foi executado exclusivamente no PostgreSQL 18 efêmero do CI. Nenhum banco legado foi alterado.

**Produção permanece BLOQUEADA até homologação formal.**
