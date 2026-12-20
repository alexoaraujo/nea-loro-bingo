# Especificação funcional e técnica — Premiação do NEA Loto Bingo Online

**Versão:** 1.1  
**Data:** 20/12/2026  
**Idioma:** Português do Brasil  
**Estado:** Regras funcionais consolidadas; Quadra e apuração do Acumulado/Top Bola implementados e validados em CI; homologação integrada e política de liquidação permanecem pendentes.
**Repositório:** `alexoaraujo/nea-loro-bingo`  
**Branch documental:** `development`

## 1. Objetivo e autoridade

Este documento define as regras de premiação do NEA Loto Bingo Online na modalidade LOTO de 90 bolas. A apuração é automática, executada pelo servidor e auditável. O navegador e os aplicativos são interfaces de apresentação: não podem declarar vitória, criar marcação válida, calcular crédito definitivo ou alterar o resultado.

Cada resultado de premiação deve manter vínculo verificável com rodada, etapa, cartela, jogador, bola sorteada, posição da bola na sequência, instante de validação, regra/configuração aplicada e, quando houver valor financeiro habilitado, os lançamentos correspondentes.

A especificação não habilita apostas ou movimentação de dinheiro real. Compra, venda, carteira resgatável e pagamentos externos permanecem fora do MVP de entretenimento até decisão específica, análise jurídica/compliance e autorização formal.

## 2. Regras-base da modalidade

| Característica | Regra |
|---|---|
| Modalidade | LOTO 90 bolas |
| Universo | 01 a 90 |
| Repetição na rodada | Proibida |
| Cartela lógica | 15 números distintos |
| Organização lógica | 3 linhas horizontais, 5 números por linha |
| Participação mínima | 2 jogadores distintos e ativos |
| Marcação | Automática pelo servidor |
| Agendamento | Habilitado; implementação inicial e CI aprovados; E2E/homologação integrados pendentes |
| Apuração | Automática no servidor |
| Persistência | PostgreSQL do ambiente novo autorizado |
| Publicação | Somente após persistência transacional |

Os formatos visuais 3×5 e 3×9 representam a mesma cartela lógica. O formato 3×5 exibe os quinze números em três linhas e cinco colunas. O formato 3×9 distribui os mesmos quinze números em vinte e sete posições, com quatro espaços vazios em cada linha. Espaços vazios não são números, não são marcados e não alteram padrões vencedores.

## 3. Etapas de premiação

A configuração padrão de toda rodada contempla **Linha**, **Bingo principal** e **Acumulado/Top Bola**. A Linha é a primeira conclusão de uma linha horizontal completa com cinco números; o Bingo principal é a conclusão dos quinze números.

**Dupla-Linha** é uma modalidade especial, habilitada somente quando selecionada na configuração prévia da rodada. Quadra e Bingo Consolação também são modalidades especiais opcionais. As etapas são independentes para elegibilidade: vencer Linha não elimina a cartela nem o jogador das etapas seguintes. Uma mesma cartela/jogador pode conquistar mais de uma etapa na mesma rodada.

O Acumulado Extra não é uma quarta etapa tradicional independente: é uma premiação adicional vinculada à conquista do Bingo e condicionada à posição do Bingo na sequência de bolas.

### 3.1 Regra de progressão

A conquista de Uma Linha ou Duas Linhas não encerra o sorteio. O sorteio continua enquanto houver etapa habilitada ainda não concluída. Quando ocorrer Cartela Cheia, o servidor valida o Bingo, verifica a condição do Acumulado Extra e conclui a rodada, depois de persistir todos os resultados e eventos correlatos.

Se as 90 bolas forem esgotadas sem Cartela Cheia, a rodada é encerrada por limite. O acumulado permanece preservado. Etapas intermediárias eventualmente não conquistadas devem ficar registradas como não concluídas/encerradas por limite, sem fabricar ganhadores.

A regra de ativação/desativação individual de etapas deve ser versionada por rodada. Uma etapa desabilitada não pode ser tratada como pendente para impedir o encerramento.

## 4. Momento da vitória e simultaneidade

A unidade de apuração é a cartela vinculada a um jogador e a uma rodada. Após cada bola, o servidor deve:

1. validar que a bola pertence ao intervalo 1–90 e ainda não foi sorteada;
2. persistir a bola e sua sequência;
3. obter o conjunto completo de bolas até aquele corte;
4. avaliar todas as cartelas elegíveis da rodada;
5. identificar todas as cartelas que completaram cada etapa naquela mesma bola;
6. persistir todos os vencedores da etapa em uma única transação;
7. encerrar a etapa uma única vez, registrando a bola determinante;
8. registrar evento de auditoria e outbox;
9. confirmar a transação;
10. somente então publicar a atualização em tempo real.

O primeiro corte (menor sequência de bola) em que uma etapa possui vencedores determina a vitória daquela etapa. Todos os cartões que completarem a etapa no mesmo corte são vencedores simultâneos. A ordem de leitura, iteração, conexão ou gravação dos jogadores não pode escolher um vencedor em detrimento de outro.

A chave de idempotência deve impedir que reprocessamento da mesma bola ou evento duplique vencedores, rateios, créditos ou publicações. A restrição única de ganhador por rodada/etapa/cartela é uma proteção adicional, não substitui a transação nem a idempotência do fluxo completo.

### 4.1 Jogador versus cartela

O banco registra a cartela vencedora e seu titular. Para rateio, a regra comercial deve definir se a unidade é cartela vencedora ou jogador distinto. Não somar automaticamente múltiplas cartelas do mesmo jogador como múltiplos jogadores, nem pagar duas vezes a mesma cartela. O relatório deve apresentar ambos os quantitativos: cartelas vencedoras e jogadores distintos vencedores.

## 5. Acumulado Extra

O Acumulado Extra é elegível somente quando a Cartela Cheia (Bingo) for concluída até a 40ª bola, inclusive.

| Bola do Bingo | Resultado do acumulado |
|---|---|
| 01 a 39 | Elegível ao pagamento |
| 40 | Elegível ao pagamento |
| 41 a 90 | Não pagar; preservar saldo |
| Sem Bingo | Não pagar; preservar saldo |

O acumulado não conquistado permanece disponível para a próxima rodada elegível. O saldo não pode ser zerado por ausência de Bingo, por Bingo após o limite ou por encerramento técnico. Se o acumulado for conquistado, registrar o débito/pagamento e atualizar o saldo conforme política financeira versionada.

A fórmula conceitual é:

`A_f = A_i + C_r + J_a - P_a`

Onde `A_i` é o saldo inicial transportado, `C_r` as contribuições válidas da rodada, `J_a` os ajustes autorizados e `P_a` o pagamento do acumulado. Não permitir saldo negativo. Ajustes exigem autorização, justificativa, ator e trilha de auditoria.

**Política ainda pendente:** contribuição por rodada, saldo inicial, forma de divisão do acumulado em empate, destino de resíduos e tratamento de múltiplas cartelas do mesmo jogador. O limite de 40 bolas está confirmado; as demais regras financeiras não estão aprovadas por esta especificação.

## 6. Empates e múltiplos ganhadores

Para Uma Linha, Duas Linhas e Bingo, todas as cartelas que atingirem o padrão vencedor na mesma bola são reconhecidas. Cartelas que completarem o padrão em bola posterior não vencem aquela etapa já encerrada.

O mesmo critério de simultaneidade identifica os elegíveis ao Acumulado Extra quando o Bingo ocorre até a bola 40. A forma de dividir o valor do acumulado entre esses elegíveis ainda precisa de decisão comercial.

O reconhecimento de todos os vencedores simultâneos e a divisão igualitária do prêmio correspondente entre eles estão confirmados para Linha, Bingo e Acumulado. Permanecem pendentes a unidade operacional de rateio (cartela ou jogador distinto), a precisão monetária, o arredondamento e a destinação determinística de resíduos.

