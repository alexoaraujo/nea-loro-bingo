# Servidor do NEA Loto Bingo Online

Código do servidor em .NET 10. Todo o conteúdo e as mensagens da aplicação devem permanecer em português do Brasil, preservando nomes técnicos de protocolos e bibliotecas.

## Módulos

- `NeaLotoBingo.Dominio`: regras puras de sorteio LOTO 90, cartelas 15 posições, avaliação de padrões e máquina de estados.
- `NeaLotoBingo.Persistencia.PostgreSQL`: persistência Npgsql, gravação atômica de bolas e chaves idempotentes, Outbox transacional e trilha de eventos/transições de rodadas.
- `NeaLotoBingo.Api`: API ASP.NET Core, OIDC/JWT, políticas RBAC, endpoint de identidade, Hub SignalR autenticado e verificações operacionais.
- `NeaLotoBingo.Dominio.Testes`: testes unitários do domínio.
- `NeaLotoBingo.Persistencia.Testes`: testes de integração com PostgreSQL efêmero no GitHub Actions.

## Sorteio e persistência

O motor usa Fisher-Yates e `RandomNumberGenerator.GetInt32`. A persistência bloqueia a linha da rodada com `SELECT ... FOR UPDATE`, valida estado, sequência e unicidade do número, grava a bola, a chave idempotente e a mensagem `BOLA_SORTEADA` na Outbox dentro da mesma transação. O evento só é retornado após o commit.

A persistência usa `READ COMMITTED` com bloqueio explícito da rodada. O teste concorrente verifica 24 solicitações para a mesma rodada. A entrega da Outbox é pelo menos uma vez; o consumidor deverá deduplicar por identificador de mensagem.

## Identidade e tempo real

A API valida tokens JWT por OIDC com validação de emissor, audiência, assinatura e expiração. A configuração é feita por `NEA_OIDC_AUTHORITY`, `NEA_OIDC_AUDIENCE` e `NEA_OIDC_ROLE_CLAIM_TYPE`. Os papéis previstos são `administrador`, `operador`, `jogador` e `auditor`. A política de fallback exige autenticação em novas rotas, salvo declaração explícita de acesso anônimo.

- `GET /api/v1/identidade`: retorna identidade autenticada e papéis do token.
- `/hubs/bingo`: Hub SignalR autenticado; associa a conexão ao grupo privado do próprio usuário.

O Hub ainda não permite ingressar em salas/rodadas nem publica eventos de jogo. Isso aguarda autorização de propriedade e integração do publicador Outbox. A configuração do tenant OIDC e os testes com tokens reais também permanecem pendentes. Consulte [Identidade, autorização e comunicação em tempo real](../../docs/online/IDENTIDADE-E-AUTORIZACAO-OIDC.md).

## Migrações

- `001_fundacao_sorteio.sql`: rodadas, bolas sorteadas e chaves idempotentes.
- `002_outbox_transacional.sql`: mensagens transacionais.
- `003_reserva_outbox.sql`: reserva temporária de mensagens por publicador.
- `004_auditoria_rodada.sql`: eventos sequenciais e auditáveis de rodada.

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
- O Hub SignalR está autenticado, mas ainda não autoriza ingresso em salas/rodadas e não transmite bolas.
- O publicador SignalR da Outbox, backoff, dead-letter, métricas e alertas ainda faltam.
- Testes automatizados específicos de 401/403, claims, Hub e reconexão ainda faltam.
- Não foi executada migração no banco Neon novo.
- A cartela gerada por seleção de 15 números é política provisória, sem equivalência certificada ao legado.
- Os padrões de vitória continuam configuráveis e aguardam homologação funcional.

**PRODUCTION: HOLD.** A aprovação do CI não certifica integração com Neon, segurança ponta a ponta, operação ou homologação.
