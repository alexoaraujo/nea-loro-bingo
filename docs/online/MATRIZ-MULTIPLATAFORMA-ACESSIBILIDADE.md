# Matriz multiplataforma e acessibilidade — NEA Loto Bingo

## Estado atual

- CI web usa Playwright com Chromium headless.
- E2E existente cobre agendamento, filtros de data/hora, paginação, criação, reagendamento e cancelamento.
- Novos E2E de acessibilidade/responsividade adicionam auditoria axe-core WCAG 2.1 A/AA, navegação por teclado/foco visível e viewports 320, 375, 768 e 1280 CSS px. Resultado permanece PENDENTE até o workflow terminar.
- Nenhum dispositivo físico foi certificado nesta etapa.

## Matriz de execução

| Plataforma | Navegador | Tipo de validação | Estado |
|---|---|---|---|
| Windows 11 | Edge estável | Desktop, teclado, zoom, leitor de tela | Pendente |
| Windows 11 | Chrome estável | Desktop, teclado, zoom | Pendente |
| Windows 11 | Firefox estável | Desktop e teclado | Pendente |
| macOS atual | Safari | Desktop, VoiceOver | Pendente |
| macOS atual | Chrome | Desktop | Pendente |
| Linux atual | Chrome/Chromium | Desktop e teclado | CI headless parcial |
| Linux atual | Firefox | Desktop | Pendente |
| Android atual | Chrome | Telefone físico, toque, rotação, TalkBack | Pendente |
| iOS atual | Safari | iPhone físico, VoiceOver, rotação | Pendente |
| iPadOS atual | Safari | Tablet físico, VoiceOver, rotação | Pendente |
| Tablet Android | Chrome | Tablet físico, toque, rotação | Pendente |
| Smart TV compatível | Navegador nativo | Painel público, foco remoto, legibilidade | Pendente |

## Critérios funcionais e visuais

- Layout sem rolagem horizontal indevida em larguras de 320, 375, 768 e 1280 CSS px.
- Zoom do navegador em 200% e reflow em 400%, sem perda de conteúdo ou ação.
- Orientação retrato/paisagem sem sobreposição de controles.
- Controles acionáveis por teclado, ordem de foco lógica, foco visível e sem armadilhas.
- Nomes acessíveis para botões, campos, estados e notificações dinâmicas.
- Mensagens de erro e sucesso anunciadas por tecnologia assistiva.
- Contraste de texto e componentes conforme WCAG 2.1 AA; não depender somente de cor.
- Alvos de toque confortáveis em dispositivos móveis; verificar WCAG 2.2 AA quando o critério for aplicável.
- Leitores de tela: NVDA/Firefox ou Edge, VoiceOver/Safari e TalkBack/Chrome.
- Painel público: legibilidade à distância, alto contraste, escala de texto e navegação sem toque.

## Evidência por dispositivo

Registrar para cada execução:
- fabricante/modelo, sistema e versão;
- navegador e versão;
- resolução, escala e orientação;
- leitor de tela/tecnologia assistiva e versão;
- build/commit testado;
- casos executados, resultados, vídeos/capturas e defeitos abertos.

## Regra de certificação

CI headless e emulação de viewport são evidências automatizadas úteis, mas não substituem dispositivos reais. Não declarar multiplataforma homologado até completar a matriz aplicável e corrigir defeitos críticos/altos. Production permanece HOLD.


## Revalidação automatizada — 2026-12-23

A primeira execução axe-core/Playwright encontrou:
- contraste insuficiente em textos auxiliares de agendamento (impacto serious);
- overflow horizontal em pelo menos um viewport do conjunto mobile/tablet/desktop.

Correções aplicadas na branch técnica PR #21: escurecimento de texto auxiliar, filtros em coluna até 900 px, grid de formulário adaptável, landmark \`main\`, e teste de teclado/foco visível. O workflow atualizado [51243056134](https://github.com/alexoaraujo/nea-loto-bingo/actions/runs/51243056134) está pendente na última consulta. Portanto, as correções ainda não são consideradas aprovadas.
