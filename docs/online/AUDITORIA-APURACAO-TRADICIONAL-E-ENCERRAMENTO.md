# AUD-03 — Auditoria da apuração tradicional e encerramento da rodada

Data: 19/12/2026  
Projeto: NEA Loto Bingo Online  
Branch: `platform/online-foundation`  
Estado: **REVISÃO DE CÓDIGO REALIZADA; CORREÇÃO EM VALIDAÇÃO NO CI**

## 1. Escopo

Auditoria estática do catálogo de padrões, apuração no domínio, persistência PostgreSQL, eventos e encerramento automático. O documento diferencia a regra de produto aprovada da equivalência histórica ainda não comprovada.

## 2. Regra de produto implementada

O produto adotou apuração tradicional com três etapas:
1. Uma linha — qualquer uma das três linhas de cinco posições.
2. Duas linhas — qualquer combinação de duas das três linhas.
3. Cartela cheia — as quinze posições marcadas.

A estrutura 3×5 é a projeção compacta da mesma cartela 3×9. As máscaras são identificadores novos do NEA; não reutilizam códigos legados ambíguos.

## 3. Limite da engenharia reversa

O legado confirma:
- 15 posições e três grupos de cinco no controle `ctrlCartela15`;
- realce visual de quatro/cinco posições, sem prova de vitória;
- divergência de rótulos para códigos 10/11: Quina/Loto no catálogo VB6 e Linha/Bingo em uma página ASP;
- contrato de chamada `sp_SORTEIO`, mas corpo T-SQL não recuperado.

Portanto, a apuração tradicional do NEA é uma regra aprovada de produto e não uma equivalência certificada com o procedimento legado.

## 4. Implementação encontrada

- `CatalogoPadroesTradicionais.cs`: máscaras de uma linha, duas linhas e cartela cheia.
- `AvaliadorPremiacaoTradicional.cs`: avalia padrões a partir dos números oficiais sorteados.
- `ApuradorTradicional.cs`: retorna todos os ganhadores do mesmo corte; não escolhe um único ganhador.
- `ApuradorTradicionalPostgreSQL.cs`: apura dentro da transação que grava a bola, registra ganhadores, encerra etapas e cria eventos/outbox.
- `RepositorioApuracaoPostgreSQL.cs`: consulta resumo das etapas e ganhadores.
- Migration `007_apuracao_tradicional.sql`: tabelas de etapas e ganhadores, chaves estrangeiras, unicidade e índices.

## 5. Invariantes de apuração

- A apuração ocorre no servidor.
- Somente bolas persistidas da rodada participam do cálculo.
- Cartelas canceladas ou de participantes revogados não concorrem.
- Uma cartela não pode ser registrada duas vezes como ganhadora da mesma etapa.
- Todos os ganhadores válidos no mesmo corte são persistidos.
- O vínculo do ganhador inclui rodada, etapa, cartela, jogador, bola e sequência.
- Resultado, encerramento de etapa e mensagem de publicação são coordenados na transação.
- O navegador não cria nem confirma o resultado oficial.
- Uma etapa encerrada não volta a ser aberta pelo fluxo normal.

## 6. Falha de consistência identificada

O encerramento por cartela cheia já fechava a rodada e registrava o ganhador. Entretanto, no encerramento por 90 bolas sem cartela cheia, as etapas que permaneciam abertas não eram fechadas.

Isso deixava o estado da rodada como `CONCLUIDA`, mas podia manter etapas de premiação como `ABERTA`, especialmente quando não existiam cartelas elegíveis. O estado era contraditório para consultas e painéis.

## 7. Correção aplicada

Arquivo alterado:
`apps/servidor/NeaLotoBingo.Persistencia.PostgreSQL/RepositorioSorteioPostgreSQL.cs`

Quando o motivo de conclusão é `LIMITE_90_BOLAS_SEM_GANHADOR`, o repositório agora:
1. consulta a última bola persistida da rodada;
2. exige que exista uma bola persistida;
3. fecha todas as etapas ainda abertas;
4. grava a referência da última bola, a sequência e o instante de encerramento;
5. continua a conclusão da rodada e a gravação do evento/outbox na mesma transação.

Não cria ganhadores, não credita prêmio e não altera o encerramento por cartela cheia.

## 8. Teste de regressão adicionado

No cenário `NoventaBolasSemCartelaCheiaConcluemRodadaSemGanhador`, foi acrescentada a verificação de que:
- existem três etapas de premiação;
- todas estão `ENCERRADA`;
- todas referenciam a bola de sequência 90;
- todas possuem instante de encerramento;
- não existe ganhador;
- a rodada está `CONCLUIDA`;
- a 91ª bola é rejeitada.

**Estado:** código e teste enviados à branch. A aprovação depende do CI da execução correspondente; não declarar PASS antes de inspecionar o resultado.

## 9. Riscos e pendências remanescentes

- Homologar formalmente que as três linhas da projeção 3×5 representam as linhas premiáveis do produto.
- Definir política de rateio/benefício simbólico para múltiplos ganhadores, caso exista prêmio simbólico no MVP.
- Confirmar comportamento de reivindicação e contestação sem permitir que o jogador crie ganhador.
- Validar encerramento após cancelamento administrativo e retomada autorizada.
- Testar concorrência entre sorteio, pausa e cancelamento.
- Verificar o painel do jogador e público quando uma etapa termina sem ganhador.
- Testar replay e entrega duplicada da Outbox.
- Preservar a distinção entre resultado do jogo e eventual concessão de prêmio simbólico.

## 10. Produção e dados

- Nenhuma migration aplicada ao Neon.
- Nenhuma conexão ao SQL Server legado, ao Neon `sorteio` ou ao clone `dbbingo`.
- Nenhum dado financeiro legado transportado.
- Nenhum deploy ou integração em `main`.
- **PRODUCTION: HOLD.**

## 11. Resultado

A apuração tradicional já existe e está separada da interface. A auditoria identificou uma inconsistência no encerramento sem ganhador após 90 bolas e adicionou uma correção transacional com teste de regressão. A correção permanece em validação até o CI correspondente concluir com sucesso.


## 12. Resultado do CI da correção de encerramento

- Run **243**, ID **50554897446**, commit `48b93790fe833de63271b0372e8ef0a2bc1d026b`: **SUCCESS**.
- Run **244**, ID **50554905835**, commit `cce0473314e03877d91e53cf965a605867bf2ef4`: **SUCCESS**.
- Run 244: PostgreSQL **33/33**, domínio **36/36**, API HTTP **7/7** — total **76/76**.
- O cenário de 90 bolas sem cartela cheia agora confirma as três etapas encerradas, todas vinculadas à bola 90, sem ganhadores.
- O teste também mantém a verificação de rodada concluída, ausência de ganhadores e rejeição da 91ª bola.

A correção passou na suíte de integração com PostgreSQL 18 efêmero. Não houve acesso ao Neon e nenhuma migration foi aplicada.

## 13. Ajuste de apresentação no painel do jogador e no painel público

Foi criada a função compartilhada `apps/web/src/utilitarios/etapa.ts`, que diferencia:
- etapa concluída com ganhador;
- etapa encerrada sem ganhador;
- etapa em andamento;
- rodada cancelada.

O painel do jogador e o painel público deixam de exibir “Aguardando ganhador” quando a etapa já terminou sem vencedor. A função possui cinco testes unitários. O CI web da alteração ainda precisa concluir para confirmar compilação e testes.
