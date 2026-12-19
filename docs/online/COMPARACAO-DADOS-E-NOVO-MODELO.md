# Comparação dos dados legados documentados com o novo modelo NEA

Data: 19/12/2026  
Modalidade do MVP: **LOTO de 90 bolas**  
Cartela do MVP: **15 posições em 3 grupos de 5**  
Estado: **MODELO CONCEITUAL — MIGRAÇÕES NÃO APLICADAS**

## 1. Método e isolamento

Nenhuma conexão foi aberta ao SQL Server legado, ao Neon `sorteio` ou ao banco `dbbingo`. As informações do legado derivam exclusivamente dos relatórios de auditoria já exportados e dos contratos recuperados do código.

O novo banco `nea_loto_bingo`, no projeto Neon `red-violet-87288642`, foi inspecionado pelos catálogos: PostgreSQL 18, esquema `public`, sem tabelas ou visões de negócio na inspeção.

## 2. Comparação estrutural

| Área | Legado documentado | Novo modelo proposto | Decisão |
|---|---|---|---|
| Rodadas | `Rodadas`, estados e campos operacionais/financeiros | `game_rounds`, `round_state_transitions` | Separar estados de dados financeiros e versionar a máquina de estados |
| Bolas | `BolasRodada`, chave, rodada, número e cancelamento | `draw_events`, `round_events`, `outbox_messages` | Evento imutável, sequência e idempotência |
| Cartelas | `Cartelas`, 16 colunas `Bola01..Bola16` | `cards`, `card_positions` | Normalizar 15 posições; não reproduzir colunas fixas |
| Participantes | `Rodada_Jogadores` | `players`, `round_participants`, `card_assignments` | Relações explícitas e chaves estrangeiras |
| Padrões | `Rodada_Jogadas`, `Cd_Jogada` | `winning_pattern_versions`, `pattern_positions` | Catálogo versionado; não presumir equivalência dos códigos antigos |
| Ganhadores | `GanhadoresRodada` | `winner_claims`, `winner_results` | Separar reivindicação de validação autoritativa |
| Premiações | `Vl_Premio` e campos históricos | `awards` simbólicos/não monetários | Não migrar fluxo financeiro |
| Salas | Contratos dispersos | `rooms`, `room_memberships` | Domínio explícito |
| Auditoria | Estados, cancelamentos e registros dispersos | `audit_events`, encadeamento de hashes | Registro somente de acréscimo e ator identificado |
| Concorrência | Sem chaves primárias/estrangeiras, unicidade ou índices no clone consultado | Chaves e índices explícitos | Integridade relacional nova |
| Procedimentos | Nenhuma rotina no clone consultado; corpos centrais ausentes | Serviços e transações SQL explícitas | Não importar procedimentos antigos |

## 3. Problemas estruturais observados no clone legado

