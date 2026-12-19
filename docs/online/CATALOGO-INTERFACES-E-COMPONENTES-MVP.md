# Catálogo de telas e componentes — MVP LOTO de 90 bolas

Data: 19/12/2026  
Estado: **CATÁLOGO DE REFERÊNCIA — IMPLEMENTAÇÃO PARCIAL CONCLUÍDA; HOMOLOGAÇÃO PENDENTE**  
Modalidade: `GAME_LOTO_90`  
Cartela: `CARD_15_G3X5`

## 1. Princípios visuais

- Interface adaptável a computadores, tablets e celulares.
- Acessibilidade por teclado e leitores de tela, contraste adequado e foco visível.
- Temas claro e escuro com variáveis semânticas.
- A cor nunca será o único meio de indicar um estado.
- Painel público sem dados pessoais.
- Separação entre telas de jogo, administração e auditoria.
- Componentes de interface não são autoridade para validar sorteio ou vitória; essa validação pertence ao servidor.

## 2. Telas por perfil

### Administrador
- Menu lateral: Visão geral, Usuários, Salas, Modalidades, Regras, Auditoria e Configurações.
- Área principal com indicadores operacionais, salas ativas, eventos recentes e alertas.
- Formulários de regras versionadas. Publicar uma regra cria nova versão; nunca altera as regras de uma rodada em andamento.

### Operador
- Cabeçalho com sala, sessão, rodada e situação.
- Área central com a bola atual e comando para sortear a próxima bola, sujeito à autorização.
- Histórico das bolas na ordem do sorteio.
- Lista de participantes e situação da rodada.
- Controles de pausa, retomada e cancelamento somente após formalização das transições.

### Jogador
- Cabeçalho com sala, rodada e situação da conexão.
- Cartela em destaque.
- Bola atual e histórico compacto.
- Estado de sincronização e aviso de reconexão.
- Ação para reivindicar vitória somente depois de aprovada a política.

### Painel público / televisão
- Número atual em destaque.
- Histórico de bolas.
- Situação da rodada e identificação da sala.
- Somente leitura, sem dados privados ou comandos administrativos.

### Auditor
- Linha do tempo imutável por sequência.
- Filtros por rodada, ator, tipo e intervalo.
- Detalhes do evento, hash anterior e atual e resultado da verificação.
- Exportação controlada, com registro de acesso.

## 3. Componente Cartela15

Composição proposta:
- `BingoCard15`: contêiner acessível da cartela.
- `CardGroup`: agrupa cinco posições; três grupos.
- `CardPosition`: posição individual e número.
- `CardMarkIndicator`: indica número confirmado como sorteado.
- `CardAccessibilitySummary`: descrição textual das posições e marcações.

Protótipo: três grupos de cinco, totalizando 15 posições. A disposição visual (três fileiras ou outra apresentação) permanece configurável até que a equivalência ou decisão visual seja aprovada. O agrupamento não é um padrão vencedor.

Estados visuais:
- normal;
- número sorteado;
- foco/seleção acessível;
- indisponível;
- sincronização pendente;
- erro recuperável.

Não inferir vitória a partir de quatro marcações no grupo. A marcação é uma projeção dos eventos persistidos pelo servidor.

## 4. Componentes do sorteio

- `CurrentBallDisplay`: número atual, anunciado por tecnologia assistiva.
- `BallHistoryStrip`: histórico cronológico das bolas.
- `NumberBoard90`: grade de 1 a 90; marca somente eventos confirmados.
- `RoundStatusBadge`: situação da rodada com texto e ícone.
- `RealtimeConnectionStatus`: conectado, reconectando, sincronizando ou sem conexão.
- `DrawActionPanel`: comandos do operador com confirmação e retorno de idempotência.

## 5. Componentes de apuração e auditoria

- `WinnerClaimPanel`: recebe reivindicação, sem declarar vencedor localmente.
- `WinnerValidationResult`: decisão emitida pelo servidor.
- `AwardSummary`: resumo de premiação simbólica/não monetária.
- `RoundEventTimeline`: sequência de eventos da rodada.
- `AuditIntegrityIndicator`: resultado da verificação da cadeia de hashes.

## 6. Variáveis visuais iniciais

- `--color-surface`, `--color-surface-raised`, `--color-text`, `--color-muted`.
- `--color-primary`, `--color-success`, `--color-warning`, `--color-danger`.
- `--radius-card`, `--radius-control`, `--space-1..8`.
- Tipografia com escala adaptável e números tabulares para as bolas.
- Foco com contorno de alto contraste, sem depender de sombra.

Os valores concretos e a identidade visual serão definidos após validação do protótipo.

## 7. Critérios de aceite da interface

- A cartela apresenta exatamente 15 posições em três grupos de cinco.
- A tela adapta-se de 320 px a computadores e televisores compatíveis.
- O histórico preserva a ordem e distingue a bola atual das anteriores.
- O cliente não cria nem confirma sorteios.
- Os estados sem conexão e reconexão são explícitos.
- Leitores de tela recebem atualizações sem anúncios excessivos.
- O painel público não expõe identidade privada.
- Testes visuais e de ponta a ponta serão executados na fase de interface.


## 8. Atualização de implementação — 19/12/2026

A branch `platform/online-foundation` já contém telas React para autenticação, jogador, operador, auditoria e painel público, além da alternância entre cartela 3×9 e 3×5. A implementação real está inventariada em `AUDITORIA-INTERFACES-RESPONSIVIDADE-ACESSIBILIDADE.md`.

O painel público ainda utiliza consulta periódica de três segundos, sem Hub público. Os testes web existentes cobrem três casos da projeção compacta; testes de componente, E2E de navegador, leitores de tela, acessibilidade medida e homologação em dispositivos reais continuam pendentes.

Portanto, este catálogo deixa de representar uma proposta totalmente não implementada. Ele descreve o desenho funcional de referência; o estado de implementação e as lacunas de aceite devem ser lidos no relatório AUD-02.
