# Banco Neon novo — linha de base e isolamento do legado

Projeto: NEA Loto Bingo Online  
Data: 19/12/2026  
Estado: **PROVISIONADO — INSPEÇÃO INICIAL SOMENTE PARA LEITURA — SEM ESTRUTURA DE NEGÓCIO**  
Produção: **BLOQUEADA**

## 1. Regra obrigatória de isolamento

A plataforma NEA utilizará exclusivamente o projeto Neon dedicado descrito neste documento. É proibido conectar a aplicação, ferramentas de migração, testes ou clientes ao SQL Server legado, ao projeto Neon `sorteio` ou ao clone de auditoria `dbbingo`.

O legado será consultado somente por evidências documentais já recuperadas: código-fonte, relatórios SQL exportados, TypeLib, formulários, desmontagens, páginas ASP e relatórios de estrutura. Comparações não podem abrir conexão com bancos legados.

## 2. Projeto Neon dedicado

| Campo | Valor |
|---|---|
| Projeto | `nea-loto-bingo-online` |
| Identificador do projeto | `red-violet-87288642` |
| Região | `aws-sa-east-1` |
| PostgreSQL | 18 |
| Ramificação | `main` |
| Identificador da ramificação | `br-fragrant-bird-b6uvmxao` |
| Banco de dados | `nea_loto_bingo` |
| Papel inicial | `nea_loto_owner` |
| Capacidade inicial de computação | 0,25–1 CU |
| Histórico PITR | 21.600 segundos (6 horas) |
| Estado da ramificação | Pronta |
| Proteção da ramificação | Indisponível no plano Neon atual |

Painel: https://console.neon.tech/app/projects/red-violet-87288642/branches/br-fragrant-bird-b6uvmxao

Senhas, cadeias de conexão e tokens não devem ser registrados no Git, na documentação, nos registros de execução ou em outros artefatos.

## 3. Inspeção realizada

Consultas somente de leitura aos catálogos, em 19/12/2026, confirmaram:
- a ramificação `main` existe e está pronta;
- o banco `nea_loto_bingo` existe;
- o esquema `public` existe;
- não foram encontradas tabelas ou visões de negócio;
- nenhum dado da aplicação foi inserido;
- nenhuma instrução de definição ou manipulação de dados foi executada.

A tentativa de habilitar proteção da ramificação foi recusada pelas limitações do plano Neon. Nenhuma alteração foi aplicada por essa tentativa.

## 4. Separação futura de privilégios

- `nea_loto_owner`: proprietário administrativo para operações controladas de migração; nunca deve ser usado pela aplicação.
- `nea_loto_migrator`: papel futuro para executar migrações, com privilégios mínimos necessários.
- `nea_loto_runtime`: papel futuro da API, sem definição de estrutura nem privilégios de proprietário.
- `nea_loto_audit_reader`: papel futuro para leitura de auditoria, sem permissão de escrita.

Os três últimos papéis ainda não foram criados. A criação ocorrerá somente por migração revisada na fase de dados.

## 5. Comparação sem conexão ao legado

A comparação utiliza:
1. metadados já exportados e documentados do esquema legado;
2. contratos de dados encontrados no código recuperado;
3. novo modelo lógico proposto;
4. inspeção somente de leitura do Neon novo, vazio neste marco.

Não copiar tabelas ou colunas automaticamente. Não executar procedimentos armazenados nem scripts de origem no projeto novo.

## 6. Política de alterações

- Fase 01: inspeção, modelo lógico e documentação.
- Fase 02: solução compilável e contratos, sem migrações de negócio.
- Fase 03: migrações aditivas no Neon novo, primeiro em ramificação temporária, com testes e revisão.
- Nunca direcionar migrações ao projeto `sorteio`, ao banco `dbbingo` ou ao servidor SQL Server legado.
- Nenhuma migração destrutiva sem autorização explícita e cópia de segurança verificada.
- Produção permanece bloqueada.

## 7. Limitações conhecidas

- O plano Neon atual não permite proteger ramificações neste projeto.
- O histórico PITR de seis horas não substitui cópia lógica independente.
- A aplicação ainda não existe; nenhum teste da aplicação ou de conectividade foi executado.
