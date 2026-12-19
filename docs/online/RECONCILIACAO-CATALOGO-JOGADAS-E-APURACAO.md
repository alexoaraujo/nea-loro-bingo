# Reconciliação do catálogo de jogadas e da finalização

Data: 19/12/2026  
Fase: 01 — Descoberta e auditoria  
Estado: **ANÁLISE DOCUMENTAL PARCIAL; REGRAS DE VITÓRIA NÃO CERTIFICADAS**  
Escopo: fontes recuperadas do repositório `alexoaraujo/sorteio`, ramificação `decompiler`. Nenhum banco de dados foi consultado.

## 1. Objetivo

Confrontar os nomes e códigos de jogadas encontrados em diferentes subsistemas, reconstruir o fluxo de finalização observado no cliente VB6 e impedir que rótulos de interface sejam convertidos indevidamente em regras de apuração do NEA.

## 2. Nova evidência recuperada: catálogo de descrição de jogadas

O módulo reconstruído `decompiler/15_SORTEIO_EXE/02_CODIGO/ROTINAS/basRotinasBingoRecuperado.bas`, função `DescJogadaRecuperada`, contém o seguinte mapeamento estático:

| Código | Descrição recuperada |
|---:|---|
| 0 | Proces. Pré-Venda |
| 1 | Em Venda |
| 10 | Quina |
| 11 | Loto |
| 254 | Cancel. |
| 255 | Encerrada |

A revisão `REVISAO_ROTINAS_BINGO.md` registra que os textos foram confirmados diretamente na imagem PE e que a rotina não foi executada.

### 2.1 Divergência entre subsistemas

A página ASP `Jogo_Ganhador.asp`, documentada em `EVIDENCIAS-LEGADAS-CARTELA-SORTEIO-APURACAO.md`, apresenta os códigos 10 e 11 com os rótulos **Linha** e **Bingo** naquele fluxo web.

Já a rotina VB6 `DescJogadaRecuperada` descreve os mesmos códigos como **Quina** e **Loto**.

Não se deve escolher um dos pares como verdade universal. A divergência pode decorrer de subsistemas, versões, catálogos ou semânticas diferentes. Até a reconciliação com as fontes e contratos correspondentes, os códigos 10 e 11 ficam classificados como **identificadores legados ambíguos** e não serão reutilizados como códigos de padrões do NEA.

## 3. Contrato recuperado de sp_SORTEIO

O arquivo `decompiler/15_SORTEIO_EXE/02_CODIGO/ADO/basQryBingoContratos.bas` documenta estaticamente o binder identificado pela VA `0049EF10`:

- comando: `sp_SORTEIO`;
- tipo: stored procedure;
- entradas: `ID_Rodada`, `BolaSorteada`, `Fl_Cancelar`;
- saídas: `Cd_Jogada`, `Qt_JogadoresParaBater`, `Cartela`, `FimRodada`.

O arquivo de listagem `qryBINGO.bas` registra os pontos de copyback dos quatro parâmetros de saída para o chamador.

**Limite:** o contrato dos parâmetros e o copyback estático não revelam o corpo T-SQL, as consultas internas, as condições de vitória ou a semântica completa dos valores de retorno. Não há prova de que `Cd_Jogada` represente um padrão universal ou de que `Cartela` seja uma cartela vencedora completa.

## 4. Fluxo recuperado de finalização

A nota `decompiler/15_SORTEIO_EXE/02_CODIGO/SORTEIO/INICIA_FINALIZA_RODADA.md` descreve o recorte de `FinalizarRodada`:

1. Atualiza a mensagem de finalização e desabilita o temporizador de sorteio.
2. Executa o binder `sp_FinalizaRodada`, com `ID_Rodada` como entrada.
3. Abre um conjunto de resultados de `GanhadoresRodada`, associado a dados de jogador e configuração de e-mail.
4. Percorre os registros retornados e lê `Vl_Premio` e `Cd_Jogador`.
5. O cliente monta e executa uma atualização de `Jogador.Premios` para cada registro.
6. Há uma inclusão condicional em `Rodada_EmailGanhador`; o membro que controla a condição ainda não tem identificação funcional conclusiva.
7. Limpa flags locais do formulário.

### 4.1 Riscos e limites

