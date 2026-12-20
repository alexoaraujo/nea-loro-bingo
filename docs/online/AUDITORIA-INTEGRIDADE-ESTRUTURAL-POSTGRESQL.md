# AUD-08 — Auditoria de integridade estrutural do PostgreSQL

**Projeto:** NEA Loto Bingo Online  
**Branch:** `platform/online-foundation`  
**Escopo:** migrations 001–014, constraints, índices, chaves estrangeiras, gatilhos, funções e integridade entre entidades.  
**Idioma:** português do Brasil.  
**Estado:** CORREÇÕES IMPLEMENTADAS; CI 254 e CI 255 aprovados; migration 015 e seus testes aguardando CI 258.

## 1. Objetivo e limites

Revisar as estruturas PostgreSQL do NEA Loto Bingo Online para identificar relações que eram verificadas somente pela aplicação e poderiam ser violadas por gravações diretas ou defeitos futuros. As correções são aditivas e incluem pré-validação para não esconder inconsistências preexistentes.

O trabalho foi executado no repositório e no PostgreSQL 18 efêmero do GitHub Actions. Nenhuma migration foi aplicada ao Neon. Nenhum dado do banco legado, do projeto Neon `sorteio` ou de `dbBingo` foi alterado.

## 2. Achados e correções

### AUD-08-01 — chave de idempotência e rodada

**Achado:** em `chaves_idempotencia`, a FK de `rodada_id` apontava para `rodadas` e a FK de `evento_id` apontava isoladamente para `bolas_sorteadas(id)`. A estrutura não impedia uma chave pertencente à rodada A de apontar para uma bola da rodada B.

**Correção:** migration `013_integridade_rodada_idempotencia_cartela.sql` adiciona a FK composta `(rodada_id, evento_id)` para `bolas_sorteadas(rodada_id, id)`.

**Preservação:** a migration verifica previamente se há relações cruzadas. Se encontrar alguma, aborta com erro explícito; não apaga, corrige nem reatribui registros automaticamente.

**Teste:** `ChaveDeIdempotenciaNaoPodeApontarParaBolaDeOutraRodada`, esperando SQLSTATE 23503.

### AUD-08-02 — revalidação de cartelas após movimentação de posição

**Achado:** o gatilho diferido de `cartela_numeros` validava a cartela de destino, mas não revalidava a cartela de origem quando `cartela_id` era alterado. Isso permitia tentar deixar a cartela de origem com menos de 15 números.

**Correção:** migration 013 substitui a função `validar_cartela_90_adiada` e recria os gatilhos para revalidar origem e destino em atualizações, além de cobrir inserção, exclusão e atualização de cartelas.

**Teste:** `MovimentacaoDePosicaoNaoPodeDeixarCartelaDeOrigemIncompleta`. A tentativa de transferência que deixa a origem incompleta deve falhar com SQLSTATE 23514; a transação é revertida pelo PostgreSQL.

### AUD-08-03 — proprietário da cartela em marcações, reivindicações e ganhadores

**Achado:** as FKs independentes verificavam se a cartela e o participante existiam na mesma rodada, mas não garantiam que o participante indicado fosse o proprietário daquela cartela.

**Correção:** migration `014_integridade_proprietario_cartela.sql` cria índice único composto em `cartelas(rodada_id, usuario_sub, id)` e FKs compostas em:
- `solicitacoes_marcacao_manual`;
- `reivindicacoes_ganhador`;
- `ganhadores`.

A migration executa pré-validação. Se houver registros associados a proprietário divergente, aborta sem alterar os dados.

**Testes:** `MarcacaoEReivindicacaoNaoPodemUsarCartelaDeOutroJogador` verifica as tabelas de marcação e reivindicação com SQLSTATE 23503. Um teste complementar foi incluído para verificar a tabela `ganhadores`; a execução está no CI 255 e ainda não deve ser considerada aprovada.

### AUD-08-04 — estados e ordenação das etapas

**Achado:** os campos de estado em `eventos_rodada` eram texto sem CHECK que limitasse os valores ao conjunto oficial; o código da etapa e sua ordem também eram validados separadamente.

**Correção:** migration 014 adiciona CHECKs para estados anterior/novo e para a correspondência:
- `UMA_LINHA` = ordem 1;
- `DUAS_LINHAS` = ordem 2;
- `CARTELA_CHEIA` = ordem 3.

A migration é aditiva e abortará caso dados existentes não atendam aos novos invariantes.

## 3. Arquivos alterados

