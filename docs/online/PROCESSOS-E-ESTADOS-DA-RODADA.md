# Fase 01 — processos de negócio e máquina de estados proposta

Projeto: NEA Loto Bingo Online  
Data: 19/12/2026  
Estado: **PROPOSTA PARA VALIDAÇÃO FUNCIONAL**  
Produção: **BLOQUEADA**

## 1. Princípio

Separar fatos observados no legado, propostas do novo produto e decisões que dependem de aprovação. O fluxo antigo não será tratado como integralmente confirmado. O novo sistema terá máquina de estados explícita e transações no servidor.

## 2. Fluxo geral proposto

1. Administrador configura modalidade e versão das regras.
2. Operador cria sala, sessão e rodada.
3. Sistema distribui cartelas.
4. Servidor confirma participantes e cartelas.
5. Operador abre a rodada.
6. Motor seleciona a próxima bola.
7. Evento e auditoria são persistidos.
8. Transação é confirmada.
9. Caixa de saída publica o evento pelo SignalR.
10. Clientes atualizam painel e cartelas.
11. Validador do servidor analisa reivindicação ou padrão atingido.
12. Resultado válido registra ganhador(es) e aplica regra de encerramento.

A política de reivindicação, detecção automática, múltiplos padrões e encerramento depende de aprovação.

## 3. Fluxo administrativo

1. Cadastrar modalidade e versão.
2. Configurar faixa numérica, modelo de cartela, padrões, limites e encerramento.
3. Configurar papéis e permissões.
4. Criar sala e programação.
5. Delegar permissões ao operador.
6. Registrar toda alteração com ator, data UTC, origem, correlação e justificativa.

Não alterar a versão de regras de rodada já aberta. Correção exige cancelamento formal e nova rodada, preservando histórico.

## 4. Fluxo de cartelas

1. Jogador autenticado entra na sala.
2. Sistema verifica elegibilidade e limite.
3. Serviço gera ou atribui cartela usando modelo versionado.
4. Servidor valida faixa, posições, quantidade, restrições e unicidade.
5. Cartela é persistida e vinculada ao jogador/rodada.
6. Cliente recebe a cartela por API/SignalR.
7. Após abertura, cartela e números ficam imutáveis, salvo correção administrativa auditada e permitida.

A TypeLib de `ctrlCartela15.ocx` confirma 15 posições em matriz unidimensional e processamento em três grupos de cinco. Isso não determina distribuição, geração ou padrão vencedor. A equivalência dinâmica da geometria ainda não foi certificada.

Pendências: distribuição dos 15 números, layout, células livres, faixas por posição, limite por jogador e duplicidade entre cartelas.

## 5. Fluxo autoritativo de sorteio

1. Operador envia `DrawNext` com identificador da rodada e chave idempotente.
2. API valida identidade, papel, sala, estado e versão de regras.
3. Serviço de aplicação serializa a operação por rodada.
4. Motor seleciona número elegível sem reposição, usando CSPRNG.
5. Transação grava evento, número, sequência, ator, hashes, mensagem de caixa de saída e chave idempotente.
6. Banco confirma a transação.
7. Publicador transmite evento confirmado pelo SignalR.
8. Clientes avançam o cursor e atualizam a interface.
9. Em desconexão, repetição da mesma chave retorna o evento original; recuperação por cursor repõe eventos perdidos.

Nunca transmitir antes do commit. Falha de publicação após commit não pode gerar outro sorteio.

## 6. Máquina de estados proposta

Estados propostos:
- Preparação (`Draft`)
- Configurada (`Configured`)
- Pronta (`Ready`)
- Aberta (`Open`)
- Pausada (`Paused`)
- Suspensa (`Suspended`)
- Em validação (`Validating`)
- Concluída (`Completed`)
- Cancelada (`Cancelled`)

