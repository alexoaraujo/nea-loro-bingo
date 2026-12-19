# Servidor do NEA Loto Bingo Online

Código do servidor em .NET 10. Todo o conteúdo e as mensagens da aplicação devem permanecer em português do Brasil, preservando nomes técnicos de protocolos e bibliotecas.

## Módulos

- `NeaLotoBingo.Dominio`: regras puras de sorteio LOTO 90, cartela lógica tradicional 3x9 (15 números) e projeção compacta 3x5 da mesma cartela, vínculo cartela/jogador/rodada, marcação automática, padrões tradicionais de premiação e máquina de estados.
- `NeaLotoBingo.Persistencia.PostgreSQL`: persistência Npgsql, gravação atômica de bolas e chaves idempotentes, Outbox transacional e trilha de eventos/transições de rodadas.
- `NeaLotoBingo.Api`: API ASP.NET Core, OIDC/JWT, políticas RBAC, endpoint de identidade, Hub SignalR autenticado e verificações operacionais.
- `NeaLotoBingo.Dominio.Testes`: testes unitários do domínio.
- `NeaLotoBingo.Persistencia.Testes`: testes de integração com PostgreSQL efêmero no GitHub Actions.

## Sorteio e persistência

A cartela tradicional possui matriz 3x9, cinco números por linha, um a três números por coluna nas faixas 1–9, 10–19, 20–29, 30–39, 40–49, 50–59, 60–69, 70–79 e 80–90. A apresentação 3x5 é derivada das mesmas posições por linha. O gerador usa fonte criptograficamente segura (`RandomNumberGenerator`). O catálogo tradicional reconhece uma linha, duas linhas e cartela cheia. A persistência bloqueia a linha da rodada com `SELECT ... FOR UPDATE`, valida estado, sequência e unicidade do número, grava a bola, a chave idempotente e a mensagem `BOLA_SORTEADA` na Outbox dentro da mesma transação. O evento só é retornado após o commit.

A persistência usa `READ COMMITTED` com bloqueio explícito da rodada. O teste concorrente verifica 24 solicitações para a mesma rodada. A entrega da Outbox é pelo menos uma vez; o consumidor deverá deduplicar por identificador de mensagem.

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
- `POST /api/v1/rodadas/{rodadaId}/cartelas/{cartelaId}/marcacoes`: registra solicitação manual; o servidor valida propriedade, participação, número da cartela e bola já sorteada.
- `POST /api/v1/rodadas/{rodadaId}/cartelas/{cartelaId}/reivindicacoes`: confirma somente ganhador já registrado pela apuração automática; reivindicações não criam ganhadores.
- `POST /api/v1/salas`, `GET /api/v1/salas`, `GET /api/v1/salas/{salaId}/rodadas`: criação e listagem de salas/rodadas por visibilidade.
- `POST /api/v1/salas/{salaId}/rodadas`: operador cria rodada em sala ativa.
- `PUT /api/v1/salas/{salaId}/estado`: operador ativa/inativa sala; inativação exige ausência de rodadas não terminais.
- `POST /api/v1/rodadas/{rodadaId}/transicoes`: operador executa transição validada.
- `POST /api/v1/rodadas/{rodadaId}/sorteio/proxima`: operador solicita próxima bola, persistida e apurada antes da resposta.
- `GET /api/v1/rodadas/{rodadaId}/eventos?aposSequencia=0&limite=100`: recupera a trilha persistida após a sequência informada; respeita participação e papéis privilegiados.

A trilha `eventos_rodada` registra em sequência única transições e bolas sorteadas. O endpoint de recuperação permite buscar eventos perdidos por cursor após reconexão. O publicador da Outbox consulta participantes ativos no PostgreSQL e entrega eventos com `Clients.Users`, sem grupo público de rodada. A capacidade da sala é aplicada transacionalmente ao associar jogadores. A apuração tradicional (uma linha, duas linhas e cartela cheia) ocorre na mesma transação da bola. A rodada é concluída automaticamente após CARTELA_CHEIA ou após 90 bolas sem ganhador. Todos os cartões vencedores no mesmo corte são persistidos e publicados pela Outbox antes da confirmação de entrega. A revogação impede novas entregas consultadas após sua gravação; uma mensagem já em trânsito pode completar. Quando não há participantes, a mensagem permanece pendente e é tentada novamente. As marcações das cartelas são calculadas no servidor por junção entre as posições da cartela e as bolas persistidas da mesma rodada; não são aceitas marcações enviadas pelo navegador. A entrega é pelo menos uma vez; clientes devem deduplicar pelo identificador do evento e reconciliar sequências. O tenant OIDC real e os testes com tokens reais ainda permanecem pendentes. Consulte [Identidade, autorização e comunicação em tempo real](../../docs/online/IDENTIDADE-E-AUTORIZACAO-OIDC.md).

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

As migrations ainda não foram aplicadas ao Neon. Os testes usam exclusivamente um PostgreSQL 18 descartável do pipeline. Não conectar ao SQL Server legado, ao Neon do projeto `sorteio` ou ao clone `dbbingo`.

## Testes

Com SDK .NET 10 instalado:

```bash
dotnet test apps/servidor/NeaLotoBingo.Dominio.Testes/NeaLotoBingo.Dominio.Testes.csproj
NEA_TEST_DATABASE_URL="Host=localhost;Database=nea_loto_bingo_teste;Username=postgres;Password=postgres" dotnet test apps/servidor/NeaLotoBingo.Persistencia.Testes/NeaLotoBingo.Persistencia.Testes.csproj
```

O workflow `.github/workflows/servidor-dotnet.yml` executa compilação, testes unitários e integração contra PostgreSQL efêmero.

## Limites atuais

- OIDC está implementado na API, mas ainda não foi ligado a um tenant real nem validado com tokens de homologação.
- O Hub SignalR está autenticado; a Outbox publica bolas e etapas aos participantes ativos por usuário. Ainda não há grupos por sala e os testes reais de transporte/reconexão estão pendentes.
- O publicador SignalR e backoff limitado estão implementados; dead-letter, métricas, alertas e testes de transporte/reconexão ainda faltam.
- Testes automatizados específicos de 401/403, claims, Hub e reconexão ainda faltam.
- Não foi executada migração no banco Neon novo.
- A cartela segue a matriz tradicional 3x9 com projeção compacta 3x5; a equivalência visual com o legado não foi certificada.
- Distribuição e consulta de cartelas, marcação automática pelo servidor e apuração tradicional transacional estão implementadas; reivindicação manual auditada e homologação funcional ainda pendentes.
- Salas públicas/privadas, listagem, criação de rodadas, inativação segura e limite transacional de participantes estão implementados; entrada voluntária do jogador ainda pendente.
- Perfil de jogador e persistência de nome público foram adicionados; homologação HTTP e regras de moderação do nome permanecem pendentes.
- As etapas tradicionais de premiação (uma linha, duas linhas e cartela cheia) estão implementadas e testadas; o encerramento automático da rodada após cartela cheia aguarda política final.

**PRODUCTION: HOLD.** A aprovação do CI não certifica integração com Neon, segurança ponta a ponta, operação ou homologação.