- `apps/servidor/NeaLotoBingo.Persistencia.PostgreSQL/Migrations/013_integridade_rodada_idempotencia_cartela.sql`
- `apps/servidor/NeaLotoBingo.Persistencia.PostgreSQL/Migrations/014_integridade_proprietario_cartela.sql`
- `apps/servidor/NeaLotoBingo.Persistencia.Testes/RepositorioSorteioPostgreSQLTests.cs`

## 4. Evidências de CI

### Run 249 — migration 013
- ID: `50557142934`
- Commit: `0661b26680494130fde84ff552c965d119ddc216`
- Resultado: SUCCESS.
- Persistência: 35/35; domínio: 36/36; API: 7/7.
- Total: 78/78.

### Run 250 — regressões da migration 013
- ID: `50557166198`
- Commit: `15f38882e718e749ce21db8e845dcc13abe182e3`
- Resultado: SUCCESS.
- Persistência: 37/37; domínio: 36/36; API: 7/7.
- Total: 80/80.

### Run 251 — falha de teste identificada e corrigida
- ID: `50557175958`
- Commit: `d90cef56c45db8ca177f36330dde262defbd6dce`
- Resultado: FAILURE.
- Causa: o teste tentou chamar `RollbackAsync` depois de o PostgreSQL já ter encerrado a transação ao rejeitar o COMMIT por constraint diferida.
- Correção: removida a chamada redundante. O teste verifica a reversão automática e consulta os dados após o COMMIT rejeitado.

### Run 254 — migrations 013 e 014
- ID: `50557299146`
- Commit: `f36ee247b51a7d98a1de6f38d5c56127162d23df`
- Resultado: SUCCESS.
- Persistência: 38/38; domínio: 36/36; API: 7/7.
- Total: **81/81**.
- Compilações observadas: zero avisos e zero erros.
- Teste do proprietário da cartela em marcações e reivindicações aprovado.

### Run 255 — teste complementar de proprietário do ganhador
- ID: `50557438188`
- Commit: `bcb9ab59f10bf5f1fe3999a72bc377c6ab43d077`
- Resultado: SUCCESS.
- Persistência: 38/38; domínio: 36/36; API: 7/7 — total 81/81.
- O teste confirmou SQLSTATE 23503 ao tentar registrar ganhador cuja cartela pertence a outro jogador.

### AUD-08-05 — correspondência exata entre bola, número e sequência
**Achado:** as FKs anteriores asseguravam a rodada e a identidade da bola, mas não impediam que marcação aceita, ganhador ou etapa encerrada registrassem número/sequência diferentes dos valores persistidos na bola.

**Correção:** migration `015_integridade_bola_sequencia_resultado.sql` cria índices únicos compostos e FKs para:
- marcação manual aceita: rodada, bola, número e sequência;
- ganhador: rodada, bola e sequência;
- etapa encerrada: rodada, bola e sequência.

A pré-validação bloqueia dados divergentes sem os modificar. Campos nulos em marcações rejeitadas e etapas abertas continuam permitidos pelas regras de nulidade das FKs compostas.

**Teste:** `RegistrosDeApuracaoExigemNumeroESequenciaExatosDaBola` tenta gravar marcação, fechamento de etapa e ganhador com número ou sequência divergentes. A expectativa é SQLSTATE 23503 para cada operação. O teste aguarda o CI 258.

## 5. Decisões de preservação

1. Migrations 013 e 014 são aditivas.
2. Nenhuma linha é apagada ou atualizada automaticamente para satisfazer constraints.
3. Inconsistências preexistentes provocam interrupção explícita da migration, exigindo auditoria e correção controlada.
4. O runner de testes usa PostgreSQL 18 efêmero.
5. O banco Neon dedicado permanece sem migrations aplicadas.
6. Bancos legados permanecem fora do escopo de escrita.

## 6. Pendências

- Confirmar o CI 255 e o teste da FK composta em `ganhadores`.
- Revisar constraints restantes de sequências e relações entre eventos e bolas.
- Fazer inventário sistemático de índices e consultas com `EXPLAIN (ANALYZE, BUFFERS)` em ambiente descartável.
- Preparar testes específicos de privilégios mínimos para migrator, runtime e leitor de auditoria.
- Criar papéis e grants no Neon somente após aprovação e plano de homologação.
- Homologar backup e restauração antes de qualquer aplicação de migration no Neon.

## 7. Critério de aceite da AUD-08

A auditoria estrutural só será considerada encerrada após:
- todos os testes de regressão aprovados;
- ausência de inconsistências preexistentes nas verificações de pré-migração;
- revisão de constraints, índices e relacionamentos;
- documentação e índice atualizados;
- confirmação de que nenhum banco legado ou Neon foi alterado.

**Produção permanece BLOQUEADA até homologação formal.**
