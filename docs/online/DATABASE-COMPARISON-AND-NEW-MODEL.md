# Comparação de dados — legado documentado × novo modelo NEA

Data: 2026-12-19  
Modalidade MVP: **LOTO 90**  
Cartela MVP: **15 posições em 3 grupos de 5**  
Estado: **MODELO CONCEITUAL — NÃO É MIGRATION APLICADA**

## 1. Método e isolamento

Nenhuma conexão foi aberta ao SQL Server legado nem ao Neon `sorteio/dbbingo`. A coluna "legado" abaixo deriva exclusivamente do relatório de auditoria READ-ONLY já versionado em `LEGACY-DBBINGO-SCHEMA-READONLY.md` e dos contratos recuperados do código.

O banco novo `nea_loto_bingo` no projeto Neon `red-violet-87288642` foi inspecionado por catálogo: PostgreSQL 18, schema `public`, zero tabelas/views de negócio no momento da inspeção.

## 2. Comparação estrutural

| Área | Schema legado documentado | Novo modelo proposto | Decisão |
|---|---|---|---|
| Rodadas | `Rodadas`, status e muitos campos operacionais/financeiros | `game_rounds`, `round_state_transitions` | Separar estado de dados financeiros; máquina versionada |
| Bolas | `BolasRodada`, campos Chave/ID_Rodada/BolaNum/BolaSorteada/Fl_Cancelada | `draw_events`, `round_events`, `outbox_messages` | Evento imutável, ordinal e idempotência |
| Cartelas | `Cartelas`, 16 colunas Bola01..Bola16 | `cards`, `card_positions` | Normalizar 15 posições; não replicar colunas posicionais |
| Participantes | `Rodada_Jogadores` | `players`, `round_participants`, `card_assignments` | Relações explícitas e FKs |
| Padrões | `Rodada_Jogadas`, `Cd_Jogada` | `winning_pattern_versions`, `pattern_positions` | Catálogo versionado; códigos legados não presumidos |
| Ganhadores | `GanhadoresRodada` | `winner_claims`, `winner_results` | Separar reivindicação de validação autoritativa |
| Premiações | `Vl_Premio` e campos históricos | `awards` simbólicos/não monetários | Não migrar fluxo financeiro |
| Salas | Contratos espalhados no legado | `rooms`, `room_memberships` | Domínio explícito |
| Auditoria | Campos de cancelamento/status e logs dispersos | `audit_events`, hash encadeado | Append-only e ator identificado |
| Concorrência | Sem PK/FK/UNIQUE/índices no clone consultado | PK/FK/UNIQUE/CHECK/índices | Integridade relacional nova |
| Procedures | Zero routines no clone consultado; corpos centrais ausentes | Serviços de aplicação + transações SQL explícitas | Não importar procedures |

## 3. Defeitos estruturais observados no clone legado

O relatório documenta 177 tabelas base e 788 constraints, compostas por 261 CHECK e 527 NOT NULL; zero PK, FK, UNIQUE, índices ou routines no schema consultado. As tabelas críticas verificadas estavam vazias. Isso descreve somente o clone PostgreSQL auditado, não o SQL Server original.

Consequências:
- não copiar o schema legado como base de produção;
- não assumir integridade relacional a partir de nomes de colunas;
- reconstruir chaves e cardinalidades com base em contratos e evidências;
- evitar campos genéricos/duplicados sem semântica clara;
- manter o histórico financeiro legado fora do MVP.

## 4. Modelo relacional novo — entidades propostas

### Identidade e acesso
- `app_users`: sujeito externo OIDC, estado e timestamps.
- `app_roles`, `app_user_roles`: papéis e associação.
- `player_profiles`: perfil de jogador separado da identidade.
- `user_sessions`: somente se a estratégia de sessão exigir persistência local.

### Organização do jogo
- `rooms`, `room_memberships`.
- `game_sessions`: agenda/instância de jogo dentro da sala.
- `game_modes`: código e versão da modalidade.
- `game_rule_versions`: regras imutáveis aplicadas a cada rodada.
- `game_rounds`: estado e referência à versão de regras.

