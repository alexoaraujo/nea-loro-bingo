# AUD-09 — Imutabilidade das trilhas auditáveis e etapas encerradas

**Projeto:** NEA Loto Bingo Online  
**Branch:** `platform/online-foundation`  
**Escopo:** proteção no PostgreSQL de fatos persistidos, registros de auditoria, conteúdo de cartelas e etapas de premiação.  
**Estado:** IMPLEMENTADO E VALIDADO NO CI 262.  
**Idioma:** português do Brasil.

## 1. Objetivo

Garantir que registros que representam fatos já ocorridos não possam ser alterados ou excluídos por operações SQL comuns, mesmo que uma falha futura na aplicação tente executar UPDATE, DELETE ou TRUNCATE.

A regra complementa a autorização da aplicação e o futuro modelo de privilégios mínimos. Não substitui a separação entre proprietário, migrador, runtime e leitor de auditoria.

## 2. Migration 016

Arquivo: `apps/servidor/NeaLotoBingo.Persistencia.PostgreSQL/Migrations/016_imutabilidade_registros_auditaveis.sql`.

### 2.1 Tabelas protegidas

A função `impedir_alteracao_registro_auditavel` e os gatilhos associados bloqueiam UPDATE, DELETE e TRUNCATE em:

- `bolas_sorteadas`;
- `chaves_idempotencia`;
- `eventos_rodada`;
- `eventos_sala`;
- `ganhadores`;
- `solicitacoes_marcacao_manual`;
- `reivindicacoes_ganhador`;
- `cartela_numeros`.

A tentativa gera SQLSTATE **55000**. A inclusão de novos registros continua permitida.

### 2.2 Etapas de premiação

A função `proteger_etapa_premiacao_encerrada` aplica as regras:

- etapa não pode ser excluída;
- identidade da etapa (rodada, código e ordem) não pode ser alterada;
- a única atualização de estado permitida é `ABERTA` para `ENCERRADA`;
- após encerrada, a etapa e seus metadados ficam imutáveis.

A transição normal de apuração e o encerramento sem ganhador continuam permitidos, pois ambos atualizam a etapa uma única vez de ABERTA para ENCERRADA.

## 3. Testes de regressão

Foram adicionados:
- `RegistrosDeSorteioEAuditoriaSaoImutaveis`: tenta alterar bola e evento de rodada e excluir chave de idempotência; espera SQLSTATE 55000.
- `EtapaEncerradaNaoPodeSerReabertaNemAlterada`: permite o fechamento normal e rejeita reabertura ou alteração posterior.
- `PosicaoDeCartelaDistribuidaNaoPodeSerMovida`: tenta alterar `cartela_numeros`, espera SQLSTATE 55000 e verifica que as duas cartelas permanecem com 15 posições.

A auditoria AUD-08 já havia testado a revalidação da matriz durante movimentação antes da política de imutabilidade. Com a migration 016, a movimentação passa a ser proibida em uma camada anterior, por decisão de integridade mais forte.

## 4. Falhas encontradas e correções

- Runs 259, 260 e 261 não foram aprovados porque um teste antigo da AUD-08 tentava excluir uma posição para simular movimentação. A nova regra de imutabilidade bloqueou corretamente essa operação com SQLSTATE 55000.
- O problema estava no teste, não na migration: a expectativa anterior tornou-se incompatível com a nova regra de negócio.
- O teste foi reescrito para tentar a movimentação diretamente e confirmar a rejeição pela regra de imutabilidade, além de conferir a preservação das 15 posições em cada cartela.
- A migration 016 foi ajustada para compor os nomes dos gatilhos dinâmicos de forma segura.

## 5. Evidência de CI

### Run 262
- ID: `50557915456`
- Commit: `d4dfb2faaa3e415121aae7c84385b250b37d065f`
- Resultado: **SUCCESS**.
- Persistência PostgreSQL: 41/41.
- Domínio: 36/36.
- API HTTP: 7/7.
- Total: **84/84 testes aprovados**.
- Compilações: zero avisos e zero erros.

A execução ocorreu em PostgreSQL 18 efêmero no GitHub Actions.

## 6. Limites e pendências

- Gatilhos não substituem privilégios mínimos. Um proprietário ou superusuário ainda pode alterar a estrutura, desabilitar gatilhos ou mudar o papel de replicação; por isso o runtime não deve ser proprietário nem receber DDL.
- O modelo de papéis e grants ainda precisa ser criado e testado.
- Revisar proteção contra TRUNCATE de tabelas não incluídas na lista de fatos auditáveis.
- Revisar política de alteração de metadados de cartelas, participantes, rodadas e salas.
- Testar runtime sem UPDATE/DELETE/DDL e auditor somente leitura.

## 7. Preservação e produção

A migration 016 não altera linhas existentes; apenas cria funções e gatilhos. Nenhuma migration foi aplicada ao Neon. Bancos legados permanecem preservados.

**Produção permanece BLOQUEADA até homologação formal.**
