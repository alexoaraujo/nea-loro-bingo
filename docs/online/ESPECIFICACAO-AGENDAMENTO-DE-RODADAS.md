# Especificação técnica — agendamento de rodadas

**Projeto:** NEA Loto Bingo Online  
**Estado:** requisito funcional aprovado; implementação do agendador pendente  
**Idioma:** português do Brasil  
**Produção:** HOLD

## 1. Requisito confirmado

O usuário confirmou que o agendamento de rodadas deve estar habilitado. O mínimo de participantes continua sendo dois jogadores distintos e ativos por rodada.

## 2. Comportamento operacional adotado

Para evitar que o relógio inicie um sorteio sem participantes ou sem supervisão operacional, o horário agendado representa a **abertura programada da rodada para entrada/participação**, e não a publicação automática da primeira bola.

Fluxo proposto:

1. Administrador/operador cria a rodada e define data e hora previstas.
2. A data/hora é recebida com fuso explícito e normalizada para UTC.
3. O agendamento fica persistido e auditável, associado à rodada.
4. Ao atingir o horário, um trabalhador de segundo plano processa o agendamento de forma idempotente e abre a rodada, se ela ainda estiver em estado compatível.
5. A abertura não inicia o sorteio nem publica bolas.
6. O operador inicia o sorteio por ação explícita.
7. A transição para `SORTEANDO` continua bloqueada enquanto houver menos de dois jogadores distintos e ativos.
8. Se a rodada tiver sido cancelada ou alterada para estado incompatível antes do horário, o agendamento não a reabre; registra-se o resultado de cancelamento/obsolescência.
9. Atraso ou reinício do servidor não perde o agendamento: o trabalhador busca também agendamentos vencidos ainda não processados.

## 3. Regras de integridade

- Um agendamento ativo por rodada; alterações geram evento auditável.
- A execução deve ser idempotente, inclusive com múltiplas instâncias do servidor.
- A reserva/claim do agendamento deve usar transação e bloqueio PostgreSQL, sem depender apenas de memória.
- A execução deve verificar o estado atual da rodada dentro da mesma transação.
- O agendador nunca deve contornar a máquina de estados.
- O agendador nunca deve contornar o mínimo de dois jogadores na transição para `SORTEANDO`.
- Datas persistidas em `TIMESTAMPTZ`, apresentadas na interface no fuso do usuário.
- O relógio do servidor deve ser UTC; horário local nunca deve ser armazenado sem offset/fuso.
- Cancelamento e reagendamento devem preservar histórico; não apagar registros auditáveis.
- A falha de uma rodada não pode interromper o processamento de outros agendamentos.

## 4. Estados técnicos sugeridos

- `AGENDADO`: aguardando o horário.
- `PROCESSANDO`: reservado por trabalhador com lease.
- `EXECUTADO`: rodada aberta pelo trabalhador.
- `CANCELADO`: cancelamento explícito.
- `OBSOLETO`: rodada já não aceita abertura programada.
- `FALHA_REPROCESSAVEL`: falha transitória; elegível para nova tentativa.

Os estados definitivos, política de lease, backoff e retenção serão materializados na migration e nos testes de integração.

## 5. Contratos de API previstos

- Criar agendamento para uma rodada.
- Consultar agendamento de uma rodada.
- Listar agendamentos por período e estado, com paginação.
- Reagendar antes da execução.
- Cancelar antes da execução.
- Consultar histórico de tentativas e resultado.
- Operações de escrita restritas a administrador/operador; jogador consulta apenas dados públicos permitidos.

## 6. Critérios obrigatórios de aceite

1. Criar agendamento futuro com offset válido.
2. Rejeitar data inválida, identificador inexistente e estado incompatível.
3. Processar agendamento vencido uma única vez.
4. Duas instâncias concorrentes não podem abrir a mesma rodada duas vezes.
5. Reinício do processo recupera agendamentos vencidos.
6. Cancelamento e reagendamento concorrentes com o trabalhador são serializados.
7. Rodada cancelada não pode ser reaberta.
8. Abertura agendada não sorteia bola automaticamente.
9. O início posterior do sorteio exige dois jogadores distintos e ativos.
10. Auditoria registra ator, datas, tentativas e resultado.
11. Testes usam PostgreSQL descartável; nenhum teste escreve no Neon persistente.
12. Falha crítica impede avanço e mantém Production HOLD.

## 7. Limites

O agendamento não define recorrência, calendário semanal, tolerância de atraso, aviso/notificação ao jogador ou início automático do sorteio. Esses itens não devem ser presumidos nem implementados sem decisão específica. O primeiro escopo será agendamento pontual, com reagendamento e cancelamento auditáveis.

## 8. Sequência de implementação

1. Migration aditiva para agendamentos e histórico/lease.
2. Repositório PostgreSQL com transações, bloqueios e idempotência.
3. Serviço de aplicação e trabalhador hospedado.
4. Rotas REST e autorização.
5. Interface de operador e consulta pública limitada.
6. Testes de concorrência, reinício, recuperação e estados.
7. Atualização da matriz de rastreabilidade e homologação isolada.

**Nenhuma migration foi aplicada ao Neon persistente.**
