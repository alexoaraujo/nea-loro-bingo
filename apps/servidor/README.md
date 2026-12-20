# Servidor do NEA Loto Bingo Online

Código do servidor em .NET 10. Todo o conteúdo e as mensagens da aplicação devem permanecer em português do Brasil, preservando nomes técnicos de protocolos e bibliotecas.

> **Aviso de divergência entre branches:** este documento acompanha a linha de implementação mais avançada em `platform/online-foundation`. A branch `development` está divergente (235 commits à frente em `platform/online-foundation` e 35 commits exclusivos em `development`, a partir da base comum identificada). Na consulta de `development`, migrations 012–019 e o script `Seguranca/01_papeis_e_grants_neon.sql` não foram encontrados. Não presuma que todos os módulos e migrations descritos abaixo estejam presentes na branch `development`; a aprovação CI 65/65 da run 338 vale somente para o código dessa branch. A integração está bloqueada até reconciliação e nova validação.

## Módulos

- `NeaLotoBingo.Dominio`: regras puras de sorteio LOTO 90, cartela lógica tradicional 3x9 (15 números) e projeção compacta 3x5 da mesma cartela, vínculo cartela/jogador/rodada, marcação automática, padrões tradicionais de premiação e máquina de estados.
- `NeaLotoBingo.Persistencia.PostgreSQL`: persistência Npgsql, gravação atômica de bolas e chaves idempotentes, Outbox transacional e trilha de eventos/transições de rodadas.
- `NeaLotoBingo.Api`: API ASP.NET Core, OIDC/JWT, políticas RBAC, endpoint de identidade, Hub SignalR autenticado e verificações operacionais.
- `NeaLotoBingo.Dominio.Testes`: testes unitários do domínio.
- `NeaLotoBingo.Persistencia.Testes`: testes de integração com PostgreSQL efêmero no GitHub Actions.
- `NeaLotoBingo.Api.Testes`: testes HTTP de autenticação, acesso anônimo e separação de papéis.

## Sorteio e persistência

A cartela tradicional possui matriz 3x9, cinco números por linha, um a três números por coluna nas faixas 1–9, 10–19, 20–29, 30–39, 40–49, 50–59, 60–69, 70–79 e 80–90. A apresentação 3x5 é derivada das mesmas posições por linha. O gerador usa fonte criptograficamente segura (`RandomNumberGenerator`). O catálogo tradicional reconhece uma linha, duas linhas e cartela cheia. A persistência bloqueia a linha da rodada com `SELECT ... FOR UPDATE`, valida estado, sequência e unicidade do número, grava a bola, a chave idempotente e a mensagem `BOLA_SORTEADA` na Outbox dentro da mesma transação. O evento só é retornado após o commit.

A persistência usa `READ COMMITTED` com bloqueio explícito da rodada. Os testes concorrentes verificam 24 solicitações na mesma rodada e dez associações em rodadas distintas de uma sala com capacidade cinco. A entrega da Outbox é pelo menos uma vez; o consumidor deverá deduplicar por identificador de mensagem.

## Identidade e tempo real

A API valida tokens JWT por OIDC com validação de emissor, audiência, assinatura e expiração. A configuração é feita por `NEA_OIDC_AUTHORITY`, `NEA_OIDC_AUDIENCE` e `NEA_OIDC_ROLE_CLAIM_TYPE`. Os papéis previstos são `administrador`, `operador`, `jogador` e `auditor`. A política de fallback exige autenticação em novas rotas, salvo declaração explícita de acesso anônimo.