## 7. Configuração financeira — parâmetros não definidos

Valores e percentuais não podem ficar codificados no fonte. A configuração deve ser versionada e congelada por rodada para impedir que alteração posterior modifique resultado já iniciado.

Parâmetros previstos:

- valor nominal da participação/cartela, quando a modalidade comercial for autorizada;
- quantidade de cartelas elegíveis;
- percentual ou valor destinado a Uma Linha;
- percentual ou valor destinado a Duas Linhas;
- percentual ou valor destinado ao Bingo;
- percentual ou valor destinado ao Acumulado Extra;
- saldo inicial do acumulado;
- contribuição do acumulado por rodada;
- limite de bolas para o acumulado (40, confirmado);
- política de rateio por etapa;
- unidade de rateio (cartela ou jogador);
- valor mínimo, se aplicável;
- precisão monetária, arredondamento e destinação de resíduos;
- regras de cancelamento, estorno e compensação.

Os percentuais de exemplo de R$ 1.000,00 (20% Uma Linha, 20% Duas Linhas, 40% Bingo, 10% acumulado e 10% reserva) são exclusivamente ilustrativos e não podem ser carregados como configuração padrão de produção.

## 8. Cálculo e integridade financeira

Quando o módulo financeiro for habilitado, manter saldos/controles independentes por finalidade: Uma Linha, Duas Linhas, Bingo e Acumulado Extra. Reserva operacional, se aprovada, também deve ter conta separada. É proibido usar saldo reservado a uma modalidade para pagar outra sem lançamento explícito, autorizado e auditável.

Para rateio igualitário, caso seja aprovado:

`cota = valor_total_em_unidades_mínimas / quantidade_de_unidades_elegíveis`

O cálculo deve usar inteiro na menor unidade monetária ou decimal exato, nunca ponto flutuante binário. O resíduo deve ser distribuído por regra determinística e previamente aprovada, de modo que a soma das cotas seja exatamente igual ao valor reservado. A ordem determinística não pode alterar quem foi reconhecido como vencedor.

Todo crédito/debito deve ser registrado em livro-razão append-only, com identificador idempotente, rodada, etapa, cartela/jogador, carteira de origem/destino, valor, moeda/unidade, motivo, data UTC, configuração aplicada e referência ao evento de vitória. Correções são lançamentos compensatórios; nunca apagar ou editar lançamento confirmado. Saldo materializado é projeção reconciliável, não fonte primária de verdade.

O processamento da vitória, fechamento da etapa, cálculo de elegíveis e criação dos lançamentos deve ser atômico. Integrações externas, se futuramente autorizadas, devem usar outbox e idempotência.

## 9. Elegibilidade da cartela

Uma cartela somente participa da apuração quando:

- pertence à rodada em questão;
- está vinculada a jogador identificado e participante ativo;
- está em estado ativo e não cancelado;
- foi distribuída/confirmada antes do fechamento das participações;
- contém quinze números distintos válidos no domínio 01–90;
- respeita as regras de distribuição e estrutura do formato;
- não está duplicada segundo as restrições de negócio;
- sua marcação é derivada do histórico de bolas persistidas.

Cartela cancelada, revogada, incompleta, duplicada ou vinculada a outra rodada não é elegível. Mensagens do cliente, marcações locais ou reivindicações manuais não constituem prova de vitória. Uma reivindicação manual pode apenas solicitar reavaliação pelo servidor, com auditoria, sem substituir o motor oficial.

## 10. Encerramento e estados

- Uma Linha concluída: registrar etapa; continuar.
- Duas Linhas concluídas: registrar etapa; continuar.
- Bingo concluído: registrar etapa; avaliar Acumulado Extra; finalizar após persistência.
- Acumulado elegível: registrar resultado e lançamento conforme política habilitada.
- Bingo após bola 40: preservar acumulado.
- 90 bolas sem Bingo: encerrar por limite e preservar acumulado.
- Falha de rede/desconexão do jogador: não encerra rodada nem invalida resultado.
- Falha do servidor: recuperar do estado persistido e retomar sem duplicar bola, vencedor ou lançamento.

A publicação em tempo real é posterior ao commit. Clientes reconectados devem recuperar o estado pelo histórico/cursor de eventos, sem depender de terem recebido cada mensagem em tempo real.

## 11. Modelo de dados recomendado

As estruturas abaixo são recomendações de domínio; devem ser conciliadas com as migrations já existentes antes de qualquer alteração destrutiva.

| Estrutura | Responsabilidade |
|---|---|
| `premiacao_modalidades` | Catálogo de modalidades e códigos estáveis |
| `premiacao_configuracoes` | Configuração versionada e congelada por rodada |
| `premiacao_faixas` | Valores/percentuais reservados por etapa |
| `premiacao_acumulados` | Estado e histórico do saldo progressivo |
| `premiacao_eventos` | Eventos de apuração e premiação |
| `premiacao_ganhadores` | Cartelas e titulares vencedores |
| `premiacao_rateios` | Cotas e memória de cálculo |
| `financeiro_lancamentos` | Livro-razão imutável |
| `financeiro_saldos` | Saldos materializados por carteira |
| `auditoria_eventos` | Trilha de auditoria e ações administrativas |

A implementação deve avaliar reuso e evolução das tabelas existentes `etapas_premiacao_rodada`, `ganhadores`, `eventos_rodada`, `bolas_sorteadas`, `cartelas` e `participantes_rodada`. Não criar tabelas duplicadas nem renomear códigos já persistidos sem migration compatível. Chaves estrangeiras devem assegurar que ganhador, cartela, participante, etapa e bola pertençam à mesma rodada.

## 12. Arquitetura de componentes

1. **Motor de sorteio:** gera bolas únicas de 01 a 90 com fonte criptograficamente segura, registra sequência imutável e persiste antes de publicar.
2. **Motor de marcação:** calcula marcas a partir das bolas confirmadas; não aceita marcação do cliente como autoridade.
3. **Motor de apuração:** avalia as três etapas sobre todas as cartelas elegíveis no mesmo corte.
4. **Motor de premiação:** reconhece ganhadores, empates, elegibilidade do acumulado e encerra etapas.
5. **Serviço financeiro:** aplica configuração aprovada, calcula rateios e cria lançamentos idempotentes.
6. **Auditoria/outbox:** registra eventos e publica somente após commit.
7. **Painel administrativo:** consulta configurações, rodadas, ganhadores, rateios, acumulado, divergências e relatórios.
8. **Painel do jogador:** apresenta rodada, cartelas, etapa, bola decisiva, ganhadores, valor individual quando definido, situação do lançamento e histórico.

Os componentes de apuração e sorteio devem permanecer desacoplados do cálculo financeiro. O motor pode identificar ganhadores mesmo enquanto parâmetros comerciais estejam pendentes; nesse caso, não inventar valor nem criar crédito financeiro.

## 13. Algoritmo de referência

```text
AO_CONFIRMAR_BOLA(rodada, bola):
    iniciar transação
    bloquear rodada/controle de sequência
    validar rodada em estado SORTEANDO
    validar bola entre 01 e 90 e ausência de repetição
    persistir bola e sequência

    bolas_ate_agora = consultar bolas persistidas da rodada
    cartelas_elegiveis = consultar cartelas ativas e participantes válidos

    para cada cartela:
        marcas = interseção(cartela.números, bolas_ate_agora)
        avaliar Uma Linha
        avaliar Duas Linhas
        avaliar Cartela Cheia

    para cada etapa ainda aberta:
        candidatos = todas as cartelas que completaram a etapa neste corte
        se candidatos não vazio:
            persistir todos os candidatos como ganhadores
            encerrar etapa com a bola atual
            registrar evento de auditoria

    se Cartela Cheia foi concluída:
        se sequência <= 40:
            registrar elegibilidade ao Acumulado Extra
            aplicar somente política financeira aprovada
        senão:
            preservar acumulado
        concluir rodada
    senão se sequência == 90:
        encerrar por limite e preservar acumulado

    gravar outbox/eventos na mesma transação
    confirmar transação
    publicar eventos após commit
```

