# Resultado da validação de credenciais Neon — 22/12/2026

## Escopo

Validação executada exclusivamente contra a branch isolada de homologação:

- Projeto: `nea-loto-bingo-online`
- Branch: `homologacao-neon-20261222`
- Branch ID: `br-long-lab-b6tjaf0o`
- Banco: `nea_loto_bingo`
- Endpoint: `ep-round-tooth-b6bv4f9o`

Nenhuma conexão foi direcionada à branch `main`.

## Evidências

Workflow: [Homologação real Neon — Runtime e Auditor](https://github.com/alexoaraujo/nea-loto-bingo/actions)

- Disponibilidade dos secrets Runtime e Auditor no runner: PASS.
- Validação estrutural dos parâmetros de conexão, host, database, username e exigências TLS: PASS.
- Autenticação PostgreSQL Runtime: FAIL — SQLSTATE `28P01`.
- Autenticação PostgreSQL Auditor: FAIL — SQLSTATE `28P01`.
- Consulta de privilégios e prontidão da API: NÃO EXECUTADAS, pois a autenticação falhou antes dessas etapas.
- Operações de escrita: NÃO EXECUTADAS.
- API conectada ao Neon: NÃO INICIADA.

A consulta de metadados de papéis Neon informa `authentication_method=password` para os dois papéis, portanto os papéis possuem método de autenticação por senha. O SQLSTATE `28P01` demonstra que as credenciais fornecidas pelos secrets não correspondem às senhas aceitas pelo endpoint/branch testado. Não é evidência de falha de rede nem de TLS.

## Próxima ação necessária

O mantenedor deve reconciliar as senhas dos papéis na branch de homologação e os valores dos secrets GitHub:

1. No Neon Console, selecionar o projeto `nea-loto-bingo-online` e a branch `homologacao-neon-20261222`.
2. Redefinir a senha de `nea_loto_runtime` e copiar a connection string gerada para esse papel.
3. Redefinir a senha de `nea_loto_audit_reader` e copiar a connection string gerada para esse papel.
4. Atualizar, diretamente no GitHub, os secrets `NEA_HOMOLOGATION_RUNTIME_DATABASE_URL` e `NEA_HOMOLOGATION_AUDIT_DATABASE_URL` com as respectivas strings completas.
5. Não enviar senhas, connection strings ou tokens ao chat.
6. Após a atualização, repetir o workflow. O teste só será considerado aprovado quando ambos os papéis autenticarem, passarem as verificações de privilégios/TLS e a API retornar HTTP 200 em `/api/v1/prontidao`.

## Governança

- A branch Neon `main` não foi modificada.
- Nenhuma migration foi executada nesta etapa.
- Nenhum dado de jogo foi gravado nesta etapa.
- PR #18 permanece Draft e sem merge.
- Production permanece HOLD.
