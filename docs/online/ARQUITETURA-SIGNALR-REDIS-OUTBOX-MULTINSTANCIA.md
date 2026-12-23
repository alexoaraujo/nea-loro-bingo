# Backplane SignalR Redis e Outbox multi-instância

## Estado

Implementação isolada em `infra/signalr-redis-outbox-multinstancia-20261223`. Não integrada. Nenhuma alteração foi aplicada a `main`, ao Neon de homologação ou à produção.

## Decisão técnica

- O SignalR usa Redis como backplane quando `NEA_SIGNALR_REDIS_CONNECTION` está configurada.
- Provider: `Microsoft.AspNetCore.SignalR.StackExchangeRedis` 10.0.16 para .NET 10; a versão 10.0.0 foi removida após o restore identificar advisories de segurança transitivos. A versão 10.0.16 declara MessagePack >= 2.5.303.
- O prefixo de canal Redis é configurável por `NEA_SIGNALR_REDIS_CHANNEL_PREFIX` (padrão `nea-loto-bingo`); cada ambiente deve usar prefixo exclusivo se compartilhar o mesmo Redis lógico, evitando fanout cruzado entre homologação e produção.
- `NEA_API_INSTANCE_MODE` aceita somente `single` ou `multi`; o padrão é `single` para preservar instalações locais existentes.
- Em modo `multi`, a API falha durante a inicialização se `NEA_SIGNALR_REDIS_CONNECTION` estiver ausente. Isso impede que uma implantação com réplicas inicie silenciosamente com backplanes locais incompatíveis.
- Em produção, a conexão Redis deve usar endpoint gerenciado, autenticação, TLS, política de rede privada e segredo injetado pelo ambiente. Nenhum endpoint ou segredo real é versionado.

## Outbox e semântica de entrega

Cada réplica executa o trabalhador `PublicadorOutboxSignalR`. A reserva usa PostgreSQL `FOR UPDATE SKIP LOCKED`, com proprietário e prazo de reserva, permitindo múltiplos publicadores sem reservar simultaneamente a mesma linha. A confirmação da publicação ocorre depois do envio ao SignalR.

A semântica é **pelo menos uma vez**, não exatamente uma vez: se o processo cair depois do envio e antes de marcar a linha como publicada, a reserva expirará e outro publicador poderá reenviar. Consumidores devem deduplicar pelo `eventoId`/identificador imutável da mensagem. O PostgreSQL permanece como fonte de verdade; Redis transporta a distribuição entre conexões e réplicas, não substitui o histórico persistido.

## Configuração

Para execução local de uma única instância, omitir `NEA_API_INSTANCE_MODE` (padrão `single`). Para qualquer ambiente com duas ou mais réplicas, configurar:

- `NEA_API_INSTANCE_MODE=multi`
- `NEA_SIGNALR_REDIS_CONNECTION` com connection string Redis protegida e TLS quando suportado pelo provedor.
- `NEA_SIGNALR_REDIS_CHANNEL_PREFIX` exclusivo para o ambiente, caso mais de um ambiente compartilhe o mesmo Redis lógico.
- `NEA_DATABASE_URL` apontando para o mesmo banco PostgreSQL em todas as réplicas.

Todas as réplicas precisam usar o mesmo Redis lógico e o mesmo prefixo de canal. Não habilitar modo multi sem validar conectividade, autenticação, latência, disponibilidade e política de failover do Redis.

## Evidências automatizadas

O workflow dedicado `.github/workflows/signalr-redis-multinstancia.yml` provisiona PostgreSQL 18 e Redis 7 efêmeros. O workflow completo `.github/workflows/servidor-dotnet.yml` também provisiona Redis para executar a suíte total de testes da API, incluindo os dois novos testes. Ele executa dois testes: (a) distribuição SignalR direta entre dois hosts; (b) dois hosts ASP.NET Core independentes, cada um com o serviço real `PublicadorOutboxSignalR`, compartilhando o mesmo PostgreSQL e Redis. O teste (b) insere uma rodada com participantes, persiste uma bola por `RepositorioSorteioPostgreSQL` (que gera a mensagem Outbox real) e confirma que o cliente autenticado conectado ao Hub da instância B recebe o evento publicado por um dos dois trabalhadores, além de verificar a confirmação da linha na Outbox.

