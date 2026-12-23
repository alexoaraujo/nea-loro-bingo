# Backplane SignalR Redis e Outbox multi-instância

## Estado

Implementação em branch isolada \`infra/signalr-redis-outbox-multinstancia-20261223\`, PR #21 Draft. Não integrada e sem deploy. Nenhuma migration ou escrita foi executada na branch Neon.

## Decisões técnicas

- Provider: \`Microsoft.AspNetCore.SignalR.StackExchangeRedis\` 10.0.16 para .NET 10.
- \`NEA_API_INSTANCE_MODE\` aceita somente \`single\` ou \`multi\`; padrão \`single\`.
- Em modo \`multi\`, a API falha fechado se \`NEA_SIGNALR_REDIS_CONNECTION\` estiver ausente.
- \`NEA_SIGNALR_REDIS_CHANNEL_PREFIX\` é configurável (padrão \`nea-loto-bingo\`). Cada ambiente deve usar prefixo exclusivo se compartilhar o mesmo Redis lógico.
- Todas as réplicas compartilham o mesmo PostgreSQL e Redis lógico.
- Fora de Development/Testing, modo multi exige ssl=true e senha/ACL no NEA_SIGNALR_REDIS_CONNECTION; recomenda-se usuário ACL dedicado (user=nea_signalr). A inicialização falha fechada se TLS ou autenticação estiverem ausentes. O backplane configura AbortOnConnectFail=false, pelo menos cinco tentativas de conexão, timeout mínimo de 5 s, KeepAlive de 60 s e política de reconexão exponencial de 5 s. O segredo não é versionado. Redis gerenciado, rede privada, certificado/hostname e failover do provedor ainda precisam ser validados em ambiente isolado.

## Outbox e semântica

Cada réplica executa \`PublicadorOutboxSignalR\`. A reserva concorrente usa \`FOR UPDATE SKIP LOCKED\`, identificador do publicador e lease no PostgreSQL. A confirmação é persistida após o envio ao SignalR.

A entrega é **pelo menos uma vez**, não exatamente uma vez. Se houver interrupção depois do envio e antes do ACK, o lease expira e outra réplica pode reenviar. A CI cobre tanto a expiração controlada do lease quanto o encerramento abrupto de um processo real após envio e antes do ACK. O teste de dois processos confirma a recuperação pela outra réplica e duas entregas físicas com o mesmo identificador. O cliente Web usa eventoId como chave idempotente: páginas de replay são mescladas sem duplicar ou substituir eventos já aceitos e a lista final é ordenada pela sequência persistida. O hook recupera o histórico após reconexão; o painel público atualiza seu snapshot e reinscreve a rodada. Testes Vitest cobrem reentrega repetida, payload conflitante para o mesmo ID e páginas fora de ordem. Clientes nativos adicionais e validação física em dispositivos ainda não fazem parte desta etapa.

O PostgreSQL continua sendo a fonte de verdade e o histórico persistido. Redis transporta a distribuição entre conexões e réplicas; não substitui a Outbox nem o replay persistido.

## Evidências automatizadas

### CI dedicado Redis

Workflow: `.github/workflows/signalr-redis-multinstancia.yml`.

Execução [51330046332](https://github.com/alexoaraujo/nea-loto-bingo/actions/runs/51330046332), SHA `817129b32076efccca08d191ee8bf63e9090d796`: **6/6 PASS**. O log bruto foi inspecionado; sem falhas, erros, testes ignorados, `ObjectDisposedException` ou `IServiceProvider`.

Testes:
1. `EventoPublicadoNaInstanciaA_EEntregueAoClienteConectadoNaInstanciaB`: publicação direta de um host ao cliente conectado no outro.
2. `OutboxPublicadaPorUmaDeDuasInstanciasChegaAoClienteDaOutra`: dois hosts de integração, publicadores reais, PostgreSQL e Redis compartilhados.
3. `BackplaneSeRecuperaAposPausaTemporariaDoRedis`: pausa temporária de processamento Redis e recuperação de publicações posteriores; não equivale a failover gerenciado.
4. `SimulaJanelaDeFalhaAposEnvioAntesDoAckReentregaMesmoEventoParaDeduplicacao`: expiração controlada do lease após o envio; não encerra processo do sistema operacional.
5. `DuasInstanciasCompletasProgramCompartilhamOutboxEBackplane`: duas instâncias completas de `Program.cs` via `WebApplicationFactory`, com TestServer no mesmo processo e autenticação de teste.
6. `DoisProcessosReaisProgramRecuperamOutboxAposCrashEntreEnvioEAck`: inicia dois processos independentes da API. O processo A envia a mensagem ao painel conectado ao processo B e é encerrado abruptamente por failpoint exclusivo do ambiente Testing, antes do ACK. Após expiração do lease, o processo B recupera e reenvia a mesma mensagem. O TRX confirma duas entregas físicas com o mesmo ID e um único efeito lógico no consumidor de referência.

A prova de dois processos reais e crash entre envio/ACK está concluída. O failpoint é ignorado fora do ambiente Testing. O OIDC real é validado separadamente pelos workflows Auth0.

### Encerramento determinístico das conexões nos testes

A regressão SignalR havia passado com exceções `ObjectDisposedException: IServiceProvider` durante o encerramento de conexões. `StopAsync()` isoladamente não garantia que o callback do servidor terminasse antes do descarte do host. O harness agora registra `SinalizadorDesconexaoHub` como `IHubFilter`, aguarda a conclusão de `OnDisconnectedAsync` (timeout de 5 s) e só então descarta cada host. O teste falha se o callback não concluir. A execução 51330046332 confirmou 6/6 PASS e zero ocorrências dessas exceções no log.

### CI completo do servidor

Execução [51330046411](https://github.com/alexoaraujo/nea-loto-bingo/actions/runs/51330046411), SHA `817129b32076efccca08d191ee8bf63e9090d796`: **193/193 PASS**, sem falhas, erros ou testes ignorados.

| Suíte | Resultado |
|---|---:|
| PostgreSQL integração | 80/80 |
| Domínio | 42/42 |
| API HTTP | 71/71 |
| **Total** | **193/193** |

A suíte API inclui os testes SignalR, os dois testes de Program, o teste MeterListener das métricas Outbox e quatro testes de política Redis: produção rejeita TLS ausente ou autenticação ausente, aceita TLS+senha, e Testing permite Redis local sem TLS. O job de backup/restore foi executado em PostgreSQL 18 descartável; não certifica PITR Neon.

## E2E Auth0, web e acessibilidade

- [E2E Auth0 + Neon + SignalR 51274897589](https://github.com/alexoaraujo/nea-loto-bingo/actions/runs/51274897589): PASS em quatro papéis, persistência real no Neon e WebSocket.
- [Homologação Auth0/RBAC 51274897717](https://github.com/alexoaraujo/nea-loto-bingo/actions/runs/51274897717): ambos os jobs PASS, incluindo login real e matriz de quatro papéis.
- [Web/PWA 51274897718](https://github.com/alexoaraujo/nea-loto-bingo/actions/runs/51274897718): 21 testes Vitest, build Vite e 6 testes Playwright E2E aprovados.
- axe-core foi executado com tags WCAG 2.1 A/AA sem violações no cenário testado; keyboard/foco visível e ausência de overflow horizontal foram verificados nos viewports 320, 375, 768 e 1280 px.

Esses resultados são automatizados em navegador Chromium. Não equivalem a homologação física em Android/iOS, tablets, leitores de tela ou navegadores adicionais.

## Baseline Neon

A reconciliação READ ONLY foi executada contra a branch Neon pelo workflow [51274897513](https://github.com/alexoaraujo/nea-loto-bingo/actions/runs/51274897513), SHA `2c2a4f2e53f934ffe1e46b4fcfd07e66f4e0dc30`. O artefato `neon-baseline-readonly.txt` foi baixado e inspecionado.

Resultado real:
- Banco `nea_loto_bingo`, papel Runtime autenticado;
- 506 objetos catalogados;
- fingerprint `91aa7b5027f248f89d7762f5009eb726`, idêntico ao esperado;
- 22 arquivos de migration encontrados, com SHA-256 individual registrado no artefato;
- ledger `public.nea_schema_migrations` ausente, conforme esperado;
- zero divergências de catálogo/ledger;
- Runtime e Auditor passaram nas verificações de conexão, TLS VerifyFull, Channel Binding Require e privilégios;
- API compilada e prontidão PostgreSQL confirmada usando exclusivamente Runtime.

A estrutura real do Neon corresponde à baseline documentada. A ausência do ledger permanece explícita. Nenhuma migration, DDL, criação de ledger ou alteração de dados foi executada. A adoção do ledger exige revisão formal de ACLs/ownership e autorização específica.

## Exportação OTLP e observabilidade Outbox

A API possui exportação OTLP opt-in com OpenTelemetry .NET 1.22.0. O envio é desabilitado por padrão; ao habilitar NEA_OTEL_METRICS_ENABLED=true, exige endpoint OTLP válido e, em Production, HTTPS. Não foi criado endpoint HTTP público /metrics na API.

O Meter NeaLotoBingo.Outbox exporta counters de tentativas, confirmações, falhas, adiamentos, ACK perdido e histograma de duração. Gauges de snapshot incluem pendentes, reservas ativas, disponíveis, falhas permanentes, idade da pendência mais antiga, latência P95, média de tentativas, leases expirados, erros em 24h e idade/frescor do snapshot. Quando OTLP está habilitado e a conexão PostgreSQL está configurada, a coleta consulta PostgreSQL a cada 15 segundos por réplica (configurável entre 5 e 300 segundos) e mantém o último snapshot em caso de falha transitória.

Arquivos operacionais em infra/observabilidade/:
- OpenTelemetry Collector com receiver OTLP e exporter Prometheus;
- configuração de Production com TLS no receiver;
- Prometheus scrape config e regras iniciais de alerta;
- dashboard Grafana da Outbox;
- Compose local com portas limitadas a loopback.

O workflow observabilidade-outbox.yml valida as configurações do Collector (Development e Production), Prometheus, regras, Compose e JSON do dashboard; também compila a API e executa smoke test real OTLP -> Collector -> Prometheus no GitHub Actions. A execução [51330046621](https://github.com/alexoaraujo/nea-loto-bingo/actions/runs/51330046621) concluiu SUCCESS no HEAD `817129b3`.

Os instrumentos não incluem IDs de usuário, mensagem ou rodada como labels. PostgreSQL continua sendo a fonte de verdade; métricas são telemetria operacional e não substituem auditoria, Outbox ou replay persistido.
## Pendências para homologação integral

1. Provisionar e validar Redis gerenciado com TLS, autenticação/ACL, rede privada, rotação de credenciais e failover real.
2. Configurar destino de notificações Alertmanager (webhook/e-mail/mensageria), validar entrega e política de escalonamento; Prometheus já avalia as regras.
3. Validar reconexão/replay em navegadores e dispositivos físicos; replicar o contrato de idempotência em clientes nativos futuros.
4. Revisar ACLs/ownership e preparar proposta de adoção do ledger; não executar migrations sem autorização específica.
5. Certificar PITR, RPO e RTO.
6. Concluir testes físicos Android/iOS, tablets, navegadores e leitores de tela.

**Production permanece HOLD.** Backplane Redis multi-instância, dois processos reais, crash antes do ACK, teardown SignalR limpo, replay/deduplicação do cliente Web, E2E Auth0 + Neon + SignalR, smoke OTLP/Prometheus e regressão completa do servidor 193/193 estão aprovados. Permanecem pendentes Redis gerenciado/failover do provedor, destino Alertmanager, validação física multiplataforma, decisão formal sobre o ledger e certificação PITR/RPO/RTO.