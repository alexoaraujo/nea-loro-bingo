# AUD-16 — Carga concorrente de apuração, marcações e reivindicações

**Estado:** aprovado no CI. Run 50562422268 — persistência 47/47, domínio 36/36 e API 7/7; total 90/90.  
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

- [x] 20/20 ganhadores persistidos para a mesma sequência de bola.
- [x] 20/20 marcações manuais aceitas e auditadas.
- [x] 20/20 reivindicações confirmadas e auditadas.
- [x] Nenhuma duplicidade de identificador.
- [x] Resumo da etapa contém todos os ganhadores.
- [x] Suíte integral aprovada: 47 persistência + 36 domínio + 7 HTTP = 90/90.

## Limites de interpretação

Este teste é uma carga concorrente funcional, não um benchmark de capacidade. Não estabelece SLA, throughput máximo, latência p95/p99 ou número máximo de jogadores. O uso de um único PostgreSQL efêmero não representa o dimensionamento de produção. Não foi usado Neon nem banco legado.

**PRODUCTION: HOLD.**
