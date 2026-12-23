# Backplane SignalR Redis e Outbox multi-instância

## Estado

Implementação isolada em `infra/signalr-redis-outbox-multinstancia-20261223`. Não integrada. Nenhuma alteração foi aplicada a `main`, ao Neon de homologação ou à produção.

## Decisão técnica

- O SignalR usa Redis como backplane quando `NEA_SIGNALR_REDIS_CONNECTION` está configurada.
- O prefixo de canal Redis é fixo por aplicação: `nea-loto-bingo`, isolando os canais deste produto no Redis compartilhado.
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
- `NEA_DATABASE_URL` apontando para o mesmo banco PostgreSQL em todas as réplicas.

Todas as réplicas precisam usar o mesmo Redis lógico e o mesmo prefixo de canal. Não habilitar modo multi sem validar conectividade, autenticação, latência, disponibilidade e política de failover do Redis.

## Evidências automatizadas

O workflow dedicado `.github/workflows/signalr-redis-multinstancia.yml` provisiona PostgreSQL 18 e Redis 7 efêmeros. Ele executa dois testes: (a) distribuição SignalR direta entre dois hosts; (b) dois hosts ASP.NET Core independentes, cada um com o serviço real `PublicadorOutboxSignalR`, compartilhando o mesmo PostgreSQL e Redis. O teste (b) insere uma rodada com participantes, persiste uma bola por `RepositorioSorteioPostgreSQL` (que gera a mensagem Outbox real) e confirma que o cliente autenticado conectado ao Hub da instância B recebe o evento publicado por um dos dois trabalhadores, além de verificar a confirmação da linha na Outbox.

A suíte PostgreSQL existente também contém teste concorrente de reserva de 1.000 mensagens por 10 publicadores, verificando que as mensagens são reservadas sem duplicidade de ID. O teste novo cobre o fluxo Outbox → SignalR/Redis entre dois hosts de teste; não instancia o `Program.cs` completo com todas as rotas, middlewares e configuração OIDC de produção.

## Critérios ainda necessários para aceite integral

1. Executar e obter CI PASS do teste Redis em duas instâncias.
2. Acrescentar teste end-to-end com dois processos completos da API, ambos executando `PublicadorOutboxSignalR`, usando o mesmo PostgreSQL e Redis; inserir um evento real na Outbox e confirmar entrega no cliente conectado à réplica diferente da que reservou/publicou.
3. Exercitar queda do publicador entre envio e confirmação, demonstrando reentrega e deduplicação no consumidor.
4. Exercitar indisponibilidade Redis e recuperação, verificando que a Outbox não é marcada como publicada antes da entrega ao backplane.
5. Executar suíte completa do servidor e revisar logs/telemetria de reserva, atraso, tentativas e falhas permanentes.

Até esses critérios serem comprovados, o backplane Redis possui teste de distribuição independente, mas a homologação multi-instância da Outbox permanece **PENDENTE**. Production permanece HOLD.
