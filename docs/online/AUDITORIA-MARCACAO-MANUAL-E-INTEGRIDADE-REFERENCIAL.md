# AUD-07 — Auditoria da marcação manual e integridade referencial

Data: 19/12/2026  
Projeto: NEA Loto Bingo Online  
Branch: `platform/online-foundation`  
Estado: **CORREÇÃO DE ESQUEMA E TESTE DE INTEGRAÇÃO ADICIONADOS; CI PENDENTE**

## 1. Regra funcional

A marcação oficial continua automática e é derivada das bolas persistidas. A marcação manual é apenas uma solicitação auditável do próprio jogador para que o servidor verifique uma posição. Ela não altera a cartela nem cria bola sorteada.

O servidor aceita uma solicitação somente quando:
- a cartela pertence ao jogador autenticado;
- a participação do jogador na rodada está ativa;
- o número pertence à cartela;
- o mesmo número já foi sorteado naquela rodada.

Solicitações inválidas são registradas com motivo; usuário sem propriedade/participação recebe acesso negado.

## 2. Auditoria do código

Arquivos:
- `RepositorioMarcacoesManuaisPostgreSQL.cs`
- `RotasMarcacoesManuais.cs`
- `009_marcacao_manual_auditavel.sql`

O endpoint exige política `Jogador` e obtém o jogador pelo claim `sub`. O repositório bloqueia a rodada, verifica idempotência, propriedade, participação e existência da bola sorteada. A consulta de auditoria exige política `Auditor`.

## 3. Falha de integridade encontrada

A migration 009 possuía uma chave estrangeira de `bola_id` para `bolas_sorteadas(id)`, mas não garantia no banco que a bola pertencesse à mesma rodada indicada por `rodada_id`.

O código da aplicação já consultava a bola pela rodada correta, mas a integridade referencial precisava ser imposta também pelo PostgreSQL, para proteger contra escrita direta ou erro futuro de repositório.

## 4. Correção aditiva

Nova migration:
`apps/servidor/NeaLotoBingo.Persistencia.PostgreSQL/Migrations/012_integridade_marcacao_manual.sql`

A migration:
1. remove a FK simples anterior;
2. cria FK composta `(rodada_id, bola_id)`;
3. referencia a chave única `(rodada_id, id)` de `bolas_sorteadas`;
4. preserva o comportamento de `bola_id = NULL` para solicitações rejeitadas.

Não altera registros nem a regra funcional. É aditiva e deve ser testada em PostgreSQL 18 descartável antes de qualquer aplicação no Neon.

## 5. Teste de regressão

Novo teste:
`MarcacaoManualRejeitaReferenciaDeBolaDeOutraRodada`

O teste cria uma cartela numa rodada e persiste uma bola de mesmo número em outra rodada. Tenta inserir diretamente uma solicitação marcada como aceita, usando a bola externa. A constraint deve rejeitar com SQLSTATE `23503`.

O runner de integração aplica migrations em ordem alfabética e copia `*.sql` para a saída de teste; a migration 012 entra automaticamente no ambiente descartável.

## 6. Pendências

- Confirmar CI do servidor após a migration 012 e o teste.
- Validar a migration em uma base Neon temporária, sem usar o banco principal.
- Rever política de limite de frequência para solicitações manuais.
- Confirmar UX e acessibilidade da solicitação de marcação.
- Manter a regra de que a marcação oficial é automática e autoritativa no servidor.

## 7. Produção

- Migration 012 não foi aplicada ao Neon.
- Nenhuma conexão ao SQL Server legado, Neon `sorteio` ou clone `dbBingo`.
- Nenhuma integração em `main`.
- **PRODUCTION: HOLD.**

## 8. Resultado

A aplicação já validava a rodada no caminho normal; a nova FK composta fecha a lacuna de integridade no banco. O teste de integração verifica a tentativa de associação cruzada. A correção aguarda CI.


## 9. Falha inicial do CI e correção

As execuções 246 e 247 falharam porque o runner reaplica os arquivos SQL em uma base PostgreSQL compartilhada pelos casos de teste. A migration 012 removia a FK antiga, mas tentava criar novamente `fk_marcacao_manual_bola_rodada` sem removê-la quando já existia.

Causa raiz: idempotência incompleta da migration, não erro na chave estrangeira composta nem no teste de referência cruzada.

Correção aplicada:
- a migration 012 agora remove tanto `fk_marcacao_manual_bola` quanto `fk_marcacao_manual_bola_rodada` antes de criar a FK composta;
- a operação pode ser repetida sem colisão de nome.

Execução 248, commit `399f3004067a7ad3eaa0e5097f8e34726adb26d3`: **QUEUED** nesta atualização. A aprovação depende de confirmar todas as suítes e o teste SQLSTATE 23503.


## 10. Resultado final do CI — migration 012

Run **248**, ID **50555526123**, commit `399f3004067a7ad3eaa0e5097f8e34726adb26d3`: **SUCCESS**.
- PostgreSQL: **35/35**.
- Domínio: **36/36**.
- API HTTP: **7/7**.
- Total: **78/78**.

O teste `MarcacaoManualRejeitaReferenciaDeBolaDeOutraRodada` passou: a constraint composta rejeitou a associação cruzada com SQLSTATE 23503. A migration foi reaplicada pelo runner sem colisão de constraint após a correção de idempotência.

Execução em PostgreSQL 18 efêmero. **Nenhuma migration foi aplicada ao Neon.**