A implementação deve evitar que um candidato calculado em corte anterior seja registrado com bola posterior. A bola determinante é a bola atual que fez a condição passar de falsa para verdadeira.

## 14. Painéis e relatórios

### 14.1 Administração

Deve permitir consultar:
- modalidades habilitadas por rodada;
- configuração comercial versionada;
- cartelas elegíveis e quantidade de jogadores;
- arrecadação apenas quando funcionalidade comercial estiver autorizada;
- vencedores por etapa, cartelas vencedoras e jogadores distintos;
- bola e sequência determinantes;
- memória de cálculo, rateios e resíduos;
- saldo do acumulado e contribuições;
- lançamentos, estornos compensatórios e reconciliação;
- divergências, trilha de auditoria e exportação.

Alterações administrativas precisam registrar ator, instante UTC, valor anterior, valor novo, justificativa e escopo. Configuração de rodada iniciada não pode ser alterada retroativamente.

### 14.2 Jogador

Apresentar número da rodada, cartelas participantes, etapas conquistadas, bola vencedora, quantidade de cartelas e jogadores vencedores, valor bruto e individual somente quando definido, situação do lançamento e histórico. Informações financeiras não definidas devem aparecer como pendentes/não configuradas, nunca como R$ 0,00 fictício.

## 15. Critérios de homologação obrigatórios

| ID | Cenário | Resultado esperado |
|---|---|---|
| PR-001 | Uma Linha | Identifica cinco números da mesma linha |
| PR-002 | Duas Linhas | Identifica duas linhas completas da mesma cartela |
| PR-003 | Cartela Cheia | Identifica os quinze números |
| PR-004 | Mesmo jogador em etapas distintas | Continua elegível às etapas seguintes |
| PR-005 | Dois cartões na mesma bola | Ambos são registrados |
| PR-006 | Múltiplos cartões do mesmo titular | Registra cartões e titular sem duplicar unidade de rateio |
| PR-007 | Bingo na bola 39 | Acumulado elegível |
| PR-008 | Bingo na bola 40 | Acumulado elegível |
| PR-009 | Bingo na bola 41 | Acumulado preservado |
| PR-010 | Rodada sem Bingo | Acumulado preservado |
| PR-011 | Reprocessar a mesma bola | Não duplica ganhadores/eventos/lançamentos |
| PR-012 | Reinício durante apuração | Recupera estado confirmado sem duplicidade |
| PR-013 | Desconexão/reconexão | Reconstitui estado pelo histórico |
| PR-014 | Lançamento financeiro repetido | Idempotência impede crédito duplicado |
| PR-015 | Integridade do livro-razão | Correção por compensação, sem apagar original |
| PR-016 | Cartela 3×5 e 3×9 | Mesmo resultado lógico |
| PR-017 | Cartela inelegível | Não participa da apuração |
| PR-018 | Simultaneidade | Ordem de processamento não altera ganhadores |
| PR-019 | Centavos/resíduo | Soma distribuída igual ao total reservado |
| PR-020 | Auditoria integral | Reconstrói bola, cartela, etapa, titular e lançamento |

Nenhum teste pode ser declarado aprovado sem execução real e evidência do pipeline/ambiente. A homologação deve incluir concorrência, recuperação, persistência Neon, transporte em tempo real e revisão de segurança.

## 16. Decisões consolidadas e pendências

### Confirmado funcionalmente
- LOTO 90 bolas, sem repetição.
- Cartela lógica com quinze números em três linhas de cinco.
- Apresentações 3×5 e 3×9.
- Mínimo de dois jogadores distintos e ativos.
- Marcação e apuração automáticas no servidor.
- Uma Linha, Duas Linhas e Cartela Cheia.
- Vitória não elimina o jogador das etapas seguintes.
- Todos os cartões que completarem uma etapa na mesma bola são reconhecidos.
- Acumulado Extra elegível quando Bingo ocorre até a bola 40, inclusive.
- Acumulado não conquistado é preservado.
- Agendamento habilitado como requisito.

### Pendente de política comercial
- preço/valor de participação;
- percentuais e valores por modalidade;
- saldo inicial e contribuição do acumulado;
- unidade de rateio (cartela ou jogador);
- política de rateio de cada etapa e do acumulado;
- distribuição determinística de centavos/resíduos;
- precisão e arredondamento;
- cancelamento, estorno e compensação;
- habilitação de compra/venda ou qualquer movimentação financeira real.

### Pendente de implementação/homologação
- persistência do acumulado e ledger financeiro;
- configuração versionada e congelada por rodada;
- cálculo e persistência idempotente dos rateios;
- proteção append-only e reconciliação financeira;
- testes integrados dos cenários PR-001 a PR-020;
- homologação de reconexão, concorrência e recuperação;
- validação controlada das migrations e privilégios no Neon novo;
- integração com agendador e auditoria.

## 17. Restrições de ambiente e implantação

- Utilizar exclusivamente o banco Neon novo autorizado para o NEA Loto Bingo.
- Não conectar, migrar, copiar ou modificar o banco legado.
- Não utilizar os bancos dos projetos Sorteio ou dbBingo como banco de execução do NEA.
- Preservar dados existentes no Neon autorizado; migrations devem ser aditivas, revisadas e testadas antes de aplicação.
- Toda documentação do projeto deve permanecer em português do Brasil na branch `development`.
- Não integrar branches divergentes automaticamente.
- **PRODUCTION: HOLD** até homologação integral e aceite formal.
- Não habilitar operação financeira real por inferência desta especificação.

## 18. Histórico de revisão

| Versão | Data | Alteração |
|---|---|---|
| 1.0 | 20/12/2026 | Consolidação das regras de Uma Linha, Duas Linhas, Cartela Cheia, Acumulado Extra, simultaneidade, elegibilidade, arquitetura e critérios de homologação. |



---

# ADENDO NORMATIVO 1.1 — QUADRA, BINGO CONSOLAÇÃO E TOP BOLA

**Data:** 20/12/2026  
**Autoridade:** Este adendo complementa e, nos pontos explicitamente indicados, prevalece sobre a versão 1.0.  
**Idioma:** Português do Brasil.

## A.1. Catálogo oficial de premiações da rodada

A rodada passa a contemplar as seguintes modalidades, nesta ordem funcional:

1. **Quadra:** completar os quatro números definidos como cantos da cartela.
2. **Linha:** completar os cinco números de uma linha horizontal.
3. **Dupla Linha / Duplo Loto:** completar duas linhas horizontais inteiras da mesma cartela, totalizando dez números.
4. **Bingo principal:** completar os quinze números da cartela.
5. **Bingo Consolação:** primeiro preenchimento de cartela cheia elegível ocorrido depois da conclusão do Bingo principal.
6. **Acumulado / Top Bola:** bônus adicional vinculado exclusivamente ao(s) ganhador(es) do Bingo principal, se o Bingo principal ocorrer até o limite de bolas configurado para a rodada (exemplo: 40ª bola, inclusive).

Os nomes alternativos Dupla Linha e Duplo Loto identificam a mesma modalidade e não podem gerar dois prêmios distintos na mesma rodada. Top Bola é o limite de bolas do Acumulado, não uma modalidade independente de conclusão de cartela.

## A.2. Quadra — quatro cantos

A Quadra é conquistada quando uma cartela marcar os quatro números que representam os quatro cantos. A validação é feita pelo servidor e a vitória é determinada pela primeira bola em que os quatro números definidos para aquela cartela estiverem sorteados.

