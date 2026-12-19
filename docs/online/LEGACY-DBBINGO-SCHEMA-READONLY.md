# NEA Loto Bingo Online — auditoria READ-ONLY do schema dbBingo

Data: 2026-12-19
Fonte: Neon project `sorteio` (`nameless-night-66571837`), branch `main` (`br-still-voice-b64d17jd`), PostgreSQL 18, database `dbbingo`, schema legado `dbo`.
Método: catálogo PostgreSQL e metadados de tabelas via consultas READ ONLY. Nenhum DDL/DML executado.

## 1. Identificação e escopo

O projeto Neon `sorteio` contém o banco `dbbingo`. A branch examinada é a branch principal/default e não está protegida no momento da leitura. O schema foi tratado como fonte de auditoria, não como banco da nova plataforma.

A consulta do catálogo retornou 177 tabelas base no schema `dbo`. A árvore também apresenta views. A inspeção não autoriza uso do banco para execução do novo bingo nem alteração de seu schema.

## 2. Contagem de objetos do catálogo

| Objeto | Contagem observada |
|---|---:|
| Tabelas base em dbo | 177 |
| Constraints totais em dbo | 788 |
| CHECK constraints | 261 |
| NOT NULL constraints | 527 |
| PRIMARY KEY | 0 |
| FOREIGN KEY | 0 |
| UNIQUE constraints | 0 |
| Índices em dbo | 0 |
| Routines fora de schemas de sistema | 0 |

As 788 constraints são compostas por 261 CHECK e 527 NOT NULL; não representam integridade relacional completa. Não foram encontrados PK, FK, UNIQUE, índices ou procedures/functions no catálogo consultado.

## 3. Tabelas críticas — estrutura observada

### dbo.BolasRodada
- `Chave integer NOT NULL`
- `ID_Rodada integer NOT NULL`
- `BolaNum smallint NOT NULL`
- `BolaSorteada smallint NOT NULL`
- `Fl_Cancelada integer NOT NULL`
- CHECK para BolaNum e BolaSorteada no intervalo 0..255.
- Sem PK, FK, UNIQUE ou índice observados.

### dbo.Rodadas
Inclui:
- identificador e datas de início/fim;
- código da rodada, jogadores/cartelas;
- limites de bolas e valores configuráveis;
- contadores de linha/bingo;
- status, tipo de rodada, série e interrupção;
- programação associada.

A estrutura inclui campos financeiros históricos (valores de cartela, prêmios, IR, meta, clube e receita). Sua presença é apenas evidência do legado. O novo produto não deve habilitar operação financeira por herança.

### dbo.Cartelas
- `Cd_Cartela`
- 16 campos `Bola01..Bola16`
- indicadores `Sorteado`, contadores de bolas/linhas e `Cd_Jogador`.
- Sem PK/FK/índice/unique observados.

O formato de 16 campos e os contadores não devem ser assumidos como formato universal da nova cartela até reconciliar modalidade e layout.

### dbo.GanhadoresRodada
- `ID_Rodada`, `Cd_Jogada`, `Cd_Jogador`, `Cd_Cartela`, `Fl_Cancelada`, `Vl_Premio`.
- Sem PK/FK/índice/unique observados.

### dbo.Rodada_Jogadas
- `ID_Rodada`, `Cd_Jogada`, `Ordem`, `Fl_Jogou`.

### dbo.Rodada_Jogadores
- `Chave`, `ID_Rodada`, `Cd_Jogador`, `Qt_Cartela`, `CartIni`, `CartFim`.

### dbo.Programacao
Inclui identificador, código da rodada, data, parâmetros de modalidade, limites, tipo de rodada, flags de pré-venda/venda antecipada, situação e estorno.

## 4. Verificação de dados

Contagem exata realizada nas tabelas críticas:

| Tabela | Linhas |
|---|---:|
| BolasRodada | 0 |
| Rodadas | 0 |
| Cartelas | 0 |
| GanhadoresRodada | 0 |
| Rodada_Jogadas | 0 |
| Rodada_Jogadores | 0 |
| Programacao | 0 |

O ambiente examinado é schema-only para essas tabelas críticas. Não existem dados de rodada que permitam reconciliar empiricamente o algoritmo x86 com uma sequência histórica neste banco.

## 5. Consequências para a nova plataforma

1. O schema legado não pode ser usado como schema de produção da nova plataforma.
2. Não há PK/FK/UNIQUE/indexes no catálogo observado para o schema dbo; a integridade deve ser projetada explicitamente no PostgreSQL novo.
3. Não há procedures/functions SQL no catálogo examinado. Isso confirma que os corpos de `sp_SORTEIO` e `sp_FinalizaRodada` não estão presentes neste clone.
4. As colunas e constraints atuais são úteis como evidência semântica, mas precisam ser comparadas com os artefatos SQL Server originais.
5. O novo modelo deve normalizar eventos de sorteio, posições de cartela, marcações e padrões, mantendo compatibilidade sem replicar limitações de colunas posicionais do legado.
6. Valores financeiros históricos devem permanecer fora do escopo funcional até decisão explícita; não introduzir carteira, saque ou apostas.

## 6. Bloqueios e próximos passos

- [ ] Recuperar scripts SQL Server/backup original com corpos de procedures.
- [ ] Comparar schema-only PostgreSQL com DDL SQL Server original e documentar perdas de conversão.
- [ ] Identificar chaves candidatas e relações a partir de constraints e consultas legadas.
- [ ] Recuperar regra de cartela e padrões vencedores dos formulários/OCX/SQL.
- [ ] Modelar novo schema PostgreSQL com PK/FK/UNIQUE/CHECK/índices próprios.
- [ ] Criar migrations somente em branch descartável do banco novo, após revisão.

## 7. Resultado

**Auditoria de catálogo READ-ONLY: EXECUTADA.**
**Tabelas críticas sem dados: CONFIRMADO.**
**Procedures no catálogo examinado: ZERO.**
**PK/FK/UNIQUE/índices no schema dbo examinado: ZERO.**
**Alterações no banco: NENHUMA.**

Esta evidência não certifica o banco SQL Server original nem substitui a recuperação dos scripts de implantação.