- `GET /api/v1/identidade`: retorna identidade autenticada e papéis do token.
- `/hubs/bingo`: Hub SignalR autenticado; o identificador SignalR deriva do claim OIDC `sub`.
- `POST /api/v1/rodadas/{rodadaId}/participantes`: administrador/operador associa um jogador à rodada.
- `POST /api/v1/rodadas/{rodadaId}/participantes/entrada`: jogador entra em sala pública antes da abertura, respeitando capacidade.
- `POST /api/v1/rodadas/{rodadaId}/participantes/revogacoes`: administrador/operador revoga a participação.
- `POST /api/v1/rodadas/{rodadaId}/cartelas`: operador distribui cartela gerada no servidor para participante ativo, antes da abertura.
- `GET /api/v1/rodadas/{rodadaId}/minhas-cartelas`: jogador consulta somente suas próprias cartelas.
- `PUT /api/v1/jogadores/meu-perfil`: cria/atualiza o nome público do jogador autenticado.
- `GET /api/v1/jogadores/meu-perfil`: consulta o próprio perfil pelo claim `sub`.
- `GET /api/v1/rodadas/{rodadaId}/premiacoes`: jogador participante consulta etapas tradicionais e ganhadores simultâneos.
- `GET /api/v1/painel-publico/rodadas/{rodadaId}`: painel anônimo de sala pública, sem `sub`, IDs de usuários ou referências de operador.
- `GET /api/v1/auditoria/rodadas/{rodadaId}/marcacoes-manuais`: consulta restrita a Auditor/Administrador, com até 500 solicitações e sem chaves de idempotência.
- `GET /api/v1/auditoria/rodadas/{rodadaId}/reivindicacoes`: consulta restrita das reivindicações confirmadas/rejeitadas.
- `GET /api/v1/operacao/outbox/resumo` e `/api/v1/operacao/outbox/falhas-permanentes`: consulta operacional somente leitura, restrita a Administrador.
- `POST` e `GET /api/v1/operacao/outbox/{mensagemId}/reativacoes`: reativação com justificativa e consulta da trilha imutável, restritas a Administrador.
- `POST /api/v1/rodadas/{rodadaId}/cartelas/{cartelaId}/marcacoes`: registra solicitação manual; o servidor valida propriedade, participação, número da cartela e bola já sorteada.
- `POST /api/v1/rodadas/{rodadaId}/cartelas/{cartelaId}/reivindicacoes`: confirma somente ganhador já registrado pela apuração automática; reivindicações não criam ganhadores.
- `POST /api/v1/salas`, `GET /api/v1/salas`, `GET /api/v1/salas/{salaId}/rodadas`: criação e listagem de salas/rodadas por visibilidade.
- `POST /api/v1/salas/{salaId}/rodadas`: operador cria rodada em sala ativa.
- `PUT /api/v1/salas/{salaId}/estado`: operador ativa/inativa sala; inativação exige ausência de rodadas não terminais.
- `POST /api/v1/rodadas/{rodadaId}/transicoes`: operador executa transição validada.
- `POST /api/v1/rodadas/{rodadaId}/sorteio/proxima`: operador solicita próxima bola, persistida e apurada antes da resposta.
- `GET /api/v1/rodadas/{rodadaId}/eventos?aposSequencia=0&limite=100`: recupera a trilha persistida após a sequência informada; respeita participação e papéis privilegiados.

A trilha `eventos_rodada` registra em sequência única transições e bolas sorteadas. O endpoint de recuperação permite buscar eventos perdidos por cursor após reconexão. O publicador da Outbox consulta participantes ativos no PostgreSQL e entrega eventos com `Clients.Users`, sem grupo público de rodada. A capacidade da sala é aplicada transacionalmente ao associar jogadores. A apuração tradicional (uma linha, duas linhas e cartela cheia) ocorre na mesma transação da bola. A rodada é concluída automaticamente após CARTELA_CHEIA ou após 90 bolas sem ganhador. Todos os cartões vencedores no mesmo corte são persistidos e publicados pela Outbox antes da confirmação de entrega. A revogação impede novas entregas consultadas após sua gravação; uma mensagem já em trânsito pode completar. Quando não há participantes, o publicador libera a reserva sem consumir tentativas e agenda nova disponibilidade em cinco segundos. As marcações das cartelas são calculadas no servidor por junção entre as posições da cartela e as bolas persistidas da mesma rodada; não são aceitas marcações enviadas pelo navegador. A entrega é pelo menos uma vez; clientes devem deduplicar pelo identificador do evento e reconciliar sequências. O tenant OIDC real e os testes com tokens reais ainda permanecem pendentes. Consulte [Identidade, autorização e comunicação em tempo real](../../docs/online/IDENTIDADE-E-AUTORIZACAO-OIDC.md).

## Migrações

