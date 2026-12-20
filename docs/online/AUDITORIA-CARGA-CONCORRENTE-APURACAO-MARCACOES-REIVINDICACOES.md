# AUD-16 — Carga concorrente de apuração, marcações e reivindicações

**Estado inicial:** teste de integração implementado; aguardando execução real no CI.  
**Ambiente:** PostgreSQL 18 efêmero do pipeline.  
**Dados:** 20 jogadores sintéticos e cartelas idênticas geradas pelo motor do projeto.

## Cenário

O teste `CargaConcorrenteDeApuracaoMarcacoesEReivindicacoesPreservaTodosOsGanhadores`:

1. cria uma rodada e associa 20 jogadores;
2. distribui uma cartela válida a cada jogador;
3. abre a rodada e persiste os cinco números da primeira linha;
4. verifica que a apuração automática registra os 20 ganhadores simultâneos;
5. dispara 20 solicitações de marcação manual em concorrência;
6. dispara 20 reivindicações de ganhador em concorrência;
7. confere os resultados retornados, IDs distintos e contagens persistidas;
8. consulta o resumo da apuração e confirma os 20 ganhadores.

## Critérios de aceite

- [ ] 20/20 ganhadores persistidos para a mesma sequência de bola.
- [ ] 20/20 marcações manuais aceitas e auditadas.
- [ ] 20/20 reivindicações confirmadas e auditadas.
- [ ] Nenhuma duplicidade de identificador.
- [ ] Resumo da etapa contém todos os ganhadores.
- [ ] Suíte integral de persistência aprovada no CI.

## Limites de interpretação

Este teste é uma carga concorrente funcional, não um benchmark de capacidade. Não estabelece SLA, throughput máximo, latência p95/p99 ou número máximo de jogadores. O uso de um único PostgreSQL efêmero não representa o dimensionamento de produção. Não foi usado Neon nem banco legado.

**PRODUCTION: HOLD.**
