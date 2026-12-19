# Fase 01 — registro de decisões e rastreabilidade

Projeto: NEA Loto Bingo Online  
Data: 19/12/2026  
Estado: **EM ABERTO — modalidade e estrutura da cartela aprovadas; demais decisões pendentes**  
Produção: **BLOQUEADA**

## 1. Premissas e evidências

| Identificador | Premissa | Evidência | Tratamento |
|---|---|---|---|
| ASM-001 | LOTO de 90 bolas, universo 1..90 | Decisão do responsável e fluxo legado | Substituída por DEC-GAME-001 aprovada |
| ASM-002 | Cartela de 15 posições em três grupos de cinco | Decisão do responsável e TypeLib | Estrutura aprovada; distribuição pendente |
| ASM-003 | Existem rótulos Linha e Bingo | Página `Jogo_Ganhador.asp`, códigos 10/11 | Máscaras e catálogo completo pendentes |
| ASM-004 | Cliente legado usa ADO/procedimentos | Vínculos recuperados no VB6 | Corpos T-SQL ausentes; não copiar sem revisão |
| ASM-005 | Distribuição gratuita no MVP | Escopo de entretenimento | Compra/pagamento fora do MVP |

## 2. Decisões funcionais

| Identificador | Decisão | Estado | Bloqueio |
|---|---|---|---|
| DEC-GAME-001 | LOTO de 90 bolas, 1..90, sem repetição | **APROVADA** em 19/12/2026 | Base do motor e cartelas |
| DEC-CARD-001 | 15 posições em três grupos de cinco | **APROVADA** para estrutura | Distribuição e geometria ainda pendentes |
| DEC-PATTERN-001 | Padrões vencedores | Pendente | Marcação e ganhadores |
| DEC-WIN-001 | Empates e múltiplos ganhadores | Pendente | Finalização e premiação |
| DEC-ROUND-001 | Encerramento da rodada | Pendente | Máquina de estados |
| DEC-ROUND-002 | Pausa, interrupção e retomada | Pendente | Operação |
| DEC-CARD-002 | Quantidade máxima de cartelas por jogador | Pendente | Distribuição |
| DEC-DIST-001 | Distribuição gratuita e controlada | Proposta para o MVP | Cadastro/atribuição |
| DEC-AWARD-001 | Premiação simbólica/não monetária | Proposta | Premiações |
| DEC-ACCESS-001 | Administrador, Operador, Auditor, Jogador e Painel público | Proposta | Controle de acesso |
| DEC-IAM-001 | Provedor OIDC e autenticação multifator | Pendente | Identidade |
| DEC-HOST-001 | Hospedagem persistente para API/SignalR | Pendente | Implantação |
| DEC-SLO-001 | Concorrência, latência, disponibilidade, RTO/RPO e retenção | Pendente | Testes e infraestrutura |
| DEC-PRIV-001 | Privacidade e retenção de dados | Pendente | Dados pessoais |

## 3. Decisões arquiteturais propostas

| Identificador | Proposta | Estado |
|---|---|---|
| ADR-001 | .NET 10 LTS e ASP.NET Core | Aprovação pendente |
| ADR-002 | React, TypeScript e PWA | Aprovação pendente |
| ADR-003 | PostgreSQL e EF Core/Npgsql | Proposta; privilégios e migrações pendentes |
| ADR-004 | SignalR com WebSocket preferencial | Proposta; topologia pendente |
| ADR-005 | Motor independente com CSPRNG | Proposta |
| ADR-006 | Monólito modular inicialmente | Proposta |
| ADR-007 | Caixa de saída transacional para publicação confiável | Proposta |
| ADR-008 | Eventos somente de acréscimo com cadeia de hashes | Proposta; chaves e ancoragem pendentes |
| ADR-009 | Neon dedicado, sem conexão ao legado | Provisionado; isolamento obrigatório |
| ADR-010 | Modelo relacional novo e normalizado | Documentado; migrações pendentes |
| ADR-011 | Componentes responsivos e códigos próprios | Catálogo proposto; implementação pendente |

## 4. Rastreabilidade inicial

| Requisito | Módulo | Testes obrigatórios | Evidência |
|---|---|---|---|
| FR-IAM-001..005 | Identidade e acesso | Login, saída, revogação e permissões | Modelo de ameaças |
| FR-ROOM-001..002 | Salas | Ciclo de vida e concorrência de participantes | Processos e estados |
| FR-ROUND-001..004 | Rodadas | Transições, reinício e idempotência | Processos e estados |
| FR-CARD-001..006 | Cartelas | Distribuição, estrutura, unicidade e atribuição | Evidências de cartela |
| FR-DRAW-001..009 | Motor de sorteio | Limites, ausência de repetição, concorrência, falhas e recuperação | Evidências de sorteio |
| FR-MARK-001..002 | Marcações | Projeção e correção autorizada | Regras de cartela |
| FR-PATTERN-001 | Padrões | Casos positivos e negativos por versão | Catálogo de padrões a aprovar |
| FR-WIN-001..003 | Ganhadores | Reivindicação, validação e empate | Regras de apuração a aprovar |
| FR-RT-001..004 | Tempo real | Reconexão, cursor, duplicidade e ordenação | Arquitetura |
| FR-AUDIT-001 | Auditoria | Integridade, acesso e exportação | Modelo de ameaças |

A matriz será ampliada com identificadores de testes e evidências reais após a implementação. Não registrar teste como aprovado antes da execução.

## 5. Banco e interface

- Projeto Neon exclusivo `nea-loto-bingo-online`, PostgreSQL 18.7, banco `nea_loto_bingo`.
- NFR-DATA-004 proíbe conexão ao SQL Server legado, projeto Neon `sorteio` e clone `dbbingo`.
- Novo modelo usa `cards` e `card_positions`, sem reproduzir colunas `Bola01..Bola16`.
- Catálogo de códigos, estados e componentes está documentado em português nos documentos complementares.
- Nenhuma migração de domínio foi aplicada.

## 6. Decisões bloqueadoras adicionais

A inspeção do controle legado confirma realce visual por grupos de cinco; esse realce não é padrão vencedor. Os códigos 10/11 aparecem como rótulos Linha/Bingo em uma página específica, mas não revelam máscaras, progressão, coexistência, precedência ou empate.

| Identificador | Pergunta | Estado | Evidência/aceite necessário |
|---|---|---|---|
| DEC-CARD-003 | Distribuição dos 90 números nas 15 posições e grupos | Em aberto | Regra recuperada ou nova regra aprovada, com exemplos |
| DEC-CARD-004 | Geometria visual final | Em aberto | Aprovar grupos, ordem de leitura, acessibilidade e telas |
| DEC-PATTERN-001 | Posições que formam Linha e Bingo | Em aberto | Máscaras e casos positivos/negativos aprovados |
| DEC-PATTERN-002 | Progressão, coexistência e precedência | Em aberto | Regra versionada |
| DEC-WIN-001 | Empate e múltiplos ganhadores | Em aberto | Política de simultaneidade aprovada |
| DEC-ROUND-003 | Fim das 90 bolas sem vencedor | Em aberto | Regra de encerramento aprovada |

Nenhuma regra será inferida do estado visual ActiveX ou de códigos legados sem o corpo dos procedimentos e aprovação do produto.

**Situação: PARCIAL.**
