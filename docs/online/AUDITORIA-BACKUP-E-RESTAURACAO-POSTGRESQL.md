# AUD-14 — Backup e restauração PostgreSQL

**Estado inicial:** implementação adicionada ao pipeline; aguardando execução real do CI.  
**Escopo:** validação técnica isolada, sem acesso ao Neon nem a bancos legados.

## Objetivo

Comprovar que um backup PostgreSQL em formato customizado pode ser gerado, identificado por SHA-256, restaurado em um banco descartável independente e consultado após a restauração.

## Procedimento automatizado

O job backup-restauracao-postgresql do workflow Testes do servidor .NET:

1. inicia PostgreSQL 18 efêmero, sem credenciais externas;
2. cria tabela e dois registros sintéticos determinísticos;
3. gera arquivo com pg_dump -Fc;
4. confirma que o arquivo não está vazio e registra SHA-256;
5. cria banco de destino separado;
6. restaura com pg_restore --exit-on-error;
7. consulta os registros restaurados e compara o resultado exato;
8. publica checksum e resultado como artefatos do CI.

## Critérios objetivos de aceite

- [ ] Serviço PostgreSQL 18 saudável.
- [ ] Backup customizado gerado e não vazio.
- [ ] SHA-256 calculado e publicado.
- [ ] Restauração concluída sem erro.
- [ ] Contagem e conteúdo dos dois registros conferidos.
- [ ] Artefatos publicados no workflow.
- [ ] Execução integral do workflow concluída com sucesso.

## Limites e segurança

- A massa é exclusivamente sintética.
- Origem e destino existem somente no runner do CI.
- O job não recebe secrets nem connection strings.
- Nenhuma operação é realizada no Neon nea-loto-bingo-online, no SQL Server legado, no Neon do projeto Sorteio ou no clone dbBingo.
- Este ensaio valida o mecanismo básico de dump/restore; não comprova RPO/RTO, retenção, criptografia em repouso, custódia externa, recuperação point-in-time, restauração de grandes volumes ou backup operacional do Neon.
- Não autoriza aplicação de migrations nem promoção para homologação/produção.

## Próximas verificações

1. Executar e inspecionar o job no CI.
2. Acrescentar teste de permissões/ownership e extensões quando o modelo de papéis estiver fechado.
3. Definir RPO/RTO, frequência, retenção, custódia e procedimento de restauração do ambiente Neon antes da homologação.
4. Realizar ensaio operacional do provedor somente com autorização explícita e branch isolada de recuperação.

**PRODUCTION: HOLD.**
