# Fase 01 — catálogo de requisitos e rastreabilidade

Projeto: NEA Loto Bingo Online  
Data: 19/12/2026  
Ramificação: `platform/online-foundation`  
Estado: **REQUISITOS EM REVISÃO — NÃO LIBERA REGRAS NÃO CONFIRMADAS**  
Produção: **BLOQUEADA**

## 1. Convenções

Prioridades:
- **P0:** integridade, segurança ou operação essencial; bloqueia homologação.
- **P1:** necessário ao primeiro produto funcional.
- **P2:** evolução posterior ao MVP.

Situação das evidências:
- **CONFIRMADO:** observado diretamente em fonte, código ou estrutura.
- **PROPOSTO:** requisito novo da arquitetura.
- **PENDENTE:** depende de regra ou fonte ainda não disponível.
- **FORA DO ESCOPO:** não implementar sem autorização específica.

## 2. Objetivo do produto

Construir plataforma de bingo on-line para entretenimento, com arquitetura cliente/servidor, salas multiusuário, rodadas, cartelas, sorteio auditável, validação de padrões, premiações configuráveis não monetárias, painel público e histórico.

Não presumir apostas, dinheiro real, carteira, depósitos, saques, crédito ou pagamentos. Compra/venda de cartelas não integra o MVP até decisão formal e análise independente. O MVP prevê distribuição gratuita e controlada.

## 3. Requisitos funcionais

### Identidade e acesso

| Identificador | Requisito | Prioridade | Situação | Aceite |
|---|---|---:|---|---|
| FR-IAM-001 | Registrar e autenticar usuários | P0 | Proposto | Login, saída e revogação testados |
| FR-IAM-002 | Administrar papéis e permissões | P0 | Proposto | Testes positivos e negativos por papel |
| FR-IAM-003 | Separar conta de usuário e perfil de jogador | P1 | Proposto | Associação conforme regra aprovada |
| FR-IAM-004 | Autorizar no servidor chamadas REST e tempo real | P0 | Proposto | Cliente não invoca comandos de operador/admin |
| FR-IAM-005 | Gerenciar sessão, expiração e revogação | P0 | Proposto | Sessão revogada perde acesso dentro do prazo aprovado |

Papéis iniciais propostos: Administrador, Operador, Auditor, Jogador e Visitante/Painel público. A matriz definitiva será explícita; não inferir hierarquia pelo nome.

### Salas, sessões e rodadas

| Identificador | Requisito | Prioridade | Situação | Aceite |
|---|---|---:|---|---|
| FR-ROOM-001 | Criar, editar, abrir, fechar e arquivar salas | P1 | Proposto | Transições autorizadas e auditadas |
| FR-ROOM-002 | Controlar participantes e capacidade da sala | P1 | Proposto | Limites e concorrência testados |
| FR-SESSION-001 | Criar sessões e agendas de jogo | P1 | Proposto | Sessão vinculada a sala e modalidade |
| FR-ROUND-001 | Criar rodada com versão imutável das regras | P0 | Pendente de formalização | Versão registrada |
| FR-ROUND-002 | Controlar ciclo de vida da rodada | P0 | Pendente | Testes de todas as transições aprovadas |
| FR-ROUND-003 | Pausar, interromper, retomar ou cancelar com autorização | P0 | Legado parcial | Efeitos legados não totalmente comprovados |
| FR-ROUND-004 | Recuperar estado após reinício | P0 | Proposto | Estado reconstruído por eventos persistidos |

### Cartelas

| Identificador | Requisito | Prioridade | Situação | Aceite |
|---|---|---:|---|---|
| FR-CARD-001 | Definir modalidades e modelos versionados | P0 | Pendente | Geometria e distribuição aprovadas |
| FR-CARD-002 | Gerar cartelas com identificador único | P0 | Proposto | Não duplicidade conforme regra aprovada |
| FR-CARD-003 | Validar faixa, posição e distribuição | P0 | Pendente | Testes de propriedades e casos inválidos |
| FR-CARD-004 | Associar cartela a jogador e rodada | P0 | Proposto | Chaves e unicidade verificadas |
| FR-CARD-005 | Distribuir cartelas gratuitamente e de forma controlada | P1 | Proposto | Histórico e autorização |
| FR-CARD-006 | Preservar histórico de cartela e alterações | P0 | Proposto | Auditoria reproduzível |

A evidência TypeLib de `ctrlCartela15.ocx` confirma 15 posições e processamento em três grupos de cinco. Não confirma distribuição numérica, geometria final ou padrão vencedor. O realce visual após quatro/cinco marcações não é regra de vitória.