- `001_fundacao_sorteio.sql`: rodadas, bolas sorteadas e chaves idempotentes.
- `002_outbox_transacional.sql`: mensagens transacionais.
- `003_reserva_outbox.sql`: reserva temporária de mensagens por publicador.
- `004_auditoria_rodada.sql`: eventos sequenciais e auditáveis de rodada.
- `005_participantes_rodada.sql`: associação e revogação auditável de participantes.
- `006_jogadores_cartelas.sql`: perfis básicos de jogadores e cartelas 3x9 com coordenadas, projetadas em 3x5.
- `007_apuracao_tradicional.sql`: etapas de premiação e ganhadores simultâneos.
- `008_salas.sql`: salas públicas/privadas e vínculo com rodadas.
- `009_marcacao_manual_auditavel.sql`: auditoria idempotente de solicitações de marcação manual.
- `010_reivindicacoes_ganhador.sql`: auditoria de reivindicações sem permitir forjar ganhadores.
- `011_auditoria_salas.sql`: trilha de alterações de estado das salas.
- `012_integridade_marcacao_manual.sql`: bola da marcação vinculada à mesma rodada.
- `013_integridade_rodada_idempotencia_cartela.sql`: chave idempotente vinculada à bola da mesma rodada e revalidação de cartelas.
- `014_integridade_proprietario_cartela.sql`: propriedade da cartela exigida em marcações, reivindicações e ganhadores.
- `015_integridade_bola_sequencia_resultado.sql`: número e sequência vinculados à bola persistida.
- `016_imutabilidade_registros_auditaveis.sql`: trilhas append-only e proteção das etapas encerradas.
- `017_indices_consultas_auditoria.sql`: remove índice redundante e otimiza listagens cronológicas de auditoria.
- `018_politica_retentativa_outbox.sql`: adiciona backoff exponencial, disponibilidade futura e estado terminal de falha permanente.
- `019_reprocessamento_auditavel_outbox.sql`: adiciona reativação administrativa, contador de tentativas por ciclo e trilha imutável.

O bootstrap mínimo está em `NeaLotoBingo.Persistencia.PostgreSQL/Seguranca/00_bootstrap_proprietario_neon.sql` e deve ser executado antes das migrations. O Neon já possui `nea_loto_owner` como administrador/login proprietário do banco; esse papel deve ser preservado. O proprietário de objetos é `nea_loto_schema_owner` (NOLOGIN). Aplicar as migrations 001–019 assumindo `SET ROLE nea_loto_schema_owner`; depois executar `01_papeis_e_grants_neon.sql`, que configura runtime, audit_reader e migrator. A sequência completa com essa separação de nomes foi aprovada no CI 368 (run ID `50628053816`, SHA `7ae6503f2e8ec18d0c238c4b4e85f9ccdfa5c1b2`) e revalidada no CI 371 (run ID `50628233350`, SHA `c138e88864355b5e54309fc4b1eb0cf7018be11a`): 52 testes PostgreSQL, 36 de domínio e 18 HTTP, sem falhas ou ignorados. O administrador CREATEROLE de teste não era SUPERUSER; migrations e grants foram executados sob os papéis previstos. O CI 371 também comprovou que o administrador `nea_loto_owner` permanece LOGIN/CREATEROLE e que os papéis de aplicação não recebem associação a ele. Nenhuma migration ou script foi aplicado no Neon. O administrador executor precisa ser proprietário do schema e ter `ADMIN OPTION` sobre `nea_loto_schema_owner`; os scripts habilitam `SET ROLE` sem herança permanente. Consulte [Guia de bootstrap e privilégios PostgreSQL](../../docs/online/GUIA-BOOTSTRAP-E-PRIVILEGIOS-POSTGRESQL.md). Não conectar ao SQL Server legado, ao Neon do projeto `sorteio` ou ao clone `dbbingo`.

## Testes

Com SDK .NET 10 instalado:

```bash
dotnet test apps/servidor/NeaLotoBingo.Dominio.Testes/NeaLotoBingo.Dominio.Testes.csproj
NEA_TEST_DATABASE_URL="Host=localhost;Database=nea_loto_bingo_teste;Username=postgres;Password=postgres" NEA_SECURITY_TEST_DATABASE_URL="Host=localhost;Port=5433;Database=nea_security_teste;Username=postgres;Password=postgres" dotnet test apps/servidor/NeaLotoBingo.Persistencia.Testes/NeaLotoBingo.Persistencia.Testes.csproj
dotnet test apps/servidor/NeaLotoBingo.Api.Testes/NeaLotoBingo.Api.Testes.csproj
```

