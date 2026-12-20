# Servidor do NEA Loto Bingo Online

Código do servidor em .NET 10. Todo o conteúdo e as mensagens da aplicação devem permanecer em português do Brasil, preservando nomes técnicos de protocolos e bibliotecas.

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

O script de papéis e privilégios está em `NeaLotoBingo.Persistencia.PostgreSQL/Seguranca/01_papeis_e_grants_neon.sql`; foi testado no CI, mas ainda não aplicado ao Neon. As migrations 001–019 também não foram aplicadas ao Neon. Os testes usam exclusivamente um PostgreSQL 18 descartável do pipeline. Não conectar ao SQL Server legado, ao Neon do projeto `sorteio` ou ao clone `dbbingo`.

## Testes

Com SDK .NET 10 instalado:

```bash
dotnet test apps/servidor/NeaLotoBingo.Dominio.Testes/NeaLotoBingo.Dominio.Testes.csproj
NEA_TEST_DATABASE_URL="Host=localhost;Database=nea_loto_bingo_teste;Username=postgres;Password=postgres" dotnet test apps/servidor/NeaLotoBingo.Persistencia.Testes/NeaLotoBingo.Persistencia.Testes.csproj
dotnet test apps/servidor/NeaLotoBingo.Api.Testes/NeaLotoBingo.Api.Testes.csproj
```

O workflow `.github/workflows/servidor-dotnet.yml` executa compilação, testes unitários, integração PostgreSQL e testes HTTP. Última execução integral confirmada: CI 50572009578 (run 336) — 52 PostgreSQL + 36 domínio + 18 HTTP = **106/106**, sem avisos ou erros de compilação. Foram aprovados os testes de recuperação de reserva expirada, carga concorrente de 20 jogadores, retentativa exponencial, consulta operacional, reativação auditável da Outbox, recuperação paginada de eventos, negociação autenticada do SignalR, adiamento sem consumo de tentativas quando não há destinatários, HTTP 503 com banco indisponível e inicialização sem configuração de banco, mantendo saúde/identidade disponíveis e prontidão em 503. O job independente de backup/restauração PostgreSQL 18 também passou.

## Backup e restauração

O workflow possui um job isolado de validação básica de pg_dump -Fc e pg_restore em PostgreSQL 18 descartável. O job registra SHA-256 e confere os dados sintéticos após restaurar em outro banco. A validação ainda não substitui política operacional de backup do Neon, definição de RPO/RTO, retenção externa ou ensaio autorizado no provedor. Consulte AUD-14 — Auditoria de backup e restauração PostgreSQL em ../../docs/online/AUDITORIA-BACKUP-E-RESTAURACAO-POSTGRESQL.md.

## Limites atuais

- OIDC/JWT e RBAC estão implementados e seis testes HTTP verificam 401/403 e acesso anônimo/autenticado. Ainda não há tenant OIDC real, login/callback/logout E2E ou validação com tokens reais.
- O Hub SignalR está autenticado; a Outbox publica bolas e etapas aos participantes ativos. Testes reais de transporte, reconexão, perda de rede e deduplicação no navegador permanecem pendentes; ainda não há grupos por sala.
- Outbox transacional, reserva, backoff exponencial e limite de tentativas com estado de falha permanente estão implementados nesta linha `platform/online-foundation`; não presumir disponibilidade equivalente em `development` enquanto as branches permanecerem divergentes. A migration 018 ainda não foi aplicada ao Neon. A consulta administrativa de falhas permanentes, resumo e reativação com justificativa/trilha imutável estão implementados na branch; painel visual, métricas exportadas, alertas e aprovação em dupla ainda faltam.
- As migrations 001–019 estão versionadas nesta linha. A documentação histórica registra execuções de CI que validaram conjuntos progressivos de migrations em PostgreSQL descartável; antes de declarar todas as 001–019 aprovadas em uma única execução, deve-se vincular cada migration à execução/SHA correspondente. Nenhuma migration foi aplicada ao Neon novo. Os papéis mínimos do Neon ainda não foram criados.
- A cartela 3x9 e sua projeção 3x5 estão implementadas; a equivalência visual com o legado não foi certificada e exige teste em dispositivos reais.
- Distribuição, consulta e marcação automática estão implementadas. Solicitação manual é auditada e validada pelo servidor; reivindicação de prêmio só confirma ganhador já apurado automaticamente.
- Salas públicas/privadas, entrada voluntária, capacidade transacional, criação de rodadas e inativação segura estão implementadas. Alterações de estado de sala registram ator, estado anterior/novo e data em `eventos_sala`, na mesma transação; Auditor/Administrador podem consultar essa trilha pelo endpoint de auditoria de salas.
- A apuração tradicional de uma linha, duas linhas e cartela cheia é transacional. A rodada encerra automaticamente após cartela cheia ou após 90 bolas sem ganhador.
- Painéis de jogador, operador, auditor e exibição pública estão implementados; testes E2E de navegador, acessibilidade e validação em TV/dispositivos reais permanecem pendentes.
- Exportação de auditoria, cadeia de hashes, relatórios gerenciais, moderação avançada e fluxo formal de contestação ainda faltam.
- Backup/restauração, observabilidade avançada, SLO, RTO/RPO e homologação multiplataforma permanecem pendentes.

**PRODUCTION: HOLD.** A aprovação do CI não certifica integração com Neon, segurança ponta a ponta, operação ou homologação.


### Integridade das chaves compostas — revisão de 2026-12-20

A revisão estática identificou que as migrations 012 e 013 referenciam `bolas_sorteadas(rodada_id, id)` por chave estrangeira composta. A PK individual em `id` não atende à exigência do PostgreSQL de uma chave única sobre a lista exata de colunas referenciada. A migration 012 foi corrigida para criar previamente o índice único aditivo `uq_bolas_sorteadas_rodada_id` sobre `(rodada_id, id)`, antes de criar a FK. Correção commitada em `97c06ba905d18306e847ddd6b01c7fae75a2fd22`.

A correção foi revisada estaticamente, mas ainda **não foi executada** em PostgreSQL efêmero nem em banco persistente. A consulta de execuções GitHub Actions associadas ao SHA retornou lista vazia; portanto, não há aprovação de CI para este commit. Antes de homologar migrations, executar a cadeia 001–019 em PostgreSQL 18 descartável, incluindo teste de rollback e validação de constraints/índices. Nenhum Neon ou banco legado foi acessado.


### Revisão de dependências das chaves compostas — 2026-12-20

Uma primeira leitura isolada das migrations 001 e 012 sugeriu ausência de índice UNIQUE para `bolas_sorteadas(rodada_id, id)`. A revisão da cadeia completa identificou que a migration 007 já cria `uq_bolas_sorteadas_rodada_id` antes das migrations 012 e 013. Portanto, não havia falha de pré-condição nessa referência. Uma tentativa de adicionar o mesmo índice com `IF NOT EXISTS` na migration 012 foi removida por redundância. Commit de remoção: `b2dc122ee0fe1fbe975a0eb95e42816c8199330e`. A migration 012 permanece sem alteração funcional.

A verificação foi estática. A cadeia 001–019 ainda precisa ser executada em PostgreSQL 18 descartável para comprovar ordem, constraints, triggers, rollback e compatibilidade com o código. Não houve execução em banco persistente.
