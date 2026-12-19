# Servidor do NEA Loto Bingo Online

Código do servidor em .NET 10. Todo o conteúdo e as mensagens da aplicação devem permanecer em português do Brasil, preservando nomes técnicos de protocolos e bibliotecas.

## Módulos

- `NeaLotoBingo.Dominio`: regras puras de sorteio LOTO 90, cartelas 15 posições, avaliação de padrões e máquina de estados.
- `NeaLotoBingo.Persistencia.PostgreSQL`: persistência Npgsql, gravação atômica de bolas e chaves idempotentes, Outbox transacional e trilha de eventos/transições de rodadas.
- `NeaLotoBingo.Api`: base ASP.NET Core com verificações operacionais e OpenAPI restrito ao ambiente Development.
- `NeaLotoBingo.Dominio.Testes`: testes unitários do domínio.
- `NeaLotoBingo.Persistencia.Testes`: testes de integração com PostgreSQL efêmero no GitHub Actions.

## Sorteio e persistência

O motor usa Fisher-Yates e `RandomNumberGenerator.GetInt32`. A persistência bloqueia a linha da rodada com `SELECT ... FOR UPDATE`, valida estado, sequência e unicidade do número, grava a bola, a chave idempotente e a mensagem `BOLA_SORTEADA` na Outbox dentro da mesma transação. O evento só é retornado após o commit.

A persistência usa `READ COMMITTED` com bloqueio explícito da rodada. O teste concorrente verifica 24 solicitações para a mesma rodada. A entrega da Outbox é pelo menos uma vez; o consumidor deverá deduplicar por identificador de mensagem.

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

- Não existe ainda publicador SignalR consumindo a Outbox.
- A API contém apenas endpoints operacionais de saúde/prontidão; comandos de jogo aguardam OIDC/RBAC.
- Ainda faltam política de retentativa com backoff, dead-letter, métricas e alertas.
- Não foi executada migração no banco Neon novo.
- A cartela gerada por seleção de 15 números é política provisória, sem equivalência certificada ao legado.
- Os padrões de vitória continuam configuráveis e aguardam homologação funcional.

**PRODUCTION: HOLD.** A aprovação do CI não certifica integração com Neon, segurança ponta a ponta, operação ou homologação.