A suíte PostgreSQL existente também contém teste concorrente de reserva de 1.000 mensagens por 10 publicadores, verificando que as mensagens são reservadas sem duplicidade de ID. O teste novo cobre o fluxo Outbox → SignalR/Redis entre dois hosts de teste; não instancia o `Program.cs` completo com todas as rotas, middlewares e configuração OIDC de produção.


## Resultado CI isolado

- Workflow: `.github/workflows/signalr-redis-multinstancia.yml`.
- Execução: [51232835620](https://github.com/alexoaraujo/nea-loto-bingo/actions/runs/51232835620).
- Commit testado: `687e733c816c448abb5a2005b9a6c1739567d652`.
- Ambiente efêmero: PostgreSQL 18.7 e Redis 7.4.12.
- Build Release: PASS, zero warnings e zero erros.
- Testes Redis/Outbox: 2/2 PASS, zero falhas.
  - `EventoPublicadoNaInstanciaA_EEntregueAoClienteConectadoNaInstanciaB`: PASS.
  - `OutboxPublicadaPorUmaDeDuasInstanciasChegaAoClienteDaOutra`: PASS. O teste executa dois hosts ASP.NET Core, dois trabalhadores reais `PublicadorOutboxSignalR`, uma base PostgreSQL compartilhada, Redis compartilhado, persiste uma bola que gera uma mensagem Outbox e confirma recebimento no cliente conectado ao outro host.
- Artefato TRX: `evidencia-signalr-redis-duas-instancias`, SHA-256 `9b4939963b09437e295e8b94b9f993d10daea889702a8013c47efcfe0a9f85f6`.

O CI foi inicialmente bloqueado por advisories NuGet e depois por uma dependência ausente no host de teste. As causas foram corrigidas, sem desabilitar a auditoria de vulnerabilidades. O CI dedicado também passou no PR com SHA `ac51a9fb73adaaf16e56b0c1fe3a7718bbe0c7fa`: [51233441793](https://github.com/alexoaraujo/nea-loto-bingo/actions/runs/51233441793), 2/2 testes PASS. O workflow completo do servidor passou em [51234449049](https://github.com/alexoaraujo/nea-loto-bingo/actions/runs/51234449049), SHA `659f7fa1241ce230747415852fa302b5a0cbafbe`: PostgreSQL 76/76, domínio 42/42, API HTTP 61/61; total **179/179**, zero falhas/skips. Build Release com 0 warnings e 0 erros. O TRX confirma PASS para os quatro testes `ConfiguracaoSignalRTests`, para o fluxo Outbox entre dois hosts e para o teste autenticado de reconexão/replay. O job independente de backup/restore PostgreSQL descartável também passou (não é restore Neon). O CI dedicado Redis passou em [51234449050](https://github.com/alexoaraujo/nea-loto-bingo/actions/runs/51234449050), 2/2; o E2E integrado Auth0 + Neon + SignalR [51233441799](https://github.com/alexoaraujo/nea-loto-bingo/actions/runs/51233441799) e Auth0 live RBAC [51233441789](https://github.com/alexoaraujo/nea-loto-bingo/actions/runs/51233441789) também passaram.

## Critérios ainda necessários para aceite integral

1. Repetir a prova usando os processos completos da API via `Program.cs`, com OIDC/middlewares/rotas e dois processos de produção-equivalentes; o teste atual usa dois hosts de integração com Hub e trabalhador reais.
2. Exercitar queda do publicador entre envio e confirmação, demonstrando reentrega e deduplicação no consumidor.
3. Exercitar indisponibilidade Redis e recuperação, verificando que a Outbox não é marcada como publicada antes da entrega ao backplane.
4. Testes automatizados do fail-closed já PASS (modo multi sem Redis rejeitado, modo inválido rejeitado, modo single local aceito e modo multi com Redis configurado). Permanecem telemetria operacional para reserva, atraso, tentativas e falhas permanentes.
5. Executar a suíte completa do servidor e validar a configuração Redis TLS/autenticação em ambiente de homologação isolado.

Até esses critérios serem comprovados, o backplane Redis possui teste de distribuição independente, mas a homologação multi-instância da Outbox permanece **PENDENTE**. Production permanece HOLD.