### Cartelas
- `card_templates`: código, versão, quantidade de posições e grupos.
- `cards`: instância de cartela e identificador público não previsível.
- `card_positions`: 15 registros por cartela, com `position_index` e `group_index`; número pode permanecer pendente até aprovação da distribuição.
- `card_assignments`: associação da cartela ao jogador e rodada.
- `card_marks`: projeção derivada dos eventos; não é fonte de verdade do sorteio.

### Sorteio e auditoria
- `draw_events`: número 1..90, ordinal, evento e instante UTC.
- `round_events`: log append-only de transições e eventos de domínio.
- `idempotency_records`: escopo, chave e resposta persistida.
- `outbox_messages`: eventos prontos para publicação após commit.
- `audit_events`: ator, ação, alvo, motivo, correlation ID e hash.

### Apuração
- `winning_pattern_versions`, `pattern_positions`: padrões configuráveis e versionados.
- `winner_claims`: reivindicações recebidas.
- `winner_results`: resultado validado pelo servidor.
- `awards`: prêmio simbólico/não monetário e estado de concessão.

## 5. Constraints e invariantes pretendidos

- PK em todas as entidades.
- FK explícita em todas as relações de domínio.
- `UNIQUE(game_round_id, draw_sequence)`.
- `UNIQUE(game_round_id, drawn_number)`.
- `CHECK(drawn_number BETWEEN 1 AND 90)`.
- `UNIQUE(card_id, position_index)`.
- `CHECK(position_index BETWEEN 1 AND 15)`.
- `CHECK(group_index BETWEEN 1 AND 3)`.
- `CHECK(position_index` associado deterministicamente ao grupo correspondente, a formalizar na migration.
- atribuição de cartela única por contexto conforme política aprovada.
- chaves idempotentes únicas por ator/operação.
- índices por rodada/ordem, sala/estado, jogador/rodada e outbox pendente.
- eventos e auditoria sem UPDATE/DELETE para o papel runtime.
- restrições de números por posição da cartela não serão inventadas antes da distribuição formal.

A cardinalidade de 15 posições deve ser validada por serviço/transação ou mecanismo de constraint diferida cuidadosamente testado; um CHECK simples não pode validar contagem de linhas de outra tabela.

## 6. Códigos iniciais do novo domínio

Os códigos abaixo são identificadores novos da aplicação, não equivalentes presumidos aos códigos legados:

| Código novo | Significado | Estado |
|---|---|---|
| `GAME_LOTO_90` | Modalidade LOTO 90 bolas | Aprovado para MVP |
| `CARD_15_G3X5` | Cartela 15 posições, 3 grupos de 5 | Estrutura aprovada |
| `ROUND_DRAFT` | Rodada em preparação | Proposta |
| `ROUND_READY` | Pronta para abertura | Proposta |
| `ROUND_OPEN` | Rodada aberta | Proposta |
| `ROUND_PAUSED` | Pausada | Proposta |
| `ROUND_DRAWING` | Sorteio em andamento | Proposta |
| `ROUND_FINALIZING` | Apuração em andamento | Proposta |
| `ROUND_COMPLETED` | Concluída | Proposta |
| `ROUND_CANCELLED` | Cancelada | Proposta |
| `EVENT_BALL_DRAWN` | Bola persistida/sorteada | Proposta |
| `EVENT_ROUND_PAUSED` | Rodada pausada | Proposta |
| `EVENT_ROUND_RESUMED` | Rodada retomada | Proposta |
| `PATTERN_LINE` | Padrão Linha | Pendente de regra |
| `PATTERN_BINGO` | Padrão Bingo | Pendente de regra |

Códigos são estáveis e localizados por catálogo; rótulos de interface não são armazenados como lógica. Os estados propostos precisam de validação antes da migration de domínio.

## 7. O que não será copiado

- Colunas legadas `Bola01..Bola16`.
- Campos financeiros, saldo, crédito, saque, IR, receita e pagamentos.
- Códigos `Cd_Jogada=10/11` como regra oficial sem reconciliação.
- Procedures SQL ausentes.
- flags legadas cujo efeito não foi confirmado.
- tabelas sem relação ou finalidade comprovada.

## 8. Resultado da comparação

**Novo Neon: isolado, pronto e vazio.**  
**Schema legado: usado apenas como relatório documental.**  
**Modelo novo: normalizado e versionável; ainda conceitual.**  
**Migrations: não aplicadas nesta fase.**  
**Production: HOLD.**