**Definição funcional aprovada:** os quatro cantos são o primeiro e o último números ocupados da primeira linha e o primeiro e o último números ocupados da terceira linha da cartela lógica. Na projeção compacta 3×5, correspondem às posições `[0, 4, 10, 14]`. A regra é independente da apresentação: 3×5 e 3×9 devem produzir exatamente o mesmo resultado. Células vazias do formato 3×9 nunca são números nem cantos. O mapeamento deve ser congelado junto à configuração versionada da rodada.

A geometria foi implementada e testada no motor; a homologação integrada ainda permanece pendente.

## A.3. Bingo principal e Bingo Consolação

O Bingo principal é conquistado na primeira sequência de bolas em que uma ou mais cartelas elegíveis completarem os quinze números. Todas as cartelas que completarem na mesma bola são vencedoras simultâneas do Bingo principal.

A cartela vencedora do Bingo principal é retirada exclusivamente da disputa do Bingo Consolação. Isso não retira automaticamente outras cartelas do mesmo jogador. Cartelas do mesmo jogador que não foram vencedoras do Bingo principal continuam elegíveis, desde que cumpram os demais critérios.

Depois do corte de bola que definiu o Bingo principal, o sorteio continua para apurar o Bingo Consolação. A primeira bola posterior àquele corte em que uma ou mais cartelas ainda elegíveis completarem os quinze números define o Bingo Consolação. Todas as cartelas que completarem na mesma bola posterior são vencedoras simultâneas da Consolação. Cartelas que completarem em bolas posteriores não recebem essa faixa, pois ela já foi encerrada.

Se houver empate no Bingo principal, todas as cartelas empatadas são retiradas da disputa da Consolação, mas o empate não suprime nem encerra a Consolação. O sorteio continua normalmente até que a Consolação seja conquistada ou até o limite de 90 bolas. Se não houver outra cartela elegível que complete a cartela, a Consolação termina sem ganhador e o valor reservado deve seguir a política de saldo/encerramento configurada, ainda pendente de definição financeira.

A exclusão é por **cartela vencedora**, não por jogador. Um jogador que ganhou o Bingo principal com uma cartela pode ganhar a Consolação com outra cartela ativa e elegível, salvo se uma política comercial futura, aprovada e versionada, determinar o contrário.

## A.4. Acumulado / Top Bola

O Acumulado / Top Bola é pago exclusivamente ao(s) ganhador(es) do Bingo principal quando a bola determinante do Bingo principal for menor ou igual ao limite de Top Bola configurado na rodada. O limite padrão de referência é 40, inclusive, mas deve ser parâmetro versionado da rodada.

O Bingo Consolação nunca habilita o Acumulado / Top Bola. O momento de elegibilidade é o Bingo principal, não a Consolação.

Quando dois ou mais cartões empatam no Bingo principal dentro do limite, todos os ganhadores do Bingo principal são elegíveis ao prêmio de Acumulado / Top Bola e dividem integralmente o valor dessa faixa em partes iguais, conforme a regra de empate desta versão. Se o Bingo principal ocorrer após o limite, nenhum ganhador recebe o acumulado naquela rodada e o saldo permanece para a próxima rodada elegível.

A regra de elegibilidade e o reconhecimento dos vencedores estão definidos; contribuição, saldo inicial, valor do prêmio, arredondamento e escrituração permanecem sujeitos à configuração comercial e financeira aprovada.

## A.5. Empates e rateio obrigatório

Para todas as modalidades — Quadra, Linha, Dupla Linha/Duplo Loto, Bingo principal, Bingo Consolação e Acumulado/Top Bola quando elegível — todos os jogadores/cartelas que completarem o padrão vencedor na mesma bola são reconhecidos simultaneamente. O valor integral reservado à respectiva faixa é dividido em partes iguais entre os vencedores daquela faixa.

A implementação deve registrar, separadamente:
- quantidade de cartelas vencedoras;
- quantidade de jogadores distintos vencedores;
- unidade de rateio: jogador distinto;
- valor total reservado à faixa;
- quantidade de cotas (jogadores distintos);
- valor de cada cota;
- eventual resíduo de unidade monetária e regra determinística de destinação.

**Unidade de rateio confirmada pelo regulamento:** jogador distinto vencedor. Se um mesmo jogador possuir mais de uma cartela vencedora na mesma faixa e na mesma bola, todas as cartelas devem ser registradas como evidência, mas o jogador recebe uma única cota daquela faixa. A quantidade de cotas é a quantidade de jogadores distintos vencedores, não a quantidade de cartelas. O relatório deve exibir os dois quantitativos.

O rateio deve usar unidades monetárias inteiras (centavos) ou decimal exato, nunca ponto flutuante binário. A soma das cotas deve ser igual ao total reservado, sem perda nem criação de valor. O resíduo deve ser tratado por regra determinística documentada, não por ordem de chegada das mensagens nem pela ordem de processamento concorrente.

## A.6. Continuidade e exclusões

- Ganhar Quadra não elimina a cartela de Linha, Dupla Linha, Bingo principal ou Acumulado/Top Bola.
- Ganhar Linha não elimina a cartela das etapas seguintes.
- Ganhar Dupla Linha não elimina a cartela do Bingo principal.
- Ganhar Bingo principal elimina somente aquela cartela da disputa do Bingo Consolação.
- O jogador mantém outras cartelas elegíveis, mesmo que uma de suas cartelas tenha vencido o Bingo principal.
- A Consolação não altera nem reabre a faixa do Bingo principal.
- O Acumulado/Top Bola é derivado somente do Bingo principal e não da Consolação.

## A.7. Máquina de estados e encerramento revisados

O motor deve controlar estado individual por faixa, em vez de depender de uma única condição booleana de "premiação concluída":

- Quadra: aberta, conquistada ou encerrada sem ganhador.
- Linha: aberta, conquistada ou encerrada sem ganhador.
- Dupla Linha: aberta, conquistada ou encerrada sem ganhador.
- Bingo principal: aberto, conquistado ou encerrado sem ganhador.
- Bingo Consolação: bloqueada até o Bingo principal; depois aberta, conquistada ou encerrada sem ganhador.
- Acumulado/Top Bola: não elegível, elegível aguardando liquidação ou preservado para próxima rodada, conforme resultado do Bingo principal e política financeira.

Após o Bingo principal, a rodada não pode ser encerrada antes da apuração da Consolação, quando habilitada. A rodada encerra quando todas as faixas habilitadas tiverem sido concluídas ou encerradas por limite, e os eventos/lançamentos correspondentes estiverem persistidos. Se o Bingo principal sair na bola 90, não há bola posterior para Consolação; registrar Consolação sem ganhador por limite. Falha de conexão de jogador não encerra a rodada.

## A.8. Ajustes obrigatórios no algoritmo

Após cada bola confirmada, o servidor avalia todas as cartelas elegíveis no mesmo corte para cada faixa ainda aberta. Deve capturar candidatos simultâneos por faixa antes de encerrar qualquer faixa. Para Bingo Consolação, considerar somente bolas com sequência estritamente maior que a sequência do Bingo principal e excluir as cartelas vencedoras do Bingo principal. O Acumulado/Top Bola é calculado uma única vez a partir da sequência do Bingo principal.

A transação deve persistir bola, transições de estado, todos os vencedores simultâneos, elegibilidade do acumulado, eventos de auditoria e outbox. O envio WebSocket ocorre somente depois do commit. Chaves de idempotência impedem duplicidade após retry/reinício.

## A.9. Casos adicionais de homologação