### Sorteio e eventos

| Identificador | Requisito | Prioridade | Situação | Aceite |
|---|---|---:|---|---|
| FR-DRAW-001 | Gerar número elegível sem repetição na rodada | P0 | Legado: 1..90 confirmado | Limites e ausência de repetição |
| FR-DRAW-002 | Usar gerador criptograficamente seguro | P0 | Proposto | Revisão técnica da fonte de aleatoriedade |
| FR-DRAW-003 | Persistir número/evento antes da transmissão | P0 | Proposto | Testes de falha antes/depois do commit |
| FR-DRAW-004 | Serializar comandos concorrentes por rodada | P0 | Proposto | Um único ordinal por operação |
| FR-DRAW-005 | Registrar sequência monotônica e instante UTC | P0 | Proposto | Restrição e reconciliação |
| FR-DRAW-006 | Garantir idempotência do comando | P0 | Proposto | Repetição retorna o mesmo evento |
| FR-DRAW-007 | Recuperar eventos por cursor após desconexão | P0 | Proposto | Sem perda nem duplicidade de estado |
| FR-DRAW-008 | Preservar trilha somente de acréscimo e integridade encadeada | P0 | Proposto | Alteração detectável |
| FR-DRAW-009 | Registrar operador, origem e justificativa | P0 | Proposto | Auditoria com ator e correlação |

O gerador legado usa VB6 `Randomize/Rnd` e não será reutilizado. O corpo T-SQL de `sp_SORTEIO` não foi recuperado.

### Marcações, padrões, ganhadores e premiações

| Identificador | Requisito | Prioridade | Situação | Aceite |
|---|---|---:|---|---|
| FR-MARK-001 | Marcar automaticamente números presentes na cartela | P0 | Proposto | Marcação derivada de eventos persistidos |
| FR-MARK-002 | Permitir correção manual somente com autorização e justificativa | P1 | Proposto | Ator, motivo e valores anterior/novo auditados |
| FR-PATTERN-001 | Versionar padrões vencedores por modalidade | P0 | Pendente | Catálogo validado com exemplos |
| FR-WIN-001 | Detectar possíveis ganhadores no servidor | P0 | Proposto | Não confiar no navegador |
| FR-WIN-002 | Validar reivindicação contra estado persistido | P0 | Proposto | Falso positivo rejeitado |
| FR-WIN-003 | Tratar empate e múltiplos ganhadores | P0 | Pendente | Cenários concorrentes aprovados |
| FR-AWARD-001 | Registrar premiação configurável após validação | P1 | Proposto | Não duplicar em repetição |
| FR-AWARD-002 | Manter histórico de concessão e retificação | P1 | Proposto | Auditoria completa |
| FR-AWARD-003 | Não introduzir fluxo financeiro por herança do legado | P0 | Fora do escopo | Sem carteira, saque ou pagamento |

A página ASP consultada apresenta os rótulos Linha/Bingo para códigos 10/11, mas não comprova máscaras nem catálogo completo. A finalização legada consulta ganhadores e atualiza prêmios individualmente; atomicidade não comprovada.

### Tempo real, painéis e histórico

- FR-RT-001 (P0): transmitir somente eventos de bola já confirmados.
- FR-RT-002 (P1): sincronizar painel, cartelas e estado por cursor.
- FR-RT-003 (P0): reconectar e recuperar eventos ausentes.
- FR-RT-004 (P2): exibir presença com minimização de dados.
- FR-HIST-001 (P1): consultar histórico com filtros e paginação autorizados.
- FR-PUBLIC-001 (P1): painel público somente leitura, sem comandos de alteração.

## 4. Requisitos não funcionais

