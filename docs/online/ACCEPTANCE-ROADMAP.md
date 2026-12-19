# NEA Loto Bingo Online — plano de fases e critérios de aceite

Data: 2026-12-19
Branch: `platform/online-foundation`
Production: **HOLD**

## Estados oficiais

- **NOT STARTED:** não iniciado.
- **IN PROGRESS:** execução em andamento.
- **BLOCKED:** bloqueado por dependência ou falha.
- **PARTIAL:** há artefatos, mas critérios incompletos.
- **PASS:** critérios executados e evidências registradas.
- **ACCEPTED:** revisão e aceite formal concluídos.

Não usar PASS para documentação proposta ou testes não executados.

## Fases

| Fase | Escopo | Evidência mínima para PASS | Estado |
|---|---|---|---|
| 01 Discovery | Inventário, legado, requisitos, riscos, decisões | Inventário documental, requisitos, fluxos, arquitetura e threat model publicados; decisões funcionais/operacionais aprovadas | PARTIAL |
| 02 Arquitetura | Solução .NET, cliente web, contratos REST/SignalR, ambientes | Build limpo, diagramas, OpenAPI, ADRs aprovados | NOT STARTED |
| 03 Dados | PostgreSQL, migrations, papéis, constraints, seeds sintéticos | Migrations up/down, testes de constraints, concorrência e isolamento | NOT STARTED |
| 04 Identidade | Login, sessão, RBAC, revogação | Testes positivos e negativos por papel, CSRF/claims/session | NOT STARTED |
| 05 Salas | Jogadores, salas, sessões e estados | Testes de ciclo de vida, autorização e concorrência | NOT STARTED |
| 06 Cartelas | Templates, geração, associação e distribuição | Testes estruturais, unicidade, padrões e persistência | NOT STARTED |
| 07 Sorteio | CSPRNG, sem repetição, persistência e auditoria | Testes estatísticos auxiliares, invariantes, concorrência, restart e idempotência | NOT STARTED |
| 08 Ganhadores | Marcação, padrões, claims e premiações | Casos de vitória/negativa/empate e trilha reproduzível | NOT STARTED |
| 09 Tempo real | SignalR, outbox, reconexão e replay | Testes de desconexão, duplicidade, lacunas e ordenação | NOT STARTED |
| 10 Cliente | Admin, operador, jogador e painel | Testes responsivos, acessibilidade e E2E por papel | NOT STARTED |
| 11 Auditoria | Histórico, relatórios e trilha imutável | Reconciliação banco/eventos, exportação e controle de acesso | NOT STARTED |
| 12 Qualidade | Segurança, carga, recuperação, compatibilidade | Relatórios de testes executados e defeitos críticos encerrados | NOT STARTED |
| 13 Homologação | Ambiente isolado com roteiro de aceite | Assinatura dos cenários e evidência versionada | NOT STARTED |
| 14 Implantação | Runbooks, backup/restore, CI/CD, monitoramento | Checklist de produção aprovado e rollback testado | NOT STARTED |

## Gates obrigatórios

### Gate de regra de jogo
**Já aprovados em 2026-12-19:** modalidade LOTO de 90 bolas (1..90) e estrutura de cartela com 15 posições em três grupos de cinco.

Não implementar geração/validação final de cartela ou ganhador enquanto não estiverem aprovados:
- distribuição numérica por posição/grupo e geometria visual final da cartela;
- padrões vencedores;
- regra de empate e múltiplos ganhadores;
- semântica de encerramento e cancelamento.

### Gate de integridade do sorteio
Não liberar sorteio em ambiente compartilhado até:
- transação de persistência confirmada antes de broadcast;
- constraints de unicidade aplicadas no banco;
- concorrência serializada por rodada;
- idempotência de comandos;
- outbox/retry e recuperação por cursor;
- trilha de auditoria validada;
- teste de reinício sem perda/duplicação.

### Gate de segurança
Não liberar acesso externo até:
- RBAC server-side e testes negativos;
- segredo fora do repositório;
- TLS e configuração de sessão;
- validação de entrada e rate limiting;
- logs sem credenciais;
- backup/restauração e plano de incidentes.