| ID | Cenário | Resultado esperado |
|---|---|---|
| PR-021 | Quadra em 3×5 | Quatro cantos definidos são exigidos |
| PR-022 | Quadra em 3×9 | Mesma cartela lógica e mesmo resultado do 3×5; espaços vazios ignorados |
| PR-023 | Empate de Quadra | Todas as cartelas que completarem na mesma bola são vencedoras |
| PR-024 | Quadra seguida de Linha/Dupla Linha/Bingo | Cartela continua elegível |
| PR-025 | Bingo principal único e Consolação posterior | Sorteio continua e próxima cartela completa recebe Consolação |
| PR-026 | Empate no Bingo principal | Todos os empatados ganham; todas as cartelas vencedoras saem da Consolação |
| PR-027 | Consolação empatada | Todas as cartelas que completarem na mesma bola posterior recebem Consolação |
| PR-028 | Mesmo jogador com outra cartela | Outra cartela elegível pode disputar Consolação |
| PR-029 | Bingo principal na bola 40 | Todos os vencedores simultâneos são elegíveis ao Top Bola |
| PR-030 | Bingo principal na bola 41 | Top Bola não é pago e acumulado é preservado |
| PR-031 | Consolação dentro do limite Top Bola, mas Bingo principal após limite | Consolação não habilita acumulado |
| PR-032 | Empate em qualquer faixa | Valor integral da faixa dividido igualmente conforme unidade aprovada |
| PR-033 | Bingo principal na bola 90 | Consolação encerrada sem ganhador por falta de bolas posteriores |
| PR-034 | Reprocessamento após reinício | Não duplica vencedores, rateios, saldo ou publicações |

## A.10. Decisões ainda pendentes

1. Mapeamento formal dos quatro números da Quadra, compatível com 3×5 e 3×9.
2. Unidade de rateio definida: jogador distinto; implementar consolidação por jogador sem apagar o detalhe das cartelas vencedoras.
3. Regra determinística para distribuir centavos residuais.
4. Valor/percentual de cada faixa, contribuição e saldo inicial do acumulado.
5. Destino do valor da Consolação quando a rodada termina sem ganhador.
6. Tratamento de cancelamento/estorno após a inclusão da cartela e antes/depois do início da rodada.
7. Confirmação de que o mesmo jogador pode receber Bingo principal com uma cartela e Consolação com outra — regra funcional implementada neste adendo como permitida, sujeita a política comercial apenas se houver decisão contrária.

## A.11. Prevalência e compatibilidade

Este adendo amplia o catálogo anterior: Quadra e Bingo Consolação são agora modalidades obrigatórias da especificação. O antigo Acumulado Extra passa a ser denominado **Acumulado / Top Bola**. "Dupla Linha" e "Duplo Loto" são aliases da mesma faixa. A referência anterior que descrevia apenas Uma Linha, Duas Linhas, Bingo e Acumulado deve ser lida com estas ampliações.

Nenhuma alteração desta especificação autoriza produção, movimentação financeira real ou conexão ao banco legado. Permanecem válidas as restrições de uso exclusivo do Neon novo autorizado, documentação em português do Brasil na branch `development`, preservação dos dados existentes e **PRODUCTION: HOLD**.


## 17. Decisão normativa complementar — premiações padrão e especiais por rodada (20/12/2026)

Esta seção registra a decisão mais recente do responsável e prevalece sobre qualquer trecho anterior que trate Quadra, Dupla-Linha, Duplo Loto ou Bingo Consolação como premiação automaticamente habilitada em todas as rodadas.

### 17.1 Premiações padrão de todas as rodadas

Toda rodada deve iniciar sua configuração com estas premiações padrão habilitadas:

1. **Linha:** primeira cartela elegível a completar uma linha horizontal inteira (cinco números).
2. **Bingo:** primeira cartela elegível a completar os quinze números da cartela; é o Bingo principal.
3. **Acumulado:** premiação vinculada ao Bingo principal, sujeita ao limite de bolas configurado para a rodada. O valor de referência atualmente definido é até a 40ª bola, inclusive; a elegibilidade pertence aos vencedores do Bingo principal, nunca ao Bingo Consolação.

A configuração padrão deve ser materializada e congelada na configuração versionada da rodada. Não depender de valores implícitos do código nem de configuração global mutável após o início.

### 17.2 Premiações especiais opcionais por rodada

As modalidades abaixo são especiais e **não ficam habilitadas automaticamente em todas as rodadas**. O administrador/operador autorizado deve selecioná-las na configuração de uma rodada previamente determinada/agendada, antes de seu início:

- **Quadra:** completar os quatro cantos definidos na seção 17.3.
- **Dupla-Linha:** completar duas linhas horizontais inteiras na mesma cartela (dez números). “Dupla-Linha” é o nome oficial da modalidade; “Duplo Loto” somente poderá ser tratado como alias de apresentação/catálogo, sem gerar prêmio duplicado.
- **Bingo Consolação:** primeira cartela elegível a completar os quinze números após o corte em que o Bingo principal foi definido, conforme a regra de continuidade e exclusão dos cartões vencedores do principal.

Cada rodada deve persistir explicitamente quais modalidades especiais estão habilitadas, sua configuração e a versão da regra. Se não estiver habilitada, a etapa não será apurada nem impedirá o encerramento da rodada. A habilitação deve ocorrer antes do início; não é permitido ativar ou desativar retroativamente uma modalidade após a primeira bola.

### 17.3 Definição aprovada dos quatro cantos da Quadra

A Quadra considera como seus quatro cantos os seguintes números ocupados da cartela lógica:

- primeiro número ocupado da primeira linha;
- último número ocupado da primeira linha;
- primeiro número ocupado da terceira linha;
- último número ocupado da terceira linha.

A cartela somente conquista Quadra quando os quatro números estiverem marcados pelo histórico de bolas persistidas. A definição é lógica e independente da apresentação visual: aplica-se igualmente aos formatos 3×5 e 3×9. No formato 3×9, espaços vazios não são cantos e nunca podem ser considerados números. O gerador/validador deve persistir ou derivar sem ambiguidade as quatro posições lógicas, e testes devem provar equivalência entre as duas apresentações.

### 17.4 Regras de progressão e coexistência

- Linha, Bingo e Acumulado compõem a configuração padrão de toda rodada.
- Quadra, Dupla-Linha e Bingo Consolação somente são apurados quando habilitados naquela rodada.
- Ganhar Quadra, Linha ou Dupla-Linha não elimina cartela nem jogador de qualquer etapa posterior.
- Bingo Consolação só pode ser apurado quando habilitado e depois de definido o Bingo principal. Os cartões que venceram o Bingo principal são excluídos da disputa da Consolação; outros cartões do mesmo jogador continuam elegíveis.
- O sorteio continua após o Bingo principal somente quando a Consolação estiver habilitada e ainda puder ser decidida. Se não estiver habilitada, aplica-se o encerramento normal após persistência do Bingo principal e do Acumulado elegível.
- O Acumulado/Top Bola permanece vinculado exclusivamente ao Bingo principal e ao limite configurado na rodada.
- Empates no mesmo corte continuam sujeitos ao reconhecimento de todos os vencedores; rateio por jogador distinto, registrando todas as cartelas vencedoras, conforme decisão já confirmada.

### 17.5 Critérios adicionais de aceite

| ID | Cenário | Resultado esperado |
|---|---|---|
| PR-035 | Criar rodada padrão | Linha, Bingo e Acumulado habilitados por padrão |
| PR-036 | Rodada sem especiais | Quadra, Dupla-Linha e Consolação não são apuradas |
| PR-037 | Rodada especial | Somente modalidades especiais selecionadas antes do início são apuradas |
| PR-038 | Alterar especiais após primeira bola | Operação recusada e auditada |
| PR-039 | Quadra em cartela 3×5 | Avalia primeiro/último ocupados das linhas 1 e 3 |
| PR-040 | Quadra em cartela 3×9 | Mesmos quatro números lógicos; espaços vazios ignorados |
| PR-041 | Dupla-Linha habilitada | Reconhece duas linhas completas sem duplicar com alias Duplo Loto |
| PR-042 | Consolação desabilitada | Bingo principal pode encerrar a rodada sem sorteio adicional |
| PR-043 | Consolação habilitada | Continua o sorteio após o Bingo principal para apurar a etapa especial |

