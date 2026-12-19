# NEA Loto Bingo Online — auditoria somente para leitura da estrutura dbBingo

Data: 19/12/2026  
Origem documental: projeto Neon `sorteio`, banco `dbbingo`, PostgreSQL 18, esquema `dbo`.  
Método histórico: catálogos PostgreSQL e metadados por consultas somente de leitura. Nenhuma instrução de definição/manipulação de dados foi executada durante a auditoria registrada.

## 1. Identificação e escopo

O projeto Neon `sorteio` contém o banco `dbbingo`. A ramificação examinada era a principal e não estava protegida no momento da leitura. O esquema foi tratado exclusivamente como fonte de auditoria, nunca como banco da nova plataforma.

A consulta do catálogo retornou 177 tabelas-base no esquema `dbo`. A árvore também apresentava visões. A inspeção não autoriza uso ou alteração desse banco pela nova plataforma.

## 2. Contagem dos objetos

| Objeto | Quantidade observada |
|---|---:|
| Tabelas-base em dbo | 177 |
| Restrições totais em dbo | 788 |
| Restrições CHECK | 261 |
| Restrições NOT NULL | 527 |
| Chaves primárias | 0 |
| Chaves estrangeiras | 0 |
| Restrições UNIQUE | 0 |
| Índices em dbo | 0 |
| Rotinas fora dos esquemas de sistema | 0 |

As 788 restrições são 261 verificações e 527 obrigatoriedades; não representam integridade relacional completa. Nenhuma chave, índice ou rotina foi encontrada no catálogo consultado.

## 3. Tabelas críticas observadas

### dbo.BolasRodada
- `Chave integer NOT NULL`
- `ID_Rodada integer NOT NULL`
- `BolaNum smallint NOT NULL`
- `BolaSorteada smallint NOT NULL`
- `Fl_Cancelada integer NOT NULL`
- Verificações para BolaNum e BolaSorteada no intervalo 0..255.
- Sem chave primária, estrangeira, unicidade ou índice observado.

### dbo.Rodadas
Inclui identificador, datas de início/fim, código, jogadores/cartelas, limites de bolas, parâmetros, contadores de Linha/Bingo, estado, tipo, série, interrupção e programação.

Também contém campos financeiros históricos (valores de cartela, prêmios, imposto, metas, clube e receita). Sua presença é evidência do legado, não autorização para habilitar operação financeira no novo produto.

### dbo.Cartelas
- `Cd_Cartela`;
- 16 campos `Bola01..Bola16`;
- indicadores de sorteio, contadores e `Cd_Jogador`;
- sem chaves/índices/unicidade observados.

O formato de 16 campos não deve ser assumido como formato universal da nova cartela.

### dbo.GanhadoresRodada
Identificador da rodada, código de jogada, jogador, cartela, indicador de cancelamento e valor de prêmio. Sem chaves/índices observados.

### dbo.Rodada_Jogadas
Identificador da rodada, código de jogada, ordem e indicador de execução.

### dbo.Rodada_Jogadores
Chave, rodada, jogador, quantidade de cartelas e intervalo de cartelas.

### dbo.Programacao
Identificador, código da rodada, data, parâmetros de modalidade, limites, tipo, indicadores de pré-venda/venda antecipada, situação e estorno.

## 4. Verificação de dados

| Tabela | Linhas observadas |
|---|---:|
| BolasRodada | 0 |
| Rodadas | 0 |
| Cartelas | 0 |
| GanhadoresRodada | 0 |
| Rodada_Jogadas | 0 |
| Rodada_Jogadores | 0 |
| Programacao | 0 |

As tabelas críticas verificadas estavam vazias. Não há dados que permitam reconciliar empiricamente o algoritmo x86 com uma rodada histórica nesse clone.

## 5. Consequências para a nova plataforma

1. Não utilizar o esquema legado como estrutura de produção.
2. Projetar integridade explicitamente no PostgreSQL novo.
3. A ausência de rotinas neste clone não prova ausência de procedures no SQL Server original.
4. Colunas e restrições são evidências semânticas, a comparar com artefatos SQL Server originais.
5. Normalizar eventos, posições, marcações e padrões, sem reproduzir limitações de colunas fixas.
6. Manter dados financeiros fora do escopo, sem carteira, saque ou apostas.

## 6. Pendências documentais

- [ ] Recuperar scripts SQL Server/backup original com corpos dos procedimentos.
- [ ] Comparar o esquema exportado com DDL original e registrar perdas de conversão.
- [ ] Identificar chaves candidatas e relações a partir de contratos e consultas recuperadas.
- [ ] Recuperar regras de cartela e padrões em formulários/OCX/SQL.
- [ ] Projetar novo esquema PostgreSQL com chaves, restrições e índices próprios.
- [ ] Criar migrações somente no banco Neon novo, após revisão.

## 7. Resultado

Auditoria histórica do catálogo somente para leitura: executada.  
Tabelas críticas sem dados: confirmado.  
Rotinas no catálogo consultado: zero.  
Chaves e índices no esquema dbo examinado: zero.  
Alterações no banco legado: nenhuma.

Esta evidência não certifica o SQL Server original nem substitui a recuperação dos scripts de implantação.
