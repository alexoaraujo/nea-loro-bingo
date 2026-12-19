# Relatório de revisão e correções — NEA Loto Bingo Online

Data: 19/12/2026  
Branch: `platform/online-foundation`  
Idioma: português do Brasil

## Escopo revisado

- Estado da branch e execuções recentes do GitHub Actions.
- Documentação de descoberta, índice, pendências e README do servidor/web.
- Inicialização da API, políticas de autorização e testes HTTP.
- Publicação SignalR e recuperação de eventos.
- Persistência de salas e trilha de auditoria.
- Isolamento do projeto Neon novo.

## Correções realizadas

1. **Documentação web contraditória:** o README dizia que o painel de auditoria existia e, ao mesmo tempo, que não existia. Agora distingue o painel disponível (marcações manuais e reivindicações) do painel administrativo completo e dos relatórios ainda pendentes.
2. **Comentário do publicador SignalR:** corrigido para refletir a entrega a usuários ativos associados à rodada. A implementação não utiliza grupos SignalR por rodada.
3. **Documentação de descoberta desatualizada:** preservada a fotografia histórica da Fase 01 e acrescentada uma seção de atualização com os módulos e resultados de CI posteriores.
4. **Índice documental:** atualizado para separar descoberta parcial de implementação posterior.
5. **Falhas históricas de CI:** runs 224 e 225 agora constam como corrigidos pelos runs 226 e 227, sem pendência falsa.
6. **Auditoria de salas:** alteração de estado não registrava ator nem transição. Criada a migration 011, exigência do claim `sub` na rota e gravação transacional do estado anterior, estado novo, ator e data em `eventos_sala`. O teste de inativação verifica o evento e que não há duplicação.

## Evidências verificadas antes da migration 011

- Servidor run 227: 33 testes PostgreSQL + 25 domínio + 6 HTTP = 64/64.
- Web run 60: CI concluído com sucesso após a correção documental.
- Web run 59: 3/3 testes e build com 66 módulos.
- Projeto Neon `nea-loto-bingo-online`, branch `main`: inspeção somente leitura retornou schema `public` sem tabelas de aplicação e sem escrita observada.
- Branch de trabalho sem proteção; nenhuma PR aberta; `main` não alterada.

## Verificações pendentes após a migration 011

- Aguardar CI do servidor que compila e executa a migration 011 e o endpoint de consulta.
- Confirmar que os testes de auditoria transacional e de autorização do endpoint passam.
- Inspecionar a migration 011 no PostgreSQL efêmero, via CI.
- Executar teste E2E de mudança de estado de sala com identidade OIDC real.
- Criar endpoint de consulta de auditoria de salas, com acesso exclusivo de Auditor/Administrador.
- Avaliar trilha append-only e privilégios mínimos no banco Neon.

## Riscos ainda abertos

- OIDC real ainda não foi homologado; testes HTTP utilizam esquema de autenticação controlado pelo projeto de testes.
- SignalR ainda não foi validado em transporte real com reconexão e perda de rede.
- Painel público usa polling de três segundos; não existe Hub público.
- Outbox ainda necessita dead-letter, métricas e alertas.
- Neon continua vazio; migrations 001–011 não foram aplicadas.
- Exportação de auditoria, cadeia de hashes, backups/restauração e homologação multiplataforma continuam pendentes.
- Branch `platform/online-foundation` está sem proteção.

## Decisão operacional

**PRODUCTION: HOLD.** Nenhuma implantação, promoção para `main`, aplicação de migration no Neon ou conexão com bancos legados está autorizada por este relatório.


### Execução de CI após a migration 011 — run 234

- Run **50545250419**: **SUCCESS**.
- PostgreSQL: 33/33; domínio: 25/25; API HTTP: 6/6.
- Total: **64/64**.
- O teste confirma que a inativação bloqueada por rodada ativa não deixa evento de auditoria residual (rollback integral); quando permitida, registra uma única transição com o ator autenticado.
- Runs 230 e 231 falharam por incompatibilidade temporária na atualização da assinatura do método. Foram corrigidos antes do run 232; run 232 e run 234 passaram.


### Consulta da auditoria e autorização — run 239

- Run **50545345634**: **SUCCESS**.
- PostgreSQL: 33/33; domínio: 25/25; API HTTP: 7/7.
- Total: **65/65**.
- O novo endpoint de consulta de eventos de sala foi compilado e o teste HTTP confirmou que Jogador recebe 403.
- O teste de integração consulta a trilha persistida e confirma ator e estados anterior/novo.


### Idempotência da auditoria de salas — run 240

- Run **50545458529**: **SUCCESS**.
- PostgreSQL: 33/33; domínio: 25/25; API HTTP: 7/7.
- Total: **65/65**.
- Teste confirma que uma tentativa de inativação recusada não grava evento; uma alteração permitida grava ator e transição; repetir o estado final não duplica evento.