O relatório do clone documenta 177 tabelas e 788 restrições: 261 verificações (`CHECK`) e 527 obrigatoriedades (`NOT NULL)); nenhuma chave primária, estrangeira ou de unicidade, nenhum índice e nenhuma rotina no catálogo consultado. As tabelas críticas verificadas estavam vazias.

Essas observações descrevem somente o clone PostgreSQL auditado; não provam a estrutura completa do SQL Server original.

Consequências:
- não copiar o esquema legado para produção;
- não inferir integridade relacional apenas pelos nomes das colunas;
- reconstruir chaves e cardinalidades com evidências;
- evitar campos genéricos ou duplicados sem semântica comprovada;
- manter o histórico financeiro fora do MVP.

## 4. Novo modelo relacional proposto

### Identidade e acesso
- `app_users`: identidade externa OIDC, estado e datas.
- `app_roles`, `app_user_roles`: papéis e associações.
- `player_profiles`: perfil do jogador separado da identidade.
- `user_sessions`: somente se a estratégia de sessão exigir persistência local.

### Organização do jogo
- `rooms`, `room_memberships`: salas e participantes.
- `game_sessions`: programação/instância de jogo na sala.
- `game_modes`: código e versão da modalidade.
- `game_rule_versions`: regras imutáveis associadas à rodada.
- `game_rounds`: estado e versão das regras.

### Cartelas
- `card_templates`: código, versão, quantidade de posições e grupos.
- `cards`: cartela e identificador público não previsível.
- `card_positions`: 15 posições por cartela, com índices de posição e grupo; o número permanece pendente até aprovação da distribuição.
- `card_assignments`: associação da cartela ao jogador e à rodada.
- `card_marks`: projeção derivada dos eventos; não é fonte de verdade do sorteio.

### Sorteio e auditoria
- `draw_events`: número de 1 a 90, sequência, evento e instante UTC.
- `round_events`: histórico somente de acréscimo das transições e eventos.
- `idempotency_records`: escopo, chave e resposta persistida.
- `outbox_messages`: eventos aguardando publicação após confirmação da transação.
- `audit_events`: ator, ação, alvo, justificativa, identificador de correlação e hash.

### Apuração
- `winning_pattern_versions`, `pattern_positions`: padrões configuráveis e versionados.
- `winner_claims`: reivindicações recebidas.
- `winner_results`: resultado validado pelo servidor.
- `awards`: prêmio simbólico/não monetário e estado de concessão.

## 5. Restrições e invariantes pretendidos

- Chave primária em todas as entidades.
- Chaves estrangeiras explícitas nas relações de domínio.
- `UNIQUE(game_round_id, draw_sequence)`.
- `UNIQUE(game_round_id, drawn_number)`.
- `CHECK(drawn_number BETWEEN 1 AND 90)`.
- `UNIQUE(card_id, position_index)`.
- `CHECK(position_index BETWEEN 1 AND 15)`.
- `CHECK(group_index BETWEEN 1 AND 3)`.
- Associação determinística entre posição e grupo, a formalizar na migração.
- Atribuição única de cartela por contexto, conforme política aprovada.
- Chaves idempotentes únicas por ator e operação.
- Índices por rodada/sequência, sala/estado, jogador/rodada e mensagens pendentes.
- O papel de execução não poderá alterar ou excluir eventos e auditoria.
- Restrições numéricas por posição não serão inventadas antes da aprovação da distribuição.

A existência de exatamente 15 posições deve ser validada por serviço/transação ou mecanismo diferido cuidadosamente testado. Uma restrição simples não consegue verificar a quantidade de linhas de outra tabela.

## 6. Códigos iniciais do novo domínio

Os códigos abaixo são identificadores novos, sem equivalência presumida com os códigos antigos.

| Código | Significado | Estado |
|---|---|---|
| `GAME_LOTO_90` | Modalidade LOTO de 90 bolas | Aprovado para o MVP |
| `CARD_15_G3X5` | Cartela com 15 posições em 3 grupos de 5 | Estrutura aprovada |
| `ROUND_DRAFT` | Rodada em preparação | Proposta |
| `ROUND_READY` | Pronta para abertura | Proposta |
| `ROUND_OPEN` | Rodada aberta | Proposta |
| `ROUND_PAUSED` | Rodada pausada | Proposta |
| `ROUND_DRAWING` | Sorteio em andamento | Proposta |
| `ROUND_FINALIZING` | Apuração em andamento | Proposta |
| `ROUND_COMPLETED` | Rodada concluída | Proposta |
| `ROUND_CANCELLED` | Rodada cancelada | Proposta |
| `EVENT_BALL_DRAWN` | Bola sorteada e persistida | Proposta |
| `EVENT_ROUND_PAUSED` | Rodada pausada | Proposta |
| `EVENT_ROUND_RESUMED` | Rodada retomada | Proposta |
| `PATTERN_LINE` | Padrão Linha | Regra pendente |
| `PATTERN_BINGO` | Padrão Bingo | Regra pendente |

Os identificadores permanecem estáveis; os textos apresentados na interface são localizados e não determinam a lógica. Os estados precisam ser aprovados antes da migração de negócio.

## 7. Elementos que não serão copiados

- Colunas antigas `Bola01..Bola16`.
- Campos financeiros, saldo, crédito, saque, imposto de renda, receita e pagamentos.
- Códigos `Cd_Jogada=10/11` como regra oficial sem reconciliação.
- Procedimentos SQL cujos corpos não foram recuperados.
- Indicadores antigos cujo efeito não foi confirmado.
- Tabelas sem relação ou finalidade comprovada.

## 8. Resultado

**Neon novo:** isolado e vazio na inspeção.  
**Esquema legado:** utilizado somente como evidência documental.  
**Novo modelo:** normalizado e versionável, ainda conceitual.  
**Migrações:** não aplicadas.  
**Produção:** bloqueada.
