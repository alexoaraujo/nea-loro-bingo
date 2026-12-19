# Fase 01 — processos de negócio e máquina de estados proposta

Projeto: NEA Loto Bingo Online
Data: 2026-12-19
Estado: **PROPOSTA PARA VALIDAÇÃO FUNCIONAL**
Production: **HOLD**

## 1. Princípio

Este documento separa o que foi observado nos sistemas legados, o que está sendo proposto para o novo produto e o que depende de aprovação de regra.

A ordem de fluxo do legado não é tratada como chamada integralmente confirmada. O novo sistema adotará uma máquina de estados explícita e transações server-side.

## 2. Fluxo macro do produto

```mermaid
flowchart TD
  A[Administrador configura modalidade] --> B[Operador cria sala e sessão]
  B --> C[Cria rodada com versão de regras]
  C --> D[Distribui cartelas]
  D --> E[Confirma participantes e cartelas]
  E --> F[Abre rodada]
  F --> G[Motor gera próximo número]
  G --> H[Persiste evento e auditoria]
  H --> I[Commit confirmado]
  I --> J[Outbox publica evento SignalR]
  J --> K[Clientes atualizam painel e cartelas]
  K --> L{Há reivindicação ou padrão atingido?}
  L -- Não --> G
  L -- Sim --> M[Validador server-side]
  M --> N{Vitória válida?}
  N -- Não --> O[Registra rejeição e continua]
  O --> G
  N -- Sim --> P[Registra ganhador(es)]
  P --> Q[Aplica regra de encerramento]
  Q --> R[Finaliza rodada e registra resultado]
```

Este fluxo é uma proposta. A política de reivindicação, detecção automática, múltiplos padrões e encerramento precisa ser aprovada por modalidade.

## 3. Fluxo administrativo

1. Administrador cadastra modalidade/versionamento.
2. Configura faixa de números, template de cartela, padrões vencedores, limite e política de encerramento.
3. Configura papéis e permissões.
4. Cria sala e agenda/sessão.
5. Operador recebe somente as permissões atribuídas.
6. Todas as mudanças administrativas geram evento de auditoria com ator, data UTC, origem, correlação e motivo.

Não permitir alterar a versão de regras de uma rodada já aberta. Uma correção exige cancelamento formal e nova rodada, preservando histórico.

## 4. Fluxo de cartelas

1. Jogador autenticado entra na sala.
2. O sistema verifica elegibilidade e limite da modalidade.
3. O serviço de cartelas gera ou atribui cartela a partir do template versionado.
4. O servidor valida faixa, posições, cardinalidade, restrições e unicidade.
5. A cartela é persistida e vinculada a jogador/rodada.
6. O cliente recebe a cartela por API/SignalR.
7. Após abertura da rodada, cartela e números ficam imutáveis, salvo correção administrativa auditada e política formal.

**Evidência legada:** a TypeLib de `ctrlCartela15.ocx` declara método `NumerosCartela` que recebe SAFEARRAY(BSTR) unidimensional com 15 posições, uma máscara Integer e texto opcional. A máscara é processada em três grupos de cinco; a reconstrução visual representa três fileiras de cinco. Isso não especifica faixas, distribuição, geração ou padrão vencedor. A equivalência dinâmica da geometria ainda não foi certificada. A tela legada `frmSorteioRandomico` usa esse ActiveX como área de cartela.

**Pendente:** confirmar se o novo produto terá cartela 15 números, qual layout, se há células livres, faixas por posição, limites por jogador e duplicidade permitida entre cartelas distintas.

## 5. Fluxo de sorteio autoritativo

1. Operador envia comando `DrawNext` com ID da rodada e idempotency key.
2. API autentica e verifica papel, sala, estado e versão de regras.
3. Application Service adquire lock/serialização por rodada.
4. Engine obtém conjunto elegível a partir da configuração versionada e dos números já persistidos.
5. CSPRNG seleciona um elemento sem reposição.
6. Uma transação grava evento, número, ordinal, ator/solicitante, hash anterior/hash atual, mensagem outbox, idempotency key e resposta.
7. Commit.
8. Dispatcher publica evento confirmado pelo SignalR.
9. Clientes avançam cursor e atualizam visualização.
10. Se operador/client desconectar após commit, o retry com a mesma chave retorna o evento original; a recuperação por cursor repõe mensagens perdidas.

Não publicar número antes do commit. Se a transação falhar, nenhum evento se torna público. Se a publicação falhar após commit, a outbox será reprocessada sem gerar outro número.

## 6. Máquina de estados proposta

```mermaid
stateDiagram-v2
  [*] --> Draft
  Draft --> Configured
  Configured --> Ready
  Ready --> Open
  Open --> Paused
  Paused --> Open
  Open --> Suspended
  Suspended --> Open
  Open --> Validating
  Validating --> Open: reivindicação inválida
  Validating --> Completed: vitória/critério de fim
  Open --> Completed: limite atingido conforme regra
  Draft --> Cancelled
  Configured --> Cancelled
  Ready --> Cancelled
  Open --> Cancelled: somente política autorizada
  Paused --> Cancelled
  Suspended --> Cancelled
  Completed --> [*]
  Cancelled --> [*]
```

Estados e transições são uma proposta de domínio; não correspondem automaticamente aos códigos numéricos legados.

### Regras propostas de transição