| Identificador | Requisito | Prioridade | Verificação |
|---|---|---:|---|
| NFR-SEC-001 | TLS e gestão segura de segredos | P0 | Configuração e testes de conexão |
| NFR-SEC-002 | RBAC no servidor e menor privilégio no banco | P0 | Testes de negação e permissões |
| NFR-SEC-003 | Proteção contra CSRF, XSS, injeção SQL e abuso | P0 | Análises e testes negativos |
| NFR-SEC-004 | Sessões revogáveis e cookies seguros quando aplicável | P0 | Teste de ponta a ponta |
| NFR-DATA-001 | Integridade relacional com PK/FK/UNIQUE/CHECK | P0 | Migrações e testes |
| NFR-DATA-002 | Auditoria somente de acréscimo e retenção definida | P0 | Teste de imutabilidade e exportação |
| NFR-DATA-003 | Cópia de segurança e restauração verificada | P0 | Restauração completa isolada |
| NFR-REL-001 | Recuperar falhas sem perder/duplicar evento confirmado | P0 | Reinício e reconciliação |
| NFR-REL-002 | Verificações de saúde e observabilidade | P1 | Métricas, registros e rastreamento |
| NFR-PERF-001 | Aprovar metas de latência e capacidade antes do teste de carga | P0 | Metas aprovadas e teste reproduzível |
| NFR-SCALE-001 | Múltiplas instâncias sem sorteio duplicado | P0 | Teste distribuído |
| NFR-UX-001 | Interface adaptável e acessível | P1 | Testes WCAG aplicáveis |
| NFR-COMPAT-001 | Navegadores modernos em computadores e celulares | P1 | Matriz de navegadores |
| NFR-COMPAT-002 | Windows, Linux, macOS, Android e iOS via navegador/PWA | P1 | Matriz de dispositivos |
| NFR-COMPAT-003 | Painéis e TVs com navegador compatível, somente leitura | P2 | Testes por plataforma suportada |
| NFR-MAINT-001 | Arquitetura modular e contratos versionados | P1 | Testes de contrato |
| NFR-OBS-001 | Registros sem senhas, tokens ou dados sensíveis | P0 | Teste de ocultação |
| NFR-OPS-001 | Ambientes separados de desenvolvimento, homologação e produção | P0 | Segregação verificada |
| NFR-DATA-004 | Banco Neon exclusivo; proibir conexões ao legado e clone dbBingo | P0 | Lista de hosts permitidos e testes negativos |
| NFR-DATA-005 | Papel de execução sem DDL/propriedade; migração separada | P0 | Testes de privilégios |
| NFR-AUDIT-001 | Comparação do legado somente por relatórios/artefatos | P0 | Origem e configuração revisadas |

Metas de usuários simultâneos, p95, disponibilidade, RTO/RPO e retenção não serão inventadas; dependem de aprovação baseada em volume e orçamento.

## 5. Fora do escopo inicial

- Dinheiro real, apostas, depósitos, saques, carteira e pagamentos.
- Reutilização direta de procedimentos legados sem auditoria.
- Acesso direto do cliente ao PostgreSQL.
- Autoridade de sorteio ou validação no navegador.
- Microserviços distribuídos sem necessidade operacional comprovada.
- Aplicativos nativos separados antes de validar a PWA.

## 6. Decisões adotadas para o MVP

- LOTO de 90 bolas, universo de 1 a 90, sem repetição na rodada.
- Cartela canônica tradicional 3x9, com 15 números, três linhas e cinco números por linha.
- Cada coluna respeita sua faixa numérica de dezenas; os números crescem de cima para baixo na mesma coluna.
- A visão 3x5 é uma apresentação compacta dos mesmos 15 números, não uma cartela diferente. As duas apresentações são suportadas pelo cliente.
- Premiação tradicional em sequência: UMA_LINHA, DUAS_LINHAS e CARTELA_CHEIA.
- A apuração é executada no servidor na mesma transação da bola; todos os cartões vencedores no mesmo corte são persistidos.
- Marcação oficial é derivada das bolas persistidas. Solicitação manual é auditada e aceita somente quando o número pertence à cartela e já foi sorteado.
- O padrão de quatro marcas não é considerado vitória.

## 7. Bloqueios de aceite remanescentes

1. Homologação visual da matriz 3x9 e sua projeção 3x5 em dispositivos reais; equivalência visual com o legado não certificada.
2. Tratamento de rodada sem vencedor após 90 bolas (o encerramento automático após CARTELA_CHEIA já está implementado).
3. Teste de concorrência distribuída e reconciliação após falha durante publicação SignalR.
4. Relatório de reivindicações de ganhador, exportação de tentativas de marcação e fluxo formal de contestação.
5. OIDC real, claims/roles do tenant, testes HTTP 401/403 e testes E2E de navegador.
6. Aplicação das migrations 001–009 e criação dos papéis separados no Neon de homologação, ainda não executadas.
7. Hospedagem, SLO, RTO/RPO, backup/restauração e retenção aprovados.
8. Revisão do modelo de ameaças e rastreabilidade requisito → módulo → teste → evidência.

**Situação geral: PARCIAL.** As regras de cartela e premiação adotadas estão implementadas; homologação operacional e itens restantes continuam pendentes.