O workflow `.github/workflows/servidor-dotnet.yml` executa compilação, testes unitários, integração PostgreSQL, testes HTTP e validação de backup/restauração sintéticos. Na branch `development`, a execução 50573018781 (run 338), commit `cd26c959ce67eed794a36326d1e961192466b182`, aprovou 33 testes PostgreSQL + 25 de domínio + 7 HTTP = **65/65**. Na branch `platform/online-foundation`, o CI 357 (run ID `50627398738`), commit `16063d29446373a9e77aaf7454d97acc463f0bad`, aprovou 52 testes PostgreSQL + 36 de domínio + 18 HTTP = **106/106**, zero falhas e zero ignorados; as compilações registraram zero avisos e zero erros. O teste de papéis foi executado em um segundo cluster PostgreSQL 18 descartável. Os artefatos foram publicados: `testes-servidor-dotnet` (ID `17366028525`) e `evidencia-backup-restauracao-postgresql` (ID `17365994440`). O backup/restore cobre massa sintética pequena, não o banco operacional completo. As execuções 338 e 357 pertencem a branches e SHAs distintos; não somar resultados nem inferir equivalência de cobertura.

## Backup e restauração

O workflow possui um job isolado de validação básica de pg_dump -Fc e pg_restore em PostgreSQL 18 descartável. O job registra SHA-256 e confere os dados sintéticos após restaurar em outro banco. A validação ainda não substitui política operacional de backup do Neon, definição de RPO/RTO, retenção externa ou ensaio autorizado no provedor. Consulte AUD-14 — Auditoria de backup e restauração PostgreSQL em ../../docs/online/AUDITORIA-BACKUP-E-RESTAURACAO-POSTGRESQL.md.

## Limites atuais

- OIDC/JWT e RBAC estão implementados e seis testes HTTP verificam 401/403 e acesso anônimo/autenticado. Ainda não há tenant OIDC real, login/callback/logout E2E ou validação com tokens reais.
- O Hub SignalR está autenticado; a Outbox publica bolas e etapas aos participantes ativos. Testes reais de transporte, reconexão, perda de rede e deduplicação no navegador permanecem pendentes; ainda não há grupos por sala.
- Outbox transacional, reserva, backoff exponencial e limite de tentativas com estado de falha permanente estão implementados na branch `platform/online-foundation`. A migration 018 ainda não foi aplicada ao Neon. A consulta administrativa de falhas permanentes, resumo e reativação com justificativa/trilha imutável estão implementados na branch; painel visual, métricas exportadas, alertas e aprovação em dupla ainda faltam.
- As migrations 001–019 foram testadas em PostgreSQL 18 descartável; o CI 357 também aplicou a cadeia como `nea_loto_owner` no banco de segurança temporário. Nenhuma migration ou papel foi aplicado ao Neon persistente.
- A cartela 3x9 e sua projeção 3x5 estão implementadas; a equivalência visual com o legado não foi certificada e exige teste em dispositivos reais.
- Distribuição, consulta e marcação automática estão implementadas. Solicitação manual é auditada e validada pelo servidor; reivindicação de prêmio só confirma ganhador já apurado automaticamente.
- Salas públicas/privadas, entrada voluntária, capacidade transacional, criação de rodadas e inativação segura estão implementadas. Alterações de estado de sala registram ator, estado anterior/novo e data em `eventos_sala`, na mesma transação; Auditor/Administrador podem consultar essa trilha pelo endpoint de auditoria de salas.
- A apuração tradicional de uma linha, duas linhas e cartela cheia é transacional. A rodada encerra automaticamente após cartela cheia ou após 90 bolas sem ganhador.
- Painéis de jogador, operador, auditor e exibição pública estão implementados; testes E2E de navegador, acessibilidade e validação em TV/dispositivos reais permanecem pendentes.
- Exportação de auditoria, cadeia de hashes, relatórios gerenciais, moderação avançada e fluxo formal de contestação ainda faltam.
- Backup/restauração, observabilidade avançada, SLO, RTO/RPO e homologação multiplataforma permanecem pendentes.

**PRODUCTION: HOLD.** A aprovação do CI não certifica integração com Neon, segurança ponta a ponta, operação ou homologação.
