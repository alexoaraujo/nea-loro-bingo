# Backplane SignalR Redis e Outbox multi-instância

## Estado

Implementação em branch isolada \`infra/signalr-redis-outbox-multinstancia-20261223\`, PR #21 Draft. Não integrada e sem deploy. Nenhuma migration ou escrita foi executada na branch Neon.

## Decisões técnicas

- Provider: \`Microsoft.AspNetCore.SignalR.StackExchangeRedis\` 10.0.16 para .NET 10.
- \`NEA_API_INSTANCE_MODE\` aceita somente \`single\` ou \`multi\`; padrão \`single\`.
- Em modo \`multi\`, a API falha fechado se \`NEA_SIGNALR_REDIS_CONNECTION\` estiver ausente.
- \`NEA_SIGNALR_REDIS_CHANNEL_PREFIX\` é configurável (padrão \`nea-loto-bingo\`). Cada ambiente deve usar prefixo exclusivo se compartilhar o mesmo Redis lógico.
- Todas as réplicas compartilham o mesmo PostgreSQL e Redis lógico.
- Endpoints e segredos reais Redis não são versionados. TLS, autenticação, rede privada e política de failover de Redis gerenciado ainda precisam ser validados em ambiente isolado.

## Outbox e semântica

Cada réplica executa \`PublicadorOutboxSignalR\`. A reserva concorrente usa \`FOR UPDATE SKIP LOCKED\`, identificador do publicador e lease no PostgreSQL. A confirmação é persistida após o envio ao SignalR.

A entrega é **pelo menos uma vez**, não exatamente uma vez. Se houver interrupção depois do envio e antes do ACK, o lease expira e outra réplica pode reenviar. A CI atual exercita essa janela por expiração controlada do lease; ainda não encerra um processo de sistema operacional nesse ponto. O envelope preserva \`eventoId\`/ID imutável da mensagem. Consumidores devem deduplicar por esse ID; o teste comprova que duas entregas físicas têm o mesmo ID e que um consumidor de referência produz um único efeito lógico. A deduplicação ainda precisa ser integrada e validada no cliente real.

O PostgreSQL continua sendo a fonte de verdade e o histórico persistido. Redis transporta a distribuição entre conexões e réplicas; não substitui a Outbox nem o replay persistido.

## Evidências automatizadas

### CI dedicado Redis

Workflow: \`.github/workflows/signalr-redis-multinstancia.yml\`.

Execução [51241050524](https://github.com/alexoaraujo/nea-loto-bingo/actions/runs/51241050524), SHA \`8aa67ef7f3b0bbae508b40180027385559b320e3\`: **5/5 PASS**, build Release com 0 warnings e 0 erros.

Testes:
1. \`EventoPublicadoNaInstanciaA_EEntregueAoClienteConectadoNaInstanciaB\`: publicação direta de um host ao cliente conectado no outro.
2. \`OutboxPublicadaPorUmaDeDuasInstanciasChegaAoClienteDaOutra\`: duas instâncias de integração, dois trabalhadores reais, PostgreSQL e Redis compartilhados, persistência de bola e recebimento do evento no outro host.
3. \`BackplaneSeRecuperaAposPausaTemporariaDoRedis\`: pausa temporária de processamento Redis e recuperação de publicações posteriores. Não equivale a failover ou perda prolongada do serviço.
4. \`FalhaAposEnvioAntesDoAckReentregaMesmoEventoParaDeduplicacao\`: simula queda depois do envio e antes do ACK; o lease expira, a mensagem é reentregue com o mesmo ID e o consumidor de referência deduplica.
5. \`DuasInstanciasCompletasProgramCompartilhamOutboxEBackplane\`: duas instâncias de \`Program.cs\` completo via \`WebApplicationFactory\`, com pipeline e rotas reais, esquema de autenticação de teste, dois trabalhadores Outbox, PostgreSQL e Redis compartilhados. O cliente autenticado conectado à instância B recebe a bola persistida. Health e readiness das duas instâncias também são verificados.

O teste completo de Program usa duas instâncias WebApplicationFactory/TestServer no mesmo processo, não dois processos de sistema operacional. O esquema de autenticação é de teste; OIDC real é verificado separadamente pelos workflows Auth0. O OIDC real é verificado separadamente pelos workflows Auth0.

### CI completo do servidor

Execução [51241058402](https://github.com/alexoaraujo/nea-loto-bingo/actions/runs/51241058402), SHA \`8aa67ef7f3b0bbae508b40180027385559b320e3\`: **184/184 PASS**, zero falhas e skips, build Release com 0 warnings e 0 erros.

| Suíte | Resultado |
|---|---:|
| PostgreSQL integração | 80/80 |
| Domínio | 42/42 |
| API HTTP | 66/66 |
| **Total** | **188/188** |

Os testes de catálogo e do verificador read-only da baseline também passaram. O job de backup/restore foi executado em PostgreSQL 18 descartável; não certifica restore Neon.

## Baseline Neon

A branch \`homologacao-neon-20261222\` foi inspecionada em READ ONLY. O catálogo apresenta 20 tabelas, 151 colunas, 258 constraints, 59 índices, 7 funções e 31 registros de evento de trigger; fingerprint \`91aa7b5027f248f89d7762f5009eb726\`.

O teste de fingerprint das 22 migrations passou em PostgreSQL 18 descartável. Foi implementado \`VerificadorBaselinePostgreSQL\` em transação READ ONLY. O CLI agora exige \`--validar-baseline\` para validar e \`--aplicar\` para executar DDL; sem modo explícito apenas exibe ajuda.

A auditoria read-only também confirmou:
- quatro papéis de aplicação sem atributos administrativos;
- schema, 20 tabelas e 7 funções sob \`nea_loto_schema_owner\`;
- Runtime: SELECT/INSERT em 20 tabelas, UPDATE em 8, sem DELETE/TRUNCATE;
- Auditor: SELECT em 20 tabelas, sem escrita;
- nenhuma política RLS e nenhuma função SECURITY DEFINER.

O ledger \`public.nea_schema_migrations\` ainda não existe na branch Neon. O verificador ainda não foi executado contra Neon via CLI e nenhuma adoção de ledger foi realizada. Permanecem pendentes a comparação final dos checksums do commit aprovado, a revisão formal de ACLs/ownership e autorização específica para registrar o baseline sem executar DDL.

## Pendências para homologação integral

1. Validar Redis gerenciado com TLS, autenticação, rede privada, failover e métricas operacionais.
2. Testar queda real de Redis e reconexão/failover; a pausa temporária atual não substitui esse cenário.
3. Instrumentar reserva, backlog, idade da mensagem mais antiga, latência, retentativas e falhas permanentes.
4. Implementar deduplicação por \`eventoId\` nos clientes reais e executar testes de reconexão/replay em dispositivos.
5. Adotar o ledger na branch Neon somente após reconciliação final e aprovação específica.
6. Certificar PITR, RPO e RTO e concluir testes multiplataforma/acessibilidade.

**Production permanece HOLD.** Os testes de duas instâncias, dois processos reais, crash antes do ACK, reentrega, métricas locais e baseline Neon READ ONLY estão aprovados nas execuções indicadas. Redis gerenciado/failover, exporter e alertas centralizados, deduplicação nos clientes reais, PITR/RPO/RTO e homologação física multiplataforma continuam pendentes.
