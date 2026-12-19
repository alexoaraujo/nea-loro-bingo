# AUD-05 — Auditoria do ciclo de vida, transições e concorrência da rodada

Data: 19/12/2026  
Projeto: NEA Loto Bingo Online  
Branch: `platform/online-foundation`  
Estado: **MÁQUINA DE ESTADOS E PERSISTÊNCIA IMPLEMENTADAS; HOMOLOGAÇÃO DE FLUXOS COMPLETOS PENDENTE**

## 1. Estados identificados

- `RASCUNHO`
- `PRONTA`
- `ABERTA`
- `PAUSADA`
- `SORTEANDO`
- `FINALIZANDO`
- `CONCLUIDA`
- `CANCELADA`

## 2. Transições permitidas no domínio

| Estado atual | Próximos estados permitidos |
|---|---|
| RASCUNHO | PRONTA |
| PRONTA | ABERTA, CANCELADA |
| ABERTA | PAUSADA, SORTEANDO, CANCELADA |
| PAUSADA | ABERTA, CANCELADA |
| SORTEANDO | PAUSADA, FINALIZANDO, CANCELADA |
| FINALIZANDO | CONCLUIDA |
| CONCLUIDA | Nenhum |
| CANCELADA | Nenhum |

A máquina rejeita saltos de etapa, transição para o mesmo estado e reabertura de estados terminais. O cancelamento exige confirmação explícita.

## 3. Persistência e concorrência

`RepositorioRodadaPostgreSQL.TransicionarAsync`:
- bloqueia a linha da rodada com `SELECT ... FOR UPDATE`;
- lê o estado persistido;
- valida a transição na máquina de estados;
- atualiza o estado;
- calcula a próxima sequência de evento;
- grava evento de auditoria e Outbox na mesma transação.

`RepositorioSorteioPostgreSQL.PersistirProximaBolaAsync` também bloqueia a linha da rodada. Isso serializa sorteios concorrentes e transições concorrentes sobre a mesma rodada.

`RepositorioCartelasPostgreSQL.DistribuirAsync` bloqueia a rodada e só permite distribuição em `RASCUNHO` ou `PRONTA`. Após a abertura, novas cartelas não podem ser distribuídas.

## 4. Cancelamento e confirmação

A rota de transição exige a política `Operador` (administrador ou operador). A tela do operador pede confirmação explícita antes de enviar `CancelamentoAutorizado=true`. A política de autorização é aplicada no servidor; o indicador enviado pelo cliente é somente confirmação da intenção, não substitui autenticação nem autorização.

O cancelamento continua sendo permitido a administrador e operador no contrato atual. Se o produto decidir que somente administrador pode cancelar, será necessária política separada e teste 403 para operador.

## 5. Conclusão automática

O sorteio conclui a rodada na mesma transação que persiste a bola e a apuração:
- cartela cheia validada: conclusão com motivo `CARTELA_CHEIA`;
- 90 bolas sem cartela cheia: conclusão com motivo `LIMITE_90_BOLAS_SEM_GANHADOR`, encerrando também etapas ainda abertas;
- depois de concluída, nova bola é rejeitada.

A conclusão grava eventos `RODADA_FINALIZANDO` e `RODADA_CONCLUIDA` e a mensagem Outbox antes do commit.

## 6. Testes encontrados

`MaquinaEstadosRodadaTests.cs` cobre:
- transições previstas;
- rejeição de salto de estado;
- exigência de confirmação de cancelamento;
- estados terminais;
- identificador e motivo obrigatórios.

Os testes de integração PostgreSQL cobrem:
- distribuição somente antes da abertura;
- rejeição de distribuição após abertura;
- concorrência de operações da rodada;
- conclusão por cartela cheia;
- conclusão após 90 bolas sem ganhador;
- rejeição da 91ª bola.

## 7. Pendências de homologação

- Executar E2E com duas sessões de operador tentando pausar/sortear simultaneamente.
- Testar cancelamento concorrente com sorteio em andamento.
- Testar reconexão de operador após commit e replay dos eventos.
- Validar confirmação de cancelamento com teclado e leitor de tela.
- Formalizar se operador pode cancelar ou se a ação deve ser exclusiva do administrador.
- Validar a retomada de rodada pausada sem repetir bola ou evento.
- Confirmar que o painel do jogador recebe e exibe todos os estados, inclusive CANCELADA.

## 8. Produção

- Nenhuma migration aplicada ao Neon.
- Nenhuma integração em `main`.
- Nenhum deploy.
- **PRODUCTION: HOLD.**

## 9. Resultado

A máquina de estados, bloqueio transacional e Outbox estão implementados e cobertos por testes unitários e de integração. A homologação concorrente com múltiplas sessões e dispositivos permanece pendente. A permissão atual de cancelamento inclui administrador e operador e precisa ser confirmada como regra de produto antes da produção.