**Estado:** regra de configuração por rodada e geometria da Quadra aprovadas e implementadas; migrations e testes automatizados exercitados no CI. E2E e homologação integrada permanecem pendentes. PRODUCTION: HOLD.


## 18. Implementação validada — configuração por rodada, Quadra e Consolação (20/12/2026)

A implementação foi integrada à branch `platform/online-foundation` pelo PR #3, commit `ce611669ce4c4bceeeeb0132d421a910963fe35d`. A branch documental `development` registra a evidência e o estado real.

### 18.1 Implementado

- Configuração de premiações criada junto da rodada, com versão, ator e instante UTC.
- Linha e Bingo principal permanecem etapas padrão; Acumulado permanece modalidade padrão com limite de referência de 40 bolas.
- Quadra, Dupla-Linha e Bingo Consolação podem ser selecionadas antes do sorteio.
- A configuração fica congelada na primeira bola; alteração posterior é recusada pelo repositório e protegida no PostgreSQL.
- Etapas normais persistidas conforme configuração: `UMA_LINHA`, `CARTELA_CHEIA` e, quando habilitadas, `QUADRA` e `DUAS_LINHAS`.
- Quadra usa as posições lógicas 0, 4, 10 e 14 da visão compacta 3×5, equivalentes ao primeiro/último número ocupado das linhas 1 e 3 da matriz 3×9.
- Bingo Consolação, quando habilitado, aguarda a bola imediatamente posterior ao corte do Bingo principal; exclui todas as cartelas vencedoras do Bingo principal, mas não as demais cartelas do mesmo jogador.
- A Consolação encerra com todos os vencedores simultâneos do corte seguinte ou sem vencedor. Se o Bingo principal ocorrer na 90ª bola, a Consolação encerra sem vencedor.
- A rodada só é concluída depois da Consolação, quando habilitada.
- Endpoint operador: `PUT /api/v1/rodadas/{rodadaId}/premiacao`.

### 18.2 Persistência e compatibilidade

- Migration nova: `020_configuracao_premiacao_rodada.sql`.
- Migration 007 e demais migrations históricas não foram editadas.
- Configurações existentes recebem backfill padrão; rodadas que já possuíam `DUAS_LINHAS` preservam essa etapa no backfill.
- As constraints novas aceitam o catálogo expandido e preservam ordens históricas, sem reescrever etapas ou ganhadores.
- O teste de migrations aplica cada arquivo uma única vez por banco descartável, com histórico e advisory lock, evitando reexecução concorrente de DDL.
- Nenhum DDL/DML foi aplicado ao Neon persistente ou a bancos legados.

### 18.3 Evidência de CI

- PR: #3 — integrado em `platform/online-foundation`.
- CI: run **392**, ID `50639003796`, commit testado `9cb7b2593d3d23171b909f9ff3fe9ce54498800d`.
- Persistência PostgreSQL: **59 aprovados, 0 falhas, 0 ignorados**.
- Domínio: **41 aprovados, 0 falhas, 0 ignorados**.
- API HTTP: **18 aprovados, 0 falhas, 0 ignorados**.
- Total: **118/118**, sem falhas ou testes ignorados.
- Compilações: **0 warnings e 0 errors**.
- Backup e restauração PostgreSQL 18: **SUCCESS**.

### 18.4 Limites ainda não homologados

A implementação acima não representa liquidação financeira. A elegibilidade do Acumulado/Top Bola já está persistida por rodada, com os estados ELEGIVEL, PRESERVADO e SEM_BINGO, contagem de cartelas vencedoras e jogadores distintos, evento de auditoria e outbox. O limite é fixo em 40 bolas inclusive e não pode ser alterado pelo operador. Permanecem pendentes o histórico de saldo transportado, política de contribuição, rateio monetário por jogador distinto e regra determinística de resíduos. Nenhum valor, crédito ou pagamento foi inventado.

**Estado:** camada de configuração, Quadra, Dupla-Linha e fluxo de Consolação implementados e validados pelo CI 392. Acumulado/Top Bola e liquidação permanecem em evolução. **PRODUCTION: HOLD.**


## 19. Implementação validada — Acumulado/Top Bola auditável (20/12/2026)

### 19.1 Regra de negócio preservada

O Acumulado é padrão em todas as rodadas e está vinculado exclusivamente ao Bingo principal. O limite permanece **fixo em 40 bolas, inclusive**. A configuração de Quadra, Dupla-Linha e Bingo Consolação por rodada não altera esse limite. O operador não recebe campo para modificar o limite.

### 19.2 Persistência

A migration `021_resultado_acumulado_rodada.sql` cria registro único e imutável por rodada com:
- resultado: `ELEGIVEL`, `PRESERVADO` ou `SEM_BINGO`;
- bola e sequência determinantes;
- limite aplicado (40);
- quantidade de cartelas vencedoras;
- quantidade de jogadores distintos;
- instante UTC;
- referência à bola persistida.

O registro é derivado somente dos ganhadores da etapa `CARTELA_CHEIA` principal. O Bingo Consolação não pode criar nem alterar o resultado do Acumulado. Empates são registrados integralmente; múltiplas cartelas de um mesmo jogador são contadas separadamente como cartelas, mas o quantitativo de jogadores é distinto.

### 19.3 Estados

| Condição | Resultado | Efeito |
|---|---|---|
| Bingo principal até a bola 40 | ELEGIVEL | Ganhadores principais elegíveis ao Acumulado/Top Bola |
| Bingo principal da bola 41 em diante | PRESERVADO | Acumulado não é liberado nesta rodada |
| 90 bolas sem Bingo principal | SEM_BINGO | Acumulado permanece preservado |

A gravação do resultado, evento de auditoria e outbox ocorre na mesma transação da apuração. A inserção é idempotente por rodada. O backfill recupera apenas resultados reconstruíveis dos ganhadores já persistidos; não inventa saldo.

### 19.4 Correção de escopo — limite fixo

A implementação inicial chegou a expor o limite como configurável. Essa possibilidade foi removida antes da integração final. A regra vigente é fixa em 40 bolas, conforme a regra de negócio aprovada. O domínio valida o valor persistido e a API não permite alterá-lo.

### 19.5 Evidências de CI

**PR #4 — Acumulado/Top Bola**
- Merge commit: `2a3b73cd0e20b16d976755bd331c608fd232d4d6`.
- CI 398, run `50640194459`.
- Persistência: 64/64; domínio: 42/42; API HTTP: 18/18.
- Total: 124/124; zero falhas/ignorados; builds 0 warnings/0 errors; backup/restauração PostgreSQL 18 SUCCESS.

**PR #5 — limite fixo em 40**
- Merge commit: `472dcb392a9b43fb8603b8971e6d7d868d19f95a`.
- CI 400, run `50640527178`.
- Persistência: 63/63; domínio: 42/42; API HTTP: 18/18.
- Total: 123/123; zero falhas/ignorados; builds 0 warnings/0 errors; backup/restauração PostgreSQL 18 SUCCESS.

### 19.6 Limites restantes

Ainda não há saldo monetário, contribuição por rodada, carteira, crédito, pagamento, rateio de valor ou distribuição de resíduos. O registro atual prova elegibilidade e preservação, não liquidação. O painel ainda precisa expor esse resultado. A migration 021 foi validada em PostgreSQL 18 descartável; não foi aplicada ao Neon persistente. **PRODUCTION: HOLD.**


