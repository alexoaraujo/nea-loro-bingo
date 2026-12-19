# Catálogo de layouts e componentes — MVP LOTO 90

Data: 2026-12-19  
Estado: **PROPOSTA UX/UI — NÃO IMPLEMENTADA**  
Modalidade: `GAME_LOTO_90`  
Cartela: `CARD_15_G3X5`

## 1. Princípios visuais

- Design responsivo desktop, tablet e mobile.
- Acessibilidade por teclado, leitores de tela, contraste e foco visível.
- Tema claro/escuro com tokens semânticos.
- Não usar cor isoladamente para indicar estado.
- Painel público sem dados pessoais.
- Interface de jogo separada de administração e auditoria.
- Componentes não carregam regras autoritativas; servidor valida sorteio e vitória.

## 2. Layouts por papel

### Administrador
- Navegação lateral: Visão geral, Usuários, Salas, Modalidades, Regras, Auditoria e Configurações.
- Área principal com indicadores operacionais, salas ativas, eventos recentes e alertas.
- Formulários versionados para regras; publicação cria nova versão, nunca altera regras de rodada em andamento.

### Operador
- Cabeçalho com sala, sessão, rodada e estado.
- Painel central com bola atual e comando de próxima bola (sujeito a autorização).
- Histórico das bolas em ordem de sorteio.
- Lista de participantes e estado da rodada.
- Controles de pausa/retomada/cancelamento apenas quando transições forem formalizadas.

### Jogador
- Cabeçalho com sala/rodada e conectividade.
- Cartela em primeiro plano.
- Bola atual e histórico compacto.
- Estado de sincronização e aviso de reconexão.
- Ação de reivindicar vitória somente quando política for aprovada.

### Painel público / TV
- Número atual em destaque.
- Histórico de bolas.
- Estado da rodada e identificação da sala.
- Modo somente leitura; sem dados privados ou ações administrativas.

### Auditor
- Timeline imutável por sequência.
- Filtros por rodada, ator, tipo e intervalo.
- Detalhe de evento, hash anterior/atual e resultado de verificação.
- Exportação controlada, com trilha de acesso.

## 3. Componente Cartela15

Composição:
- `BingoCard15`: contêiner acessível da cartela.
- `CardGroup`: agrupa cinco posições; três instâncias.
- `CardPosition`: posição individual e número.
- `CardMarkIndicator`: indica número confirmado como sorteado.
- `CardAccessibilitySummary`: descrição textual das posições e marcações.

Representação de protótipo: três grupos de cinco, 15 posições. O arranjo visual (três fileiras ou outra apresentação) permanece configurável até validar equivalência/decisão visual. Grupo é agrupamento visual/estrutural, não padrão vencedor.

Estados visuais:
- normal;
- número sorteado;
- foco/seleção acessível;
- indisponível;
- sincronização pendente;
- estado de erro recuperável.

Não inferir vitória a partir de quatro marcas no grupo. Marcação é projeção de eventos persistidos pelo servidor.

## 4. Componentes de sorteio

- `CurrentBallDisplay`: número atual, anunciado por tecnologia assistiva.
- `BallHistoryStrip`: histórico cronológico de bolas.
- `NumberBoard90`: grade 1..90, marca somente eventos confirmados.
- `RoundStatusBadge`: estado da rodada com texto e ícone.
- `RealtimeConnectionStatus`: conectado, reconectando, sincronizando, offline.
- `DrawActionPanel`: comandos do operador com confirmação e feedback de idempotência.

## 5. Componentes de apuração e auditoria

- `WinnerClaimPanel`: reivindicação, sem declarar vencedor localmente.
- `WinnerValidationResult`: decisão emitida pelo servidor.
- `AwardSummary`: premiação simbólica/não monetária.
- `RoundEventTimeline`: sequência de eventos.
- `AuditIntegrityIndicator`: resultado de verificação da cadeia de hashes.

## 6. Design tokens iniciais

- `--color-surface`, `--color-surface-raised`, `--color-text`, `--color-muted`.
- `--color-primary`, `--color-success`, `--color-warning`, `--color-danger`.
- `--radius-card`, `--radius-control`, `--space-1..8`.
- Tipografia com escala fluida e números tabulares para bolas.
- Foco com contorno de alto contraste e não dependente de sombra.

Valores concretos e identidade visual final serão definidos com protótipo validado.

## 7. Critérios de aceite UX

- Cartela exibe exatamente 15 posições em 3 grupos de 5.
- Layout se adapta a 320 px até telas desktop/TV suportadas.
- Histórico preserva ordem e distingue bola atual das anteriores.
- Cliente não cria nem confirma sorteios.
- Estado offline/reconectando é explícito.
- Leitor de tela recebe atualizações sem anúncios excessivos.
- Painel público não expõe identidade privada.
- Testes visuais e E2E serão executados na fase de cliente.