Transições pretendidas:
- Preparação → Configurada: administrador configura modalidade/regras.
- Configurada → Pronta: administrador/operador valida cartelas e capacidade.
- Pronta → Aberta: operador abre com participantes confirmados.
- Aberta → Pausada: operador autorizado, com justificativa.
- Pausada → Aberta: operador retoma após verificação de integridade.
- Aberta → Suspensa: administrador/operador autorizado por incidente.
- Suspensa → Aberta: retomada após revisão registrada.
- Aberta → Em validação: reivindicação recebida.
- Em validação → Aberta: reivindicação rejeitada.
- Em validação → Concluída: vitória confirmada.
- Aberta → Concluída: critério formal de encerramento atingido.
- Estado não terminal → Cancelada: administrador, com justificativa e política aplicável.

Estados e transições são propostas, não equivalências automáticas aos códigos legados. Concluída e Cancelada são terminais; correções posteriores serão eventos de retificação.

## 7. Marcações e validação

- Marcações automáticas são projeções determinísticas das bolas confirmadas nas cartelas persistidas.
- Marcação manual não cria bola sorteada nem altera cartela. No MVP, eventual correção visual/administrativa exige justificativa e aprovação.
- Cliente pode solicitar validação; servidor recalcula padrão usando cartela, versão de regras e sequência persistida.
- Resultado registra versão da regra, números relevantes, instante, ator e decisão.
- Auditor deve conseguir reproduzir a decisão.

O realce visual de quatro/cinco posições do ActiveX não é regra de vitória. A página ASP consultada apresenta códigos 10/11 como Linha/Bingo, sem revelar máscaras.

## 8. Premiação

1. Validador confirma ganhador(es).
2. Serviço aplica regra versionada de premiação.
3. Registra prêmio único por ganhador/padrão/rodada.
4. Operador/administrador pode confirmar entrega de prêmio não monetário, se aplicável.
5. Retificação exige justificativa e trilha própria.

Não implementar saldo, saque, crédito, carteira ou pagamento. O campo legado `Jogador.Premios` não autoriza replicar movimentação financeira.

## 9. Pausa, interrupção, retomada e cancelamento

Evidências estáticas:
- Cliente chama `sp_InterrompeRodada(ID_Rodada)`.
- Cliente chama `sp_RestartaVendaRodada(ID_Rodada)`.
- Existe vínculo para atualização de estado/indicador de interrupção.
- Um temporizador executa atualização SQL de `Rodadas.Fl_Interrompida` em um ramo.
- Cliente consulta `Rodadas_Pausadas` por rodada e associa usuários.
- Corpos T-SQL não foram recuperados; os pontos de gravação de `Rodadas_Pausadas` não foram localizados no cliente examinado.

Não declarar que retomar venda equivale a retomar sorteio, nem que a sequência é preservada. O novo domínio distinguirá pausa operacional, suspensão administrativa, interrupção de distribuição, retomada e cancelamento definitivo.

## 10. Reconexão

1. Cliente mantém último número de sequência por rodada.
2. Reconecta e autentica novamente.
3. Servidor verifica participação e permissão.
4. Cliente solicita eventos posteriores ao cursor.
5. Servidor retorna eventos ordenados ou um retrato completo se o cursor estiver fora da retenção.
6. Cliente aplica eventos idempotentemente.
7. Transmissão ao vivo é retomada.
8. Divergência exige novo retrato e registro de telemetria.

## 11. Auditoria e contestação

Cada ação crítica registra identificador e sequência do evento, rodada, tipo/versão, ator/papel, instante UTC do servidor, correlação/chave idempotente, conteúdo mínimo, hashes, resultado e justificativa de rejeição.

A trilha será somente de acréscimo para o papel de execução. Cadeia de hashes não substitui cópias imutáveis, controle de acesso, chave protegida e verificação externa periódica.

## 12. Perguntas bloqueadoras

- Uma modalidade de 90 bolas ou várias?
- Reproduzir exatamente a cartela antiga ou adotar outro formato?
- Distribuição dos 15 números e limites por posição?
- Quais padrões e ordem de validação?
- Linha e Bingo coexistem? Existem outros padrões?
- Empate: todos ganham ou há prioridade temporal?
- Vitória encerra rodada ou sorteio continua para outros padrões?
- Quantas cartelas por jogador?
- Como tratar queda do operador/servidor e retomada?
- Cartelas serão gratuitas no MVP?

**Resultado:** processos modelados como proposta; evidências antigas parciais; máquina de estados não aprovada; cartela e vitória continuam bloqueadoras.