## 20. Exposição do Acumulado nos painéis — implementação integrada (20/12/2026)

O resultado do Acumulado/Top Bola passou a ser consultável pelo jogador e pelo painel público, sem divulgar nomes, identificadores ou dados pessoais dos ganhadores desse resultado.

- `RepositorioApuracaoPostgreSQL.ObterResultadoAcumuladoAsync` consulta o registro imutável por rodada.
- `GET /api/v1/rodadas/{rodadaId}/premiacoes` retorna as etapas e o resultado do Acumulado para participante autorizado.
- O painel público inclui `acumulado` na resposta da rodada pública.
- A interface apresenta o Acumulado como premiação padrão mesmo antes do resultado existir.
- Quando apurado, apresenta ELEGIVEL, PRESERVADO ou SEM_BINGO, limite fixo 40, sequência, cartelas vencedoras e jogadores distintos.
- Quadra e Bingo Consolação possuem nomes de apresentação no painel.

### Evidência

- PR #6 integrado; merge commit `bf9f8d25dd2d6383b160f0482a156f7682a8b15d`.
- CI servidor run 402, ID `50641057580`: persistência 63/63, domínio 42/42, API HTTP 18/18; total 123/123; zero falhas/ignorados; builds 0 warnings/0 errors; backup/restauração PostgreSQL 18 SUCCESS.
- Workflow Web React run 65, ID `50641057602`: testes e compilação SUCCESS.

**Limite:** o painel público ainda atualiza por consulta periódica; a sincronização WebSocket e a homologação de recuperação/reconexão permanecem pendentes. A implementação não habilita pagamentos. **PRODUCTION: HOLD.**


## 21. Recuperação e idempotência da Consolação — testes integrados (20/12/2026)

PR #7 integrado à branch `platform/online-foundation`, merge commit `255fbc45da42cc138802dd56c8016820af7bd5bc`.

Cenários executados:
- Após o Bingo principal, uma nova instância de `RepositorioSorteioPostgreSQL` retoma a rodada a partir do estado persistido e processa a bola seguinte da Consolação.
- Reprocessar a mesma bola com a mesma chave idempotente não duplica ganhadores da Consolação.
- Bingo principal na bola 90: a Consolação é persistida como `SEM_GANHADOR`, sem exigir bola 91, e a rodada é concluída.
- Bingo principal na bola 90 deixa o Acumulado como `PRESERVADO`.
- Jogador recebe HTTP 403 ao tentar configurar modalidades especiais, reservadas ao operador.

**CI 404**, run `50641421366`:
- Persistência PostgreSQL: 64/64.
- Domínio: 42/42.
- API HTTP: 19/19.
- Total: **125/125**, zero falhas/ignorados.
- Builds: 0 warnings/0 errors.
- Backup/restauração PostgreSQL 18: SUCCESS.

A validação simula recuperação por nova instância de repositório sobre o mesmo banco de testes; ainda não substitui teste de reinício real do processo/contêiner, falha abrupta e reconexão WebSocket em ambiente de homologação. **PRODUCTION: HOLD.**


## 22. Painel público em tempo real — SignalR integrado (20/12/2026)

PR #8 integrado à branch `platform/online-foundation`, merge commit `d26ef1fdd14845f253771e16ea42cf06a99fb896`.

### Canal público

- Hub: `/hubs/painel-publico`.
- Conexão anônima permitida somente neste Hub de leitura pública.
- Método `InscreverRodada(rodadaId)` valida no servidor que a rodada pertence a uma sala `PUBLICA`.
- Grupo SignalR: `painel-publico:{rodadaId}`.
- Eventos públicos permitidos: `BOLA_SORTEADA`, `ETAPA_PREMIACAO_CONCLUIDA`, `ACUMULADO_RESULTADO_APURADO`, `ESTADO_RODADA_ALTERADO` e `RODADA_CONCLUIDA`.
- A notificação contém somente identificador da mensagem, rodada, tipo de evento e instante UTC; não transporta payload de jogador, identificadores pessoais ou conteúdo integral da Outbox.
- O Hub privado `/hubs/bingo` permanece autenticado e continua enviando eventos completos somente a usuários associados.

### Cliente e recuperação

- Painel React conecta ao Hub público, inscreve-se na rodada e atualiza o estado via endpoint HTTP após cada notificação.
- Reconexão automática reinscreve a conexão no grupo e busca novamente o estado completo.
- Consulta HTTP periódica a cada 15 segundos permanece como contingência quando SignalR não está disponível.
- A associação ao grupo é perdida automaticamente no encerramento da conexão; a reinscrição exige nova validação de sala pública.

### Evidência

- CI servidor run 406, ID `50642048559`: persistência 64/64, domínio 42/42, API HTTP 20/20; **126/126**, zero falhas/ignorados, builds 0 warnings/0 errors, backup/restauração PostgreSQL 18 SUCCESS.
- Workflow Web React run 67, ID `50642048576`: testes e build SUCCESS.

### Limite da validação

A CI validou compilação, testes existentes e negociação HTTP anônima do Hub. Ainda falta teste E2E com cliente SignalR real para confirmar entrega da notificação, inscrição em sala pública, rejeição de sala privada, queda de conexão, reconexão e recuperação por cursor. **PRODUCTION: HOLD.**


## 23. Testes E2E SignalR — Long Polling, WebSocket real e correção de dependência (20/12/2026)

### PR #9 — isolamento e entrega via cliente SignalR

- Merge commit: `bcaca82a495ce2ebad19beeb0d936c1c13cb4a51`.
- Cliente SignalR real via Long Polling no TestServer.
- Inscrição em grupo de rodada pública e recebimento da notificação.
- Inscrição em rodada não autorizada rejeitada.
- Validação de que a notificação não contém identificador de jogador.
- CI 409, run `50642734551`: persistência 64/64, domínio 42/42, HTTP 22/22; **128/128**, zero falhas/ignorados, builds 0 warnings/0 errors, backup/restauração SUCCESS.

### PR #10 — transporte WebSocket real

- Merge commit: `3365932b8053b6f284ac935d9dd3c6099b1320bc`.
- Teste sobe Kestrel em porta local efêmera.
- Cliente SignalR configurado exclusivamente com `HttpTransportType.WebSockets`; Long Polling não é fallback.
- Inscrição pública, envio ao grupo e recebimento confirmados.
- CI 412, run `50643179858`: persistência 64/64, domínio 42/42, HTTP 23/23; **129/129**, zero falhas/ignorados, builds 0 warnings/0 errors, backup/restauração SUCCESS.

### Correção de segurança da dependência SignalR

O pacote de testes `Microsoft.AspNetCore.SignalR.Client` foi atualizado de 10.0.0 para **10.0.13** após o CI identificar aviso de alta severidade associado ao CVE-2026-70159 / GHSA-334f-vvp4-7g6p. A versão corrigida 10.0.13 removeu o aviso no CI 409/412. Não ignorar esse alerta nem reduzir o nível de auditoria de dependências.

### Limites restantes

O teste WebSocket confirma o Hub e o envio por grupo com Kestrel real. Ainda falta testar o ciclo completo Outbox → publicador → grupo, filtro de eventos em sala privada, queda abrupta, reconexão automática/reinscrição e recuperação por cursor. **PRODUCTION: HOLD.**


## 24. Configuração de modalidades especiais no painel do operador (20/12/2026)

PR #11 integrado à branch `platform/online-foundation`, merge commit `b0b163f27e70460f0a0fe233778d38dea444bf65`.

O operador agora pode consultar e configurar, por rodada, as modalidades especiais:
- Quadra;
- Dupla-Linha;
- Bingo Consolação.

