# AUD-02 — Auditoria das interfaces, responsividade e acessibilidade

Data: 19/12/2026  
Projeto: NEA Loto Bingo Online  
Branch: `platform/online-foundation`  
Idioma: português do Brasil  
Estado: **IMPLEMENTAÇÃO WEB EXISTENTE; HOMOLOGAÇÃO VISUAL E ACESSÍVEL PENDENTE**

## 1. Escopo

Auditoria estática da aplicação React/TypeScript e das telas existentes. Esta revisão lê o código e as folhas de estilo; não substitui testes em navegador, dispositivos físicos, leitores de tela ou testes de usabilidade.

## 2. Inventário encontrado

| Arquivo | Responsabilidade identificada | Situação |
|---|---|---|
| `App.tsx` | Autenticação, identidade, perfil, sala/rodada, cartelas, histórico e marcações | Implementado |
| `PainelOperador.tsx` | Salas, rodadas, transições, participantes, distribuição e sorteio | Implementado |
| `PainelSalasJogador.tsx` | Descoberta de salas/rodadas e entrada do jogador | Implementado |
| `PainelPublico.tsx` | Exibição pública somente leitura | Implementado; atualização por consulta periódica |
| `PainelAuditoria.tsx` | Consulta de solicitações de marcação e reivindicações | Implementado com escopo limitado |
| `estilos.css` | Layout, grades, estados, cores e pontos de quebra | Implementado |

## 3. Cartela e acompanhamento

A tela do jogador oferece alternância explícita entre 3×9 e 3×5. O código apresenta grupos acessíveis, identificadores de posição e rótulos dinâmicos para números marcados ou solicitações de validação. A marcação oficial vem do servidor.

A função `obterLinhasCompactas` exige 15 números e projeta a lista em três linhas de cinco. Os testes atuais dessa função cobrem:
- preservação dos 15 números em três grupos;
- rejeição de quantidade diferente de 15;
- chave estável de coordenada.

A projeção compacta não é uma segunda cartela nem deve alterar a identidade dos números.

## 4. Responsividade identificada no CSS

Pontos de quebra encontrados:
- 900 px para reorganização do painel público;
- 760 px para grades e formulários;
- 520 px para painel público;
- 430 px para grade de bolas e resumo do jogador.

Grades identificadas:
- cartela 3×9;
- cartela compacta 3×5;
- grade de bolas 1–90;
- lista de cartelas adaptável;
- etapas e ganhadores;
- formulários do operador.

**Limite:** breakpoints e regras CSS não comprovam que a experiência seja adequada em todos os aparelhos. Ainda é necessário medir largura mínima, rolagem horizontal, áreas de toque, zoom, orientação e densidade de informação.

## 5. Acessibilidade identificada

Evidências positivas no código:
- grupos com nomes acessíveis para cartelas e histórico;
- mensagens de erro com `role="alert"`;
- estados e feedback com `role="status"`;
- rótulos dinâmicos para posições da cartela;
- alternador de apresentação com nome acessível.

Pendências:
- auditoria de todos os campos para associação explícita entre rótulo e controle;
- navegação integral por teclado e ordem de foco;
- foco visível em todos os componentes;
- contraste medido para texto, estados e controles;
- anúncios de atualização sem excesso de mensagens;
- verificação com leitor de tela;
- zoom de 200% e reflow em 320 CSS px;
- áreas de toque em celulares;
- teste de preferência por movimento reduzido.

Não declarar conformidade WCAG sem execução de testes automatizados e manuais.

## 6. Tempo real e painel público

O jogador possui estado de conexão, indicação de reconexão e ação para sincronizar. A aplicação usa SignalR para usuários autenticados e recuperação por cursor.

O painel público atualiza por consulta periódica de três segundos e ainda não utiliza Hub público. Esse comportamento deve permanecer somente leitura e não expor identidade, identificadores internos de usuários ou dados de operador.

## 7. Cobertura de testes encontrada

A árvore atual contém teste unitário da projeção compacta 3×5 com três casos. O CI web documentado executa três testes e build.

Ainda faltam:
- testes de componentes React;
- testes de teclado e acessibilidade;
- testes de estados de carregamento/erro/vazio;
- testes de reconexão e replay no navegador;
- E2E de login OIDC real;
- E2E de operador, jogador e painel público;
- validação em Windows, Linux, macOS, Android, iOS, tablets e TVs compatíveis.

## 8. Critérios de aceite AUD-02

| ID | Critério | Evidência exigida |
|---|---|---|
| UI-001 | 3×5 e 3×9 mostram os mesmos 15 números | Teste de componente e comparação de dados |
| UI-002 | Nenhuma marcação oficial nasce no cliente | Teste de API e inspeção de rede |
| UI-003 | Layout funcional em 320 px | E2E com viewport e evidência visual |
| UI-004 | Layout funcional em tablet/desktop | E2E em viewports representativos |
| UI-005 | Sem rolagem horizontal indevida | Teste de reflow |
| UI-006 | Teclado alcança todos os comandos | Teste automatizado e manual |
| UI-007 | Leitor de tela identifica cartela e bolas | Teste manual documentado |
| UI-008 | Contraste atende WCAG 2.2 AA | Relatório de ferramenta e revisão manual |
| UI-009 | Reconexão recupera eventos sem duplicação | E2E com interrupção de rede |
| UI-010 | Painel público não revela dados privados | Teste HTTP e inspeção de payload |
| UI-011 | PWA instala e atualiza corretamente | Teste nos navegadores suportados |
| UI-012 | Operador não executa ações sem autorização | Teste de API 401/403 e E2E |

## 9. Próximas ações

1. Criar testes de componente para a cartela e seus dois formatos.
2. Corrigir campos sem rótulo explícito e padronizar foco visível.
3. Adicionar testes de viewport 320, 360, 390, 768, 1024 e 1440 px.
4. Implementar E2E de operador, jogador e painel público.
5. Testar reconexão SignalR com perda de rede e replay.
6. Validar acessibilidade com leitor de tela e ferramentas automatizadas.
7. Executar homologação em aparelhos reais antes de retirar as pendências.

## 10. Segurança e estado de implantação

- Não habilitar painel público com dados pessoais.
- Não armazenar APIs ou Hub no cache offline do service worker.
- Não habilitar OIDC sem provedor real homologado.
- Não promover para `main`.
- **PRODUCTION: HOLD.**

## 11. Resultado

A aplicação possui telas reais para jogador, operador, auditor e público, além de layouts 3×5 e 3×9 e CSS responsivo. O estado atual é de implementação funcional inicial, não de homologação multiplataforma ou certificação de acessibilidade. O painel público ainda utiliza consulta periódica e os testes web existentes são insuficientes para certificar a experiência completa.
