# Plano de certificação PITR, RPO e RTO

## Estado observado — 2026-12-23

- Neon project: \`red-violet-87288642\`, PostgreSQL 18.
- Branch raiz \`main\`: \`br-fragrant-bird-b6uvmxao\`, READY.
- Homologação \`homologacao-neon-20261222\`: \`br-long-lab-b6tjaf0o\`, READY.
- Laboratório PITR \`nea-homologacao-pitr-restore-lab-20261223\`: \`br-royal-night-b6dtugm1\`, READY.
- Timestamp PITR efetivo: \`2026-12-23T01:37:09Z\`; diferente do solicitado (\`01:47:31Z\`).
- As três branches reportaram \`written_data_bytes=0\` na última consulta. Nenhuma escrita foi realizada nesta continuação.

A tentativa de snapshot da branch não-raiz foi recusada pela API Neon. Não foi criado snapshot. O teste PITR existente compara 20/20 tabelas e 24 linhas, mas não certifica RPO/RTO.

## Definições necessárias

O responsável pelo serviço deve aprovar explicitamente:
- RPO máximo aceitável (tempo de dados que pode ser perdido).
- RTO máximo aceitável (tempo até serviço restaurado e validado).
- Fonte de recuperação suportada (PITR, snapshot permitido ou backup lógico).
- Janela e impacto operacional autorizados.

Nenhum limite é presumido neste documento.

## Procedimento de medição em homologação isolada

1. Confirmar que a origem é a branch de homologação, nunca a branch de produção.
2. Registrar instante UTC de início e inserir um marcador de teste único em transação confirmada, com ID e timestamp auditáveis.
3. Registrar o timestamp/LSN da última transação confirmada imediatamente antes do ponto de recuperação.
4. Solicitar PITR com timestamp explícito e registrar timestamp solicitado, timestamp efetivo retornado e instante da solicitação.
5. Medir RTO desde o início da recuperação até a branch estar READY, aceitar conexão e passar validações de integridade.
6. Consultar o marcador e os eventos persistidos na branch recuperada. O último marcador recuperado determina o limite observado de perda de dados; calcular RPO em UTC.
7. Validar invariantes de negócio, constraints, contagens, hashes e consistência de Outbox/rodadas/cartelas.
8. Executar smoke tests HTTP, autenticação, prontidão, SignalR e replay na branch restaurada.
9. Repetir pelo menos três vezes em janelas separadas e reportar mediana e pior caso; usar percentis apenas com amostra suficiente.
10. Preservar origem e branch raiz; não promover nem substituir branches automaticamente.

## Critérios de aceite

- RPO medido dentro do limite aprovado.
- RTO medido dentro do limite aprovado.
- Ponto solicitado e ponto efetivo reconciliados e documentados.
- Nenhuma violação de integridade ou perda de evento não explicada.
- Evidência de consulta, timestamps, IDs de execução e logs preservada.
- Aprovação explícita do responsável técnico antes de qualquer promoção.

## Bloqueios

- RPO/RTO alvo ainda não definidos.
- A API de snapshot recusou a branch não-raiz; é necessário seguir o método oficialmente suportado pela Neon para este tipo de branch.
- A branch PITR atual usa timestamp efetivo diferente do solicitado; não pode ser usada como certificação.
- Nenhuma operação de escrita ou restore adicional está autorizada por este plano.

**Estado: PLANEJADO, não executado. Production permanece HOLD.**