Linha, Bingo principal e Acumulado permanecem premiações padrão; o Acumulado mantém limite fixo de 40 bolas. As modalidades especiais começam desabilitadas e são salvas antes do início do sorteio.

O endpoint GET autenticado devolve a configuração e o indicador de congelamento. O PUT salva as três opções. O servidor bloqueia alterações após início/congelamento; a interface desabilita os controles nesse estado. Jogadores não podem consultar nem alterar a configuração administrativa (HTTP 403).

### Evidência

- CI servidor run 415, ID `50643660992`: persistência 64/64, domínio 42/42, HTTP 24/24; **130/130**, zero falhas/ignorados, builds 0 warnings/0 errors, backup/restauração PostgreSQL 18 SUCCESS.
- Workflow Web React run 70, ID `50643761863`: testes e build SUCCESS.

A entrega implementa a configuração e a interface. Ainda é necessária homologação funcional com operador real, ciclo completo de criação/agendamento/início da rodada e verificação de congelamento no ambiente de homologação. **PRODUCTION: HOLD.**


## 25. Whitelist de eventos para o painel público — testes (20/12/2026)

PR #12 integrado à branch `platform/online-foundation`, merge commit `6706afd4b7c5b5cfdff21241f72a56ae8a866217`.

A lista de eventos permitidos foi centralizada em `HubPainelPublico.EventoVisivelNoPainel` e reutilizada pelo publicador da Outbox.

**Permitidos:** `BOLA_SORTEADA`, `ETAPA_PREMIACAO_CONCLUIDA`, `ACUMULADO_RESULTADO_APURADO`, `ESTADO_RODADA_ALTERADO`, `RODADA_CONCLUIDA`.

**Bloqueados nos painéis públicos:** eventos de marcação manual, autenticação e auditoria administrativa. O painel recebe somente notificação mínima, sem payload da Outbox e sem dados pessoais.

**CI 417**, run `50643994138`: persistência 64/64, domínio 42/42, API HTTP 32/32; **138/138**, zero falhas/ignorados, builds 0 warnings/0 errors, backup/restauração PostgreSQL 18 SUCCESS.

**Limite:** testes unitários validam a whitelist e testes SignalR validam o grupo; o ciclo real de leitura da Outbox, seleção de destinatários, filtro de sala pública e publicação ainda requer teste integrado completo. **PRODUCTION: HOLD.**


## 26. Fluxo integrado Outbox → SignalR → WebSocket público (20/12/2026)

PR #13 integrado à branch `platform/online-foundation`, merge commit `7a77f35d2610cf277ecfd72c3587ff9d9f164d61`.

Teste integrado com PostgreSQL 18 descartável:
1. Cria sala pública e rodada persistidas.
2. Associa dois jogadores ativos.
3. Sobe Kestrel com Hub público e instância real de `PublicadorOutboxSignalR`.
4. Cliente conecta exclusivamente por WebSocket e inscreve-se na rodada.
5. O motor persiste a bola e a mensagem Outbox na transação.
6. O publicador reserva a mensagem, valida que a rodada pertence a sala pública e envia `PainelAtualizado` ao grupo.
7. Cliente recebe rodada e tipo de evento, sem payload integral ou identificador de jogador.
8. O teste confirma que a mensagem Outbox foi marcada como publicada.

**CI 419**, run `50644558591`:
- Persistência PostgreSQL: 65/65.
- Domínio: 42/42.
- API HTTP: 32/32.
- Total: **139/139**, zero falhas/ignorados.
- Builds: 0 warnings/0 errors.
- Backup/restauração PostgreSQL 18: SUCCESS.

**Limite restante:** o fluxo público foi comprovado com evento real. Ainda falta cenário negativo integrado que force associação de teste ao grupo de uma rodada privada e prove que o publicador não emite notificação, além de reconexão/cursor e falha abrupta. **PRODUCTION: HOLD.**


## 27. Isolamento negativo Outbox — sala privada (20/12/2026)

PR #14 integrado à branch `platform/online-foundation`, merge commit `431e70d85b5335f20819dc20033d04622b362797`.

O teste integrado estendeu o cenário Outbox/SignalR:
- cria uma rodada privada e persiste uma bola, gerando evento Outbox real;
- associa artificialmente a conexão de teste ao grupo com nome da rodada privada, simulando uma associação indevida;
- aguarda o publicador processar e marcar a mensagem como publicada;
- confirma que nenhuma notificação da rodada privada chegou ao cliente do Hub público;
- confirma que a rodada privada não é classificada como pública.

A mensagem privada continua sendo processada para o canal privado de participantes; somente a publicação pública é bloqueada.

**CI 423**, run `50645284684`:
- Persistência PostgreSQL: 65/65.
- Domínio: 42/42.
- API HTTP: 32/32.
- Total: **139/139**, zero falhas/ignorados.
- Builds: 0 warnings/0 errors.
- Backup/restauração PostgreSQL 18: SUCCESS.

O comentário de domínio também foi corrigido para registrar que o limite do Acumulado é fixo em 40 bolas. **PRODUCTION: HOLD.**


## 28. Reconexão SignalR após reinício do host (20/12/2026)

PR #15 integrado à branch `platform/online-foundation`, merge commit `4f1a8ad9c7176c02eb91e7ea23d6062eafbb2d87`.

O teste automatizado:
1. inicia um host Kestrel e cliente SignalR com transporte exclusivamente WebSocket;
2. conecta e inscreve o cliente em uma rodada pública;
3. encerra e descarta o primeiro host;
4. inicia um segundo host na mesma porta;
5. aguarda a reconexão automática do cliente;
6. executa novamente `InscreverRodada` no evento `Reconnected`;
7. publica uma notificação no novo grupo e confirma o recebimento.

**CI 425**, run `50645582264`:
- Persistência PostgreSQL: 65/65.
- Domínio: 42/42.
- API HTTP: 33/33.
- Total: **140/140**, zero falhas/ignorados.
- Builds: 0 warnings/0 errors.
- Backup/restauração PostgreSQL 18: SUCCESS.

**Limite:** o teste valida parada/descartamento e recriação do host, reconexão e reinscrição. Ainda falta simular kill abrupto do processo/contêiner e comprovar recuperação do estado de negócio pelo endpoint/cursor após mensagens perdidas. **PRODUCTION: HOLD.**


## 21. Validação automatizada posterior — 20/12/2026

A evolução do agendamento, a consulta geral paginada e a proteção do início do sorteio foram validadas em execuções distintas, sem integração entre branches:

- Servidor CI `50664358349`, commit `40acaf1dea47d54c0946fa711d1644cecc362237`: SUCCESS; integração PostgreSQL 71/71, domínio 42/42, HTTP API 33/33; total 146/146, zero falhas e zero ignorados.
- Compilações de persistência, API e testes: zero warnings e zero errors.
- Backup/restauração PostgreSQL 18: SUCCESS.
- A transição explícita para SORTEANDO e a primeira bola direta a partir de ABERTA exigem dois participantes distintos e ativos. O teste dedicado cobre zero, um e dois participantes.
- Web CI `50664000131`, commit `84b5f5e4fc547692a4cacfbf189bac8e56bdd974`: SUCCESS; 11/11 testes web e build TypeScript/Vite aprovados. A interface consulta a lista ao abrir e atualiza após criar, reagendar e cancelar.
- Web CI `50663959001`, commit `b6a775b64c99780df2ebff1a53286ab20450ea9d`: SUCCESS; 11/11 testes web e build aprovados, incluindo testes de filtros, paginação, token e erros HTTP.

**Limites:** esses resultados validam CI em ambientes descartáveis. Não são E2E de navegador contra um provedor OIDC real, não homologam fuso/DST em todos os dispositivos, não transportam saldo do acumulado entre rodadas e não habilitam liquidação financeira. Neon persistente permanece sem alterações. **PRODUCTION: HOLD.**
