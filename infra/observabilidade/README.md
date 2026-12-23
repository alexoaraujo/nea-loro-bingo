# Observabilidade centralizada — NEA Loto

## Fluxo

A API publica métricas System.Diagnostics.Metrics por OTLP. O OpenTelemetry Collector recebe OTLP e expõe as séries para scraping interno do Prometheus. Dashboards Grafana e alertas usam as séries do Prometheus.

API .NET -> OTLP/gRPC ou HTTP -> OpenTelemetry Collector -> Prometheus -> Grafana/Alertmanager

O PostgreSQL continua sendo a fonte de verdade. As métricas de backlog são snapshots operacionais; não substituem a rota administrativa nem o ledger Outbox.

## Execução local isolada

Pré-requisitos: Docker Engine e Docker Compose.

1. Inicie o Collector e Prometheus nesta pasta:

   ~~~powershell
   docker compose up -d
   ~~~

2. Configure a API em Development:

   ~~~powershell
   $env:NEA_OTEL_METRICS_ENABLED = "true"
   $env:OTEL_EXPORTER_OTLP_ENDPOINT = "http://127.0.0.1:4317"
   $env:OTEL_EXPORTER_OTLP_PROTOCOL = "grpc"
   $env:OTEL_METRIC_EXPORT_INTERVAL = "5000"
   $env:NEA_OUTBOX_METRICS_INTERVAL_SECONDS = "15"
   ~~~

3. Inicie a API. A página do Prometheus ficará disponível em http://127.0.0.1:9090.
4. Consulte Status > Targets: o target nea-loto-otel-collector deve estar UP.
5. Importe grafana-dashboard-outbox.json no Grafana e selecione a fonte de dados Prometheus.

As portas publicadas pelo Compose estão limitadas a 127.0.0.1. A rede bridge é usada apenas pelo stack local; não publique esses serviços em interfaces externas. Não reutilize esta configuração HTTP local em Production.

## Configuração da API

- NEA_OTEL_METRICS_ENABLED: opt-in explícito; padrão false.
- OTEL_EXPORTER_OTLP_ENDPOINT: endpoint OTLP base; alternativa a endpoint específico de métricas.
- OTEL_EXPORTER_OTLP_METRICS_ENDPOINT: endpoint OTLP exclusivo de métricas, com precedência sobre o endpoint geral.
- OTEL_EXPORTER_OTLP_PROTOCOL: grpc ou http/protobuf, conforme o Collector.
- OTEL_EXPORTER_OTLP_HEADERS: cabeçalhos de autenticação do OTLP quando exigidos pelo gateway/Collector.
- OTEL_METRIC_EXPORT_INTERVAL: intervalo de exportação do SDK.
- NEA_OUTBOX_METRICS_INTERVAL_SECONDS: intervalo do snapshot PostgreSQL; padrão 15 s, permitido de 5 a 300 s.

O endpoint OTLP deve ser uma URI absoluta HTTP/HTTPS. Em Production a API falha fechado se o endpoint não usar HTTPS. O exporter respeita as variáveis padrão OTEL para protocolo, cabeçalhos e endpoint. Prometheus avalia as regras configuradas; o roteamento de notificações para Alertmanager, e-mail ou mensageria não está configurado nesta etapa.

## Collector em Production

Use otel-collector.production.yaml com certificado e chave montados como secrets/arquivos protegidos e defina:

- NEA_OTEL_RECEIVER_CERT_FILE
- NEA_OTEL_RECEIVER_KEY_FILE

O Prometheus deve acessar otel-collector:9464 por rede privada. Não publique 4317, 4318 ou 9464 na Internet. Aplique firewall/ACL entre API, Collector e Prometheus, rotação de certificados e autenticação no gateway quando houver tráfego entre zonas de confiança.

A configuração otel-collector.yaml e o Compose são exclusivamente para desenvolvimento local e não habilitam TLS no receiver.

## Métricas Outbox

| Instrumento OTEL | Prometheus | Significado |
|---|---|---|
| nea.outbox.messages.pending | nea_outbox_messages_pending | Pendentes não publicadas e não terminais |
| nea.outbox.messages.reserved | nea_outbox_messages_reserved | Leases ativos |
| nea.outbox.messages.available | nea_outbox_messages_available | Disponíveis para publicação |
| nea.outbox.messages.permanent_failure | nea_outbox_messages_permanent_failure | Falhas permanentes |
| nea.outbox.messages.oldest_pending_age_seconds | nea_outbox_messages_oldest_pending_age_seconds | Idade da pendência mais antiga |
| nea.outbox.publish.latency.p95_milliseconds | nea_outbox_publish_latency_p95_milliseconds | P95 de latência nas últimas 24 h |
| nea.outbox.publish.attempts.average | nea_outbox_publish_attempts_average | Média de tentativas nas últimas 24 h |
| nea.outbox.leases.expired | nea_outbox_leases_expired | Leases expirados |
| nea.outbox.messages.errors_24h | nea_outbox_messages_errors_24h | Mensagens com erro nas últimas 24 h |
| nea.outbox.metrics.snapshot.available | nea_outbox_metrics_snapshot_available | Snapshot disponível (1/0) |
| nea.outbox.metrics.snapshot.age_seconds | nea_outbox_metrics_snapshot_age_seconds | Idade do snapshot |
| nea.outbox.publish.failures | nea_outbox_publish_failures_total | Counter de falhas |
| nea.outbox.publish.ack_lost | nea_outbox_publish_ack_lost_total | Counter de ACK perdido |

Os instrumentos não usam identificadores de usuário, IDs de mensagem ou IDs de rodada como labels. A dimensão event.type dos counters é limitada aos tipos de evento de domínio.

## Alertas iniciais

As regras em alert-rules.yml são limites operacionais iniciais, não SLOs certificados. Os limites de backlog e idade devem ser calibrados com a carga real. Alertas de falha permanente e snapshot ausente/desatualizado devem ser tratados como incidentes operacionais.

## Segurança e retenção

- OTLP é opt-in e não abre endpoint HTTP de métricas na API.
- Production exige HTTPS no endpoint OTLP.
- Não grave tokens/cabeçalhos em arquivos versionados.
- Restrinja o Prometheus e o endpoint de métricas do Collector à rede privada.
- Defina retenção, backup e controle de acesso do Prometheus/Grafana na plataforma que hospedar a observabilidade.
- O Collector e Prometheus não alteram PostgreSQL/Neon e não executam migrations.