| Origem | Destino | Comando | Papel proposto | Condições |
|---|---|---|---|---|
| Draft | Configured | ConfigureRound | Admin | Modalidade e versão válidas |
| Configured | Ready | PrepareRound | Admin/Operador | Cartelas e capacidade verificadas |
| Ready | Open | OpenRound | Operador | Participantes confirmados e sessão válida |
| Open | Paused | PauseRound | Operador | Motivo obrigatório |
| Paused | Open | ResumeRound | Operador | Estado recuperado e sequência íntegra |
| Open | Suspended | SuspendRound | Admin/Operador autorizado | Incidente e motivo |
| Suspended | Open | ResumeRound | Admin/Operador autorizado | Revisão registrada |
| Open | Validating | ClaimWinner | Jogador/Operador conforme política | Reivindicação recebida |
| Validating | Open | RejectClaim | Serviço validador | Evidência de invalidez |
| Validating | Completed | ConfirmWinner | Serviço validador | Regra de vitória satisfeita |
| Open | Completed | CompleteRound | Serviço/Operador | Critério formal de encerramento |
| Não terminal | Cancelled | CancelRound | Admin | Motivo e política permitem |

O estado Completed/Cancelled é terminal na proposta. Correções posteriores serão eventos de retificação, não reabertura silenciosa.

## 7. Marcações e validação

- Marcações automáticas são projeções determinísticas das bolas confirmadas sobre as cartelas persistidas.
- A marcação manual não pode criar número sorteado nem alterar cartela; no MVP, fica restrita a correção visual/administrativa com justificativa, se aprovada.
- O cliente pode solicitar validação, mas o servidor recalcula o padrão com base em cartela, regra versionada e sequência persistida.
- A resposta da validação registra versão da regra, números relevantes, instante, ator e resultado.
- O resultado deve poder ser reproduzido por auditor.

**Evidência legada:** o controle visual `ctrlCartela15.Sorteado(Long)` agrupa posições de cinco para aplicar realce visual quando há quatro ou cinco posições marcadas no grupo. Não confundir esse realce com regra de vitória. A página ASP `Jogo_Ganhador.asp` usa `Cd_Jogada=10` para Linha e `Cd_Jogada=11` para Bingo no fluxo consultado. Não se sabe se estes códigos representam todas as modalidades ou padrões da instalação.

## 8. Fluxo de premiação

1. Validador confirma vencedor(es).
2. Serviço aplica regra versionada de distribuição de prêmio.
3. Registra um Award por vencedor/padrão/rodada, com unicidade para impedir duplicidade.
4. Operador/admin pode confirmar entrega de prêmio não monetário, se aplicável.
5. Retificação/estorno exige motivo e trilha própria.

Não implementar saldo, saque, crédito, carteira ou pagamento no MVP. O campo legado `Jogador.Premios` e os módulos financeiros do Gerencial são apenas evidência histórica e não autorizam replicar movimentação financeira.

## 9. Interrupção, pausa, retomada e cancelamento — lacunas do legado

Evidências estáticas:
- Cliente chama `sp_InterrompeRodada(ID_Rodada)`.
- Cliente chama `sp_RestartaVendaRodada(ID_Rodada)`.
- Existe binder para atualização de status/flag de interrupção.
- Um timer executa SQL inline atualizando `Rodadas.Fl_Interrompida=-1` em um ramo.
- Cliente consulta `Rodadas_Pausadas` por `ID_Rodada` e junta com `Usuarios`.
- Não foram recuperados os corpos T-SQL das procedures citadas; escritores de `Rodadas_Pausadas` não foram localizados no cliente examinado.

Portanto, não declarar que retomar venda equivale a retomar sorteio, nem que a sequência de bolas é preservada. O novo domínio deve distinguir pausa operacional, suspensão administrativa, interrupção de venda/distribuição, retomada de atividade e cancelamento definitivo.

A equivalência dos estados legados será uma tarefa de mapeamento, não uma tradução automática por nome.

## 10. Fluxo de reconexão

1. Cliente mantém `lastEventSequence` por rodada.
2. Reconecta e autentica novamente.
3. Servidor verifica associação e permissão.
4. Cliente solicita eventos após cursor.
5. Servidor responde com lacunas ordenadas e snapshot quando cursor estiver fora da retenção.
6. Cliente aplica eventos idempotentemente.
7. SignalR retoma publicação ao vivo.
8. Se snapshot e stream divergirem, cliente solicita novo snapshot e registra telemetria.

## 11. Auditoria e contestação

Cada ação crítica deve guardar event_id e sequence, round_id, tipo e versão de schema, actor_id e papel, timestamp UTC do servidor, correlation_id/idempotency_key, payload mínimo e não sensível, hash anterior/hash atual, resultado e motivo de rejeição, se houver.

A trilha deve ser append-only para o papel de runtime. A cadeia hash detecta alterações, mas não substitui backups imutáveis, controle de acesso, assinatura/chave protegida e verificação externa periódica.

## 12. Perguntas que bloqueiam aceite funcional

1. O produto terá uma modalidade 90 bolas apenas ou várias modalidades?
2. A cartela online deve reproduzir exatamente o controle legado de 15 posições ou haverá outro formato?
3. Como são distribuídos os 15 números e quais são os limites por posição?
4. Quais padrões são vencedores e qual a ordem de validação?
5. Linha e Bingo podem ocorrer na mesma rodada? Há outros códigos?
6. Em empate, todos ganham ou há prioridade por ordem?
7. A vitória encerra a rodada ou o sorteio prossegue para outros padrões?
8. Quantas cartelas por jogador e quais limites por sala?
9. Como tratar pausa, queda do operador, queda do servidor e retomada?
10. Cartelas serão sempre distribuídas gratuitamente no MVP?

## 13. Resultado

**Processos: modelados em proposta.**
**Evidência legada: parcial e separada de inferência.**
**Máquina de estados: proposta, ainda não aprovada.**
**Regras de cartela e vitória: bloqueadoras.**
