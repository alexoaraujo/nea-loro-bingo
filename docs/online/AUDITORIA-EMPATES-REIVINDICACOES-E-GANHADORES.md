# AUD-04 — Auditoria de empates, reivindicações e validação de ganhadores

Data: 19/12/2026  
Projeto: NEA Loto Bingo Online  
Branch: `platform/online-foundation`  
Estado: **IMPLEMENTAÇÃO EXISTENTE; REFORÇO DE TESTE DE PARTICIPANTE REVOGADO EM VALIDAÇÃO**

## 1. Objetivo

Verificar que o servidor é a única autoridade de apuração, que empates são preservados e que a reivindicação do jogador não cria nem altera ganhadores.

## 2. Empates

A implementação:
- calcula os padrões sobre as bolas oficiais persistidas;
- identifica todos os cartões que atingem o mesmo padrão no mesmo corte;
- grava todos os ganhadores na mesma transação da bola;
- usa restrição única por rodada/etapa/cartela para impedir duplicação;
- publica evento de conclusão da etapa por Outbox;
- não escolhe arbitrariamente um único vencedor.

Teste de integração existente:
`ApuracaoPersisteTodosOsGanhadoresSimultaneosNaMesmaBola`.

O teste cria dois jogadores com cartelas de mesmo conteúdo e verifica dois ganhadores de UMA_LINHA na mesma sequência, além do fechamento da etapa e da ordem temporal da Outbox.

## 3. Reivindicação do jogador

Endpoint:
`POST /api/v1/rodadas/{rodadaId}/cartelas/{cartelaId}/reivindicacoes`

Proteções identificadas:
- exige autenticação e política `Jogador`;
- usa o claim `sub` do token, não um identificador enviado pelo cliente;
- verifica se a cartela pertence ao jogador e está ativa;
- verifica se a participação não foi revogada;
- só confirma se já existe registro correspondente em `ganhadores`;
- não insere nem atualiza a tabela `ganhadores`;
- registra resultado `CONFIRMADA` ou `REJEITADA` com motivo e chave de idempotência.

A idempotência está limitada a rodada, jogador e chave. O teste existente confirma que uma repetição com a mesma chave devolve o primeiro resultado, sem criar outro registro.

## 4. Auditoria

A migration `010_reivindicacoes_ganhador.sql` cria tabela de histórico com:
- rodada;
- cartela;
- jogador;
- etapa;
- resultado;
- motivo;
- sequência da bola;
- chave de idempotência;
- instante de criação.

O endpoint de leitura de reivindicações está protegido pela política `Auditor`. A resposta não expõe a chave de idempotência.

## 5. Testes existentes

- `ApuracaoPersisteTodosOsGanhadoresSimultaneosNaMesmaBola`: empate simultâneo.
- `ReivindicacaoManualConfirmaSomenteGanhadorJaValidadoPeloMotor`: confirma ganhador já apurado, rejeita etapa ainda aberta, verifica propriedade e trilha de auditoria.
- `ParticipanteRevogadoNaoConsultaCartelaNemRecebePremiacao`: impede participação revogada na consulta e apuração.

## 6. Reforço de segurança adicionado

Foi adicionado o teste `ParticipanteRevogadoNaoPodeReivindicarPremiacao`, que:
1. cria jogador e cartela;
2. revoga a participação;
3. tenta reivindicar a etapa;
4. exige `UnauthorizedAccessException`;
5. verifica que nenhuma reivindicação foi gravada.

**Estado:** commit enviado à branch; aguardar o workflow PostgreSQL para declarar aprovado.

## 7. Limites e pendências

- A reivindicação é uma solicitação de conferência, não uma declaração de vitória.
- Não há rateio financeiro nem crédito monetário neste módulo.
- A política de eventual benefício simbólico precisa ser formalizada antes de habilitar premiação.
- Confirmar limites de frequência para evitar spam de reivindicações.
- Testar reivindicação concorrente com revogação e cancelamento da rodada.
- Homologar mensagens e estados em todos os clientes.
- Manter leitura de auditoria restrita ao perfil Auditor.

## 8. Produção

- Nenhuma migration aplicada ao Neon.
- Nenhum dado financeiro legado utilizado.
- Nenhuma promoção para `main`.
- **PRODUCTION: HOLD.**

## 9. Resultado

Empates simultâneos e reivindicação baseada em ganhador previamente validado já estão implementados e possuem testes de integração. Foi acrescentado reforço de teste para participante revogado; sua aprovação depende da execução de CI correspondente. A equivalência histórica e qualquer política de prêmio permanecem separadas da lógica técnica de validação.


## 10. Resultado do CI — teste de participação revogada

Run **245**, ID **50555162344**, commit `d239ed8c3bae66e207fafc267c865a38df205cc4`: **SUCCESS**.
- PostgreSQL: **34/34**.
- Domínio: **36/36**.
- API HTTP: **7/7**.
- Total: **77/77**.

O teste adicional confirmou que participante revogado recebe rejeição de autorização ao reivindicar e não deixa registro de reivindicação. Execução feita em PostgreSQL 18 efêmero; nenhuma migration aplicada ao Neon.