- O corpo de `sp_FinalizaRodada` não foi recuperado.
- A atomicidade entre a procedure, a leitura dos ganhadores e as atualizações individuais não foi demonstrada.
- Não há prova de idempotência da atualização de prêmios.
- Não há evidência suficiente para reconstruir o algoritmo que produz `GanhadoresRodada`.
- O fluxo de e-mail não integra o MVP de entretenimento e não será reproduzido automaticamente.
- Os campos e valores financeiros do legado não serão transportados para o modelo novo sem requisito aprovado.

No NEA, a apuração deverá ocorrer no servidor e a conclusão deverá ser transacional, idempotente e auditável. O resultado e os eventos de encerramento deverão ser persistidos antes de qualquer notificação aos clientes.

## 5. Separação obrigatória de conceitos

| Conceito | Significado no NEA | Estado |
|---|---|---|
| Número sorteado | Valor único de 1 a 90 persistido na sequência da rodada | Aprovado como modalidade; motor não implementado |
| Marcação automática | Correspondência entre bola sorteada e número da cartela | Requisito proposto |
| Destaque visual | Cor/realce para orientar o jogador | Não determina vitória |
| Jogada/padrão vencedor | Máscara versionada e aprovada de posições | Pendente |
| Reivindicação | Pedido de validação de possível vitória | Política pendente |
| Resultado de ganhador | Decisão autoritativa do servidor | Não implementado |
| Premiação | Registro de reconhecimento definido pelas regras do produto | Escopo e política pendentes |

## 6. Decisões de engenharia para o NEA

1. Não reutilizar os códigos legados 10 e 11 como identificadores de padrões.
2. Criar identificadores próprios, versionados e semanticamente explícitos somente após aprovação dos padrões.
3. Não considerar quatro posições marcadas em um grupo como vitória. O comportamento `CorArmado` do ActiveX é apenas visual.
4. Não calcular ganhadores no navegador nem confiar em marcações enviadas pelo cliente.
5. Não replicar a atualização financeira cliente-a-cliente do legado.
6. Finalizar a rodada em uma transação controlada pelo servidor, com chave de idempotência e trilha de auditoria.
7. Manter compra, venda, pré-venda, créditos, saldo, saque, valores monetários e envio de e-mail fora do MVP até decisão explícita de escopo.
8. Manter toda comparação com o legado documental; não abrir conexões ao SQL Server, ao Neon `sorteio` ou ao clone `dbbingo`.

## 7. Pendências de descoberta

| ID | Atividade | Evidência necessária | Critério de saída |
|---|---|---|---|
| DISC-02A | Reconstituir geração e distribuição de cartelas | Chamadores de `NumerosCartela`, rotinas de montagem, fontes e desmontagens correlatas | Algoritmo e invariantes descritos, ou lacuna formalmente delimitada |
| DISC-02B | Reconciliar os códigos de jogada | Catálogo `CadJogada`, consultas, chamadas e subsistemas ASP/VB6 | Matriz por subsistema, versão e significado |
| DISC-03 | Recuperar padrões de vitória | Corpo de procedures, máscaras, controles e casos observáveis | Máscaras positivas/negativas e exemplos verificáveis |
| DISC-04 | Reconstruir empate e encerramento | Fluxo integral de finalização, múltiplos ganhadores, bola 90, cancelamento | Política funcional aprovada |
| DISC-05 | Consolidar regras oficiais do MVP | Decisões do responsável pelo produto | Especificação versionada aprovada |

## 8. Resultado desta atualização

- **Avanço:** recuperado e documentado o catálogo de descrição de jogadas do VB6, incluindo Quina/Loto para os códigos 10/11.
- **Divergência registrada:** ASP apresenta Linha/Bingo para os mesmos códigos em um fluxo diferente.
- **Avanço:** detalhado o contrato estático de entrada/saída de `sp_SORTEIO` e o fluxo parcial de finalização.
- **Bloqueio mantido:** distribuição de cartelas e regras vencedoras não estão comprovadas.
- **Testes:** nenhum teste de aplicação foi executado nesta atualização documental.
- **Banco:** nenhuma conexão, migration ou alteração de dados foi realizada.
- **Produção:** permanece **BLOQUEADA**.

A Fase 01 permanece **PARCIAL**. Este documento não certifica equivalência funcional do legado nem autoriza implementar regras de vitória ainda desconhecidas.