### Gate de produção
Production permanece HOLD até:
- todas as fases 01–13 ACCEPTED;
- zero defeitos críticos/altos sem mitigação aprovada;
- teste de restore concluído;
- smoke/E2E no ambiente de homologação;
- revisão de segurança e operação;
- aprovação explícita do mantenedor.

## Política de desenvolvimento

- Branch de plataforma separada das branches desktop.
- PRs pequenos e revisáveis, sem merge automático.
- Cada PR declara escopo, testes executados, evidências e limitações.
- Migrations são revisadas antes de aplicar em ambiente compartilhado.
- Dados sintéticos em Development/CI.
- Nunca usar banco legado/produção para testes exploratórios.
- Toda falha crítica interrompe o avanço do gate correspondente.

## Evidências já produzidas na Fase 01

- `PHASE-01-DISCOVERY.md`
- `REQUIREMENTS-CATALOG.md`
- `BUSINESS-FLOWS-AND-ROUND-STATES.md`
- `SYSTEM-ARCHITECTURE.md`
- `SECURITY-THREAT-MODEL.md`
- `LEGACY-ROUND-FLOW.md`
- `LEGACY-DBBINGO-SCHEMA-READONLY.md`

## Próxima sequência autorizada

1. Fechar as regras funcionais pendentes de distribuição numérica/geometria da cartela, padrões vencedores, empate e encerramento.
2. Aprovar a matriz de papéis e permissões, provedor OIDC, hospedagem, SLO, RTO/RPO e retenção.
3. Concluir threat model e matriz de rastreabilidade requisito → teste → evidência.
4. Aprovar formalmente os ADRs e fechar Fase 01.
5. Somente então iniciar Fase 02: solução mínima compilável e pipeline, sem conectar a produção.
6. Implementar schema e migrations em PostgreSQL descartável após revisão.


## Banco novo e comparação documental — 2026-12-19

- [x] Projeto Neon exclusivo `nea-loto-bingo-online` provisionado (PostgreSQL 18, região sa-east-1).
- [x] Database `nea_loto_bingo` e branch `main` inspecionados read-only.
- [x] Zero tabelas/views de aplicação confirmado no banco novo.
- [x] Política explícita: não conectar ao SQL Server legado, Neon `sorteio` ou clone `dbbingo`.
- [x] Comparação estrutural documentada sem conexão ao legado.
- [x] Catálogo inicial de códigos e componentes/layouts documentado.
- [ ] Fase 03: migrations e papéis separados no novo banco, após revisão e regras funcionais suficientes.
- [ ] Branch protection no Neon; indisponível no plano atual.


## Atualização de evolução — 2026-12-19 (Discovery de cartela e apuração)

**Concluído nesta sequência:**
- [x] Inspecionada a reconstrução estática do gerador legado 1..90 e Fisher–Yates VB6.
- [x] Confirmado que a rotina usa `Randomize/Rnd` sem seed explícita; classificada como inadequada para o novo motor CSPRNG.
- [x] Confirmado que o consumidor usa binder ADO `sp_SORTEIO`; corpo T-SQL ausente.
- [x] Reconciliados TypeLib e dump de `ctrlCartela15.ocx`: 15 posições em três grupos de cinco.
- [x] Separados realce visual do ActiveX e regra de vitória.
- [x] Identificados rótulos Linha/Bingo para códigos 10/11 na página ASP específica, sem presumir máscaras.
- [x] Publicado `LEGACY-CARD-DRAW-WINNING-RULES-EVIDENCE.md`.

**Ainda pendente para aceitar Fase 01:**
- [ ] Distribuição dos números por posição/grupo e invariantes do gerador de cartelas.
- [ ] Geometria final e ordem de leitura da cartela.
- [ ] Máscaras e padrões vencedores Linha/Bingo (ou novos padrões do produto), com casos de teste.
- [ ] Coexistência/progressão/precedência dos padrões.
- [ ] Empates, reivindicações simultâneas e janela de validação.
- [ ] Encerramento quando as 90 bolas terminarem sem vencedor.
- [ ] Aprovação de stack, OIDC, hospedagem persistente, SLO, RTO/RPO e retenção.
- [ ] Revisão final do threat model e matriz de rastreabilidade.

Nenhum teste do novo sistema foi executado nesta sequência, pois ainda não há engine, API ou frontend implementados. Banco novo permanece vazio e sem migrations. Production permanece HOLD.
