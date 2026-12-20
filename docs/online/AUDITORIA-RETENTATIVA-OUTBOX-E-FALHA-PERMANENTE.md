# AUD-17 — Retentativa exponencial e falha permanente da Outbox

**Estado:** aprovado no CI. Run 50562888596 — SUCCESS; persistência 48/48, domínio 36/36 e API HTTP 7/7, total 91/91.  
**Escopo:** PostgreSQL 18 efêmero; não envolve Neon nem bancos legados.

## Lacuna encontrada

A Outbox reservava mensagens pendentes e permitia nova tentativa após falha, mas não tinha intervalo progressivo entre tentativas nem limite de tentativas. Uma integração persistentemente indisponível poderia gerar tentativas contínuas e sem fim.

## Implementação

- Migration `018_politica_retentativa_outbox.sql` adiciona `disponivel_em_utc` e `falha_permanente_em_utc`, com índice parcial para mensagens publicáveis.
- Reserva ignora mensagens ainda em espera e mensagens marcadas como falha permanente.
- Falha calcula espera exponencial: atraso-base multiplicado por potência de dois, limitado pelo teto configurado.
- Política padrão: 5 segundos de base, máximo de 1 hora e 10 tentativas.
- Ao atingir o limite, a mensagem é retirada da fila automática e permanece preservada para análise; não é apagada.
- O publicador antigo não pode confirmar uma mensagem já marcada como falha permanente.

## Teste automatizado

`OutboxAplicaRetentativaExponencialELimiteDeFalhasPermanentes` valida:
1. primeira falha com espera de 2 segundos;
2. segunda falha com espera de 4 segundos;
3. terceira falha atinge o limite configurado de três tentativas;
4. mensagem não é reservada antes dos prazos;
5. mensagem não volta à fila depois de marcada como falha permanente;
6. tentativas, último erro e estado terminal permanecem persistidos.

## Critérios de aceite

- [x] Migration 018 aplicada no PostgreSQL efêmero.
- [x] Teste de backoff e limite aprovado.
- [x] Testes anteriores de reserva, recuperação e concorrência aprovados.
- [x] Suíte integral aprovada no CI: 48 persistência + 36 domínio + 7 HTTP = 91/91.

## Limites e pendências

A política ainda não inclui painel operacional, endpoint de consulta/reativação, alertas, métricas de idade da fila, retentativa manual com trilha de auditoria ou integração com provedor externo. A reativação manual deve ser uma operação explícita, autorizada e auditável; não será implementada por alteração direta de dados.

**Migration 018 não aplicada ao Neon. Production: HOLD.**


## Registro de falha e correção — primeira execução CI

- Runs 50562702953 e 50562706101 falharam na suíte de persistência.
- Causa raiz: a coluna de disponibilidade foi criada com DEFAULT CURRENT_TIMESTAMP, enquanto os repositórios e testes podem fornecer um relógio lógico anterior ao instante de inserção no PostgreSQL. Mensagens recém-criadas ficavam indisponíveis por alguns milissegundos e a consulta de reserva, corretamente, não as selecionava.
- O mesmo atraso impediu o teste de 1.000 mensagens de reservá-las, deixando massa sintética pendente que contaminou a seleção dos testes seguintes.
- Correção: o padrão da coluna passa a ser `'-infinity'`, significando imediatamente disponível. Somente falhas registradas pelo método de retentativa movem `disponivel_em_utc` para o futuro. Isso elimina dependência de relógios entre aplicação e banco para a primeira entrega.
- A migration 018 continua aditiva e sem alteração de registros de negócio; no PostgreSQL efêmero, a migration é reaplicada do zero a cada execução.
- A nova execução integral do CI é obrigatória antes de considerar AUD-17 aprovada.
