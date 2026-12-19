# Fase 01 — Catálogo de requisitos e rastreabilidade

Projeto: NEA Loto Bingo Online
Data: 2026-12-19
Baseline Git: `platform/online-foundation`
Status: **BASELINE DE REQUISITOS EM REVISÃO — NÃO LIBERA DESENVOLVIMENTO DE REGRAS NÃO CONFIRMADAS**
Production: **HOLD**

## 1. Convenções

Prioridade:
- **P0:** integridade, segurança ou operação essencial; bloqueia homologação.
- **P1:** necessário ao primeiro produto funcional.
- **P2:** evolução após MVP.

Evidência:
- **CONFIRMADO:** observado diretamente em fonte/código/schema.
- **PROPOSTO:** requisito novo para a arquitetura moderna.
- **PENDENTE:** depende de regra de negócio ou fonte legada ausente.
- **FORA DO ESCOPO:** não será implementado sem autorização específica.

## 2. Contexto e objetivo do produto

Construir uma plataforma de bingo online para entretenimento, com cliente/servidor, salas multiusuário, rodadas, cartelas, sorteio auditável, validação de padrões, premiações configuráveis não monetárias, painel público e histórico.

Não presumir aposta, dinheiro real, carteira, depósitos, saques, crédito ou pagamento. Funcionalidade de compra/venda de cartelas não integra o MVP até decisão formal e análise independente. O MVP deve permitir distribuição gratuita/controlada de cartelas.

## 3. Requisitos funcionais

### Identidade, jogadores e acesso

| ID | Requisito | Prioridade | Evidência/estado | Critério de aceite |
|---|---|---:|---|---|
| FR-IAM-001 | Registrar e autenticar usuários | P0 | PROPOSTO | Fluxos de login/logout/revogação testados |
| FR-IAM-002 | Administrar papéis e permissões | P0 | PROPOSTO | Testes positivos e negativos por papel |
| FR-IAM-003 | Separar conta de usuário e perfil de jogador | P1 | PROPOSTO | Um usuário pode ter perfil de jogador conforme regra aprovada |
| FR-IAM-004 | Aplicar autorização server-side em REST e tempo real | P0 | PROPOSTO | Cliente não consegue invocar comando de operador/admin |
| FR-IAM-005 | Gerenciar sessão, expiração e revogação | P0 | PROPOSTO | Sessão revogada perde acesso imediatamente ou dentro do SLA definido |

Papéis iniciais propostos: Administrador, Operador, Auditor, Jogador e Visitante/Painel público. Permissões finais serão matriz explícita; não inferir hierarquia apenas pelo nome.

### Salas, sessões e rodadas

| ID | Requisito | Prioridade | Estado | Critério de aceite |
|---|---|---:|---|---|
| FR-ROOM-001 | Criar, editar, abrir, fechar e arquivar salas | P1 | PROPOSTO | Transições autorizadas e auditadas |
| FR-ROOM-002 | Controlar membros e capacidade da sala | P1 | PROPOSTO | Limite e concorrência testados |
| FR-SESSION-001 | Criar sessões/agendas de jogo | P1 | PROPOSTO | Agenda ligada a sala e modalidade |
| FR-ROUND-001 | Criar rodada com modalidade/versionamento | P0 | PROPOSTO | Rodada registra versão imutável das regras |
| FR-ROUND-002 | Controlar ciclo de vida da rodada | P0 | PENDENTE de confirmação | Testes de todas as transições aprovadas |
| FR-ROUND-003 | Pausar, interromper, retomar ou cancelar com autorização | P0 | LEGADO PARCIAL | Efeitos legados ainda não totalmente comprovados |
| FR-ROUND-004 | Recuperar estado da rodada após reinício | P0 | PROPOSTO | Snapshot/eventos reconstroem estado consistente |

### Cartelas

| ID | Requisito | Prioridade | Estado | Critério de aceite |
|---|---|---:|---|---|
| FR-CARD-001 | Definir modalidades e templates versionados | P0 | PENDENTE | Regra geométrica e distribuição aprovadas |
| FR-CARD-002 | Gerar cartelas com identificador único | P0 | PROPOSTO | Não duplicidade conforme escopo da modalidade |
| FR-CARD-003 | Validar faixa, posição e distribuição dos números | P0 | PENDENTE | Testes de propriedade e casos inválidos |
| FR-CARD-004 | Associar cartela a jogador e rodada | P0 | PROPOSTO | FK e regras de unicidade verificadas |
| FR-CARD-005 | Distribuir cartelas gratuitamente/controladas | P1 | PROPOSTO | Histórico de distribuição e autorização |
| FR-CARD-006 | Preservar histórico de cartela e alterações | P0 | PROPOSTO | Auditoria reproduzível |

Evidência legada relevante: TypeLib de `ctrlCartela15.ocx` declara `NumerosCartela(SAFEARRAY(BSTR) unidimensional de 15 posições, máscara Integer, BSTR opcional)`. A máscara é processada em três grupos de cinco; a reconstrução visual representa três fileiras de cinco, mas a equivalência dinâmica da geometria não está certificada. A rotina `Sorteado(Long)` realça posições restantes de um grupo quando quatro ou cinco estão marcadas; isso não prova padrão vencedor.

### Sorteio e eventos

| ID | Requisito | Prioridade | Estado | Critério de aceite |
|---|---|---:|---|---|
| FR-DRAW-001 | Gerar número elegível sem repetição por rodada | P0 | LEGADO: 1..90 confirmado para um fluxo | Teste de conjunto, limites e ausência de repetição |
| FR-DRAW-002 | Usar CSPRNG no novo motor | P0 | PROPOSTO | Revisão de implementação e testes de fonte |
| FR-DRAW-003 | Persistir número/evento antes de broadcast | P0 | PROPOSTO | Teste falha antes/depois do commit |
| FR-DRAW-004 | Serializar comandos concorrentes por rodada | P0 | PROPOSTO | Teste concorrente com um único ordinal |
| FR-DRAW-005 | Registrar sequência monotônica e instante UTC | P0 | PROPOSTO | Constraint e reconciliação |
| FR-DRAW-006 | Garantir idempotência de comando | P0 | PROPOSTO | Retry retorna mesmo evento |
| FR-DRAW-007 | Recuperar eventos por cursor após desconexão | P0 | PROPOSTO | Cliente recebe lacunas sem perder nem duplicar estado |
| FR-DRAW-008 | Preservar trilha append-only e integridade encadeada | P0 | PROPOSTO | Alteração detectável e auditoria de hash |
| FR-DRAW-009 | Registrar operador, origem e motivo para ações administrativas | P0 | PROPOSTO | Auditoria contém ator e correlação |

Evidência legada: `Sorteio.exe` inicia vetor 1..90 e embaralha com Fisher–Yates descendente usando `Randomize/Rnd` do VB6. O cliente chama `sp_SORTEIO` por bola. A rotina antiga não usa CSPRNG. O corpo T-SQL da procedure não foi recuperado, portanto sua persistência e atomicidade permanecem desconhecidas.

### Marcações, padrões, ganhadores e premiações

| ID | Requisito | Prioridade | Estado | Critério de aceite |
|---|---|---:|---|---|
| FR-MARK-001 | Marcar automaticamente números presentes na cartela | P0 | PROPOSTO | Marcações derivadas dos eventos persistidos |
| FR-MARK-002 | Permitir correção manual somente por papel autorizado e com justificativa | P1 | PROPOSTO | Ator, motivo e valor anterior/novo auditados |
| FR-PATTERN-001 | Versionar padrões vencedores por modalidade | P0 | PENDENTE | Catálogo validado com exemplos |
| FR-WIN-001 | Detectar possíveis ganhadores no servidor | P0 | PROPOSTO | Não confiar em declaração do navegador |
| FR-WIN-002 | Registrar reivindicação e validar contra estado persistido | P0 | PROPOSTO | Falso positivo rejeitado |
| FR-WIN-003 | Tratar empates/múltiplos ganhadores conforme regra formal | P0 | PENDENTE | Cenários concorrentes aprovados |
| FR-AWARD-001 | Registrar premiação configurável após validação | P1 | PROPOSTO | Não duplica em retry |
| FR-AWARD-002 | Manter histórico de concessão/estorno administrativo | P1 | PROPOSTO | Auditoria completa |
| FR-AWARD-003 | Não introduzir fluxo financeiro por herança do legado | P0 | FORA DO ESCOPO | Nenhuma carteira, saque ou pagamento no MVP |

Evidência legada: `GanhadoresRodada` é consultada por rodada/jogada no ASP `Jogo_Ganhador.asp`; os códigos `Cd_Jogada=10` e `11` são apresentados como Linha e Bingo nessa página. Isso é evidência de rótulos daquele fluxo web legado, não catálogo completo de modalidades/padrões. O cliente VB6 finaliza chamando `sp_FinalizaRodada`, consulta ganhadores e atualiza `Jogador.Premios`; a atomicidade dessa sequência não está comprovada.

### Tempo real, painéis e histórico

| ID | Requisito | Prioridade | Estado | Critério de aceite |
|---|---|---:|---|---|
| FR-RT-001 | Publicar eventos de bola confirmados | P0 | PROPOSTO | Nenhum broadcast sem commit |
| FR-RT-002 | Sincronizar painel, cartelas e estado da rodada | P1 | PROPOSTO | Clientes convergem para o mesmo cursor |
| FR-RT-003 | Reconectar e recuperar eventos ausentes | P0 | PROPOSTO | Teste de rede intermitente |
| FR-RT-004 | Exibir presença/participantes autorizados | P2 | PROPOSTO | Dados mínimos e proteção de privacidade |
| FR-HIST-001 | Consultar histórico de rodadas e resultados | P1 | PROPOSTO | Filtros autorizados e paginação |
| FR-PUBLIC-001 | Disponibilizar painel público somente leitura | P1 | PROPOSTO | Sem comandos de alteração expostos |

## 4. Requisitos não funcionais

| ID | Requisito | Prioridade | Critério verificável |
|---|---|---:|---|
| NFR-SEC-001 | TLS em trânsito e gestão segura de segredos | P0 | Scanner/configuração e testes de conexão |
| NFR-SEC-002 | RBAC server-side e menor privilégio no banco | P0 | Testes de negação e grants |
| NFR-SEC-003 | Proteção contra CSRF, XSS, SQL injection e abuso de API | P0 | SAST/DAST e testes negativos |
| NFR-SEC-004 | Sessões revogáveis e cookies seguros quando aplicável | P0 | E2E de sessão |
| NFR-DATA-001 | Integridade relacional com PK/FK/UNIQUE/CHECK | P0 | Migrations e testes de constraints |
| NFR-DATA-002 | Auditoria append-only e retenção definida | P0 | Teste de não alteração e export |
| NFR-DATA-003 | Backup e restauração verificada | P0 | Restore completo em ambiente isolado |
| NFR-REL-001 | Recuperação de falha sem perda/duplicação de evento confirmado | P0 | Chaos/restart e reconciliação |
| NFR-REL-002 | Health checks e observabilidade | P1 | Métricas, logs e tracing verificados |
| NFR-PERF-001 | Definir metas de latência, concorrência e capacidade antes do load test | P0 | SLOs aprovados e teste reproduzível |
| NFR-SCALE-001 | Suportar múltiplas instâncias sem sorteio duplo | P0 | Teste multi-instância e lock compartilhado |
| NFR-UX-001 | Layout responsivo e acessível | P1 | Testes WCAG aplicáveis, teclado e leitores |
| NFR-COMPAT-001 | Navegadores modernos desktop/mobile | P1 | Matriz de browsers e E2E |
| NFR-COMPAT-002 | Windows/Linux/macOS via navegador; Android/iOS via navegador/PWA | P1 | Matriz de dispositivos |
| NFR-COMPAT-003 | Smart TVs/painéis com navegador compatível, em modo leitura | P2 | Teste por modelo/plataforma suportada |
| NFR-MAINT-001 | Arquitetura modular e contratos versionados | P1 | Testes de contrato e revisão de dependências |
| NFR-OBS-001 | Logs sem senha, token ou dados sensíveis | P0 | Teste de redaction |
| NFR-OPS-001 | Ambientes separados Development, Preview/Homologação e Production | P0 | Configuração e segregação verificadas |
| NFR-DATA-004 | Banco exclusivo do NEA no Neon; proibir conexões ao SQL Server legado e ao clone dbBingo | P0 | Revisão de secrets/configuração, allowlist de hosts e testes negativos |
| NFR-DATA-005 | API usa papel runtime sem DDL/ownership; migrations com papel separado | P0 | Testes de grants e conexão por papel |
| NFR-AUDIT-001 | Comparações do legado somente por relatórios/artefatos exportados, sem conexão | P0 | Evidência de origem e revisão de configuração |

Metas quantitativas (SLO, usuários simultâneos, p95, RTO/RPO, retenção) não serão inventadas; devem ser aprovadas com base no volume esperado e orçamento.

## 5. Fora do escopo inicial

- Dinheiro real, apostas, depósito, saque, carteira ou pagamentos.
- Reutilização direta de procedures legadas sem auditoria.
- Acesso direto do cliente ao PostgreSQL.
- Autoridade de sorteio ou validação de ganhador no navegador.
- Microserviços distribuídos antes de existir necessidade operacional.
- Aplicativos nativos separados antes de validar PWA e requisitos de loja/notificações.
- Importação de dados pessoais/financeiros reais para desenvolvimento.

## 6. Baseline funcional aprovada para o MVP — modalidade e estrutura da cartela

**Decisões do responsável pelo produto, registradas em 2026-12-19:**
- Modalidade exclusiva do MVP: **LOTO de 90 bolas**, com universo numérico de 1 a 90 e sem repetição dentro da rodada.
- Estrutura da cartela: **15 posições numéricas, organizadas em três grupos de cinco**.
- A baseline aprova a modalidade e a estrutura/agrupamento; não aprova ainda a distribuição numérica por posição, a geometria visual exata, nem padrões vencedores.
- A implementação deve versionar essas regras e não inferir colunas, faixas por grupo, células livres ou ordem visual sem evidência/aprovação adicional.

Continuam bloqueando a implementação do gerador/validador:
1. Distribuição de números por posição/grupo e algoritmo de geração de cartela.
2. Geometria visual final e semântica de cada grupo.
3. Padrões vencedores e códigos oficiais; reconciliar Linha/Bingo com CadJogada e demais fontes.
4. Se padrões podem coexistir na mesma rodada e qual a precedência.
5. Empate, simultaneidade e ordem de reivindicações.
6. Encerramento automático/manual e limite de bolas aplicável.
7. Política de pausa, cancelamento e retomada.
8. Critério de validação e contestação.

## 7. Critérios de aceite da Fase 01

A Fase 01 somente será ACCEPTED quando:
- inventário de repositórios e aplicações revisado;
- evidências legadas separadas de inferências;
- requisitos funcionais e não funcionais aprovados;
- processos e máquina de estados aprovados;
- modalidade, cartela e padrões vencedores formalizados;
- ADRs de stack, persistência, realtime, identidade e deployment aprovados;
- threat model revisado;
- matriz de rastreabilidade requisito → módulo → teste → evidência publicada;
- riscos P0 resolvidos ou formalmente aceitos.

Estado atual: **PARTIAL**. Modalidade LOTO 90 e estrutura 15 posições/3 grupos de cinco aprovadas. Distribuição dos números, padrões vencedores, empate e transições ainda precisam de confirmação.


## 8. Baseline de dados e UX aprovada/proposta

- Banco exclusivo provisionado: Neon `nea-loto-bingo-online`, PostgreSQL 18.7, database `nea_loto_bingo`; schema `public` vazio na inspeção inicial.
- NFR-DATA-004 proíbe conexão ao SQL Server legado, ao projeto Neon `sorteio` e ao clone `dbbingo` pela aplicação nova.
- Modelo proposto normaliza cartelas como `cards` + `card_positions` (15 posições, três grupos de cinco), sem colunas posicionais `Bola01..Bola16`.
- Catálogo de códigos novos, estados propostos e componentes de UI está documentado em `DATABASE-COMPARISON-AND-NEW-MODEL.md` e `MVP-UI-COMPONENT-CATALOG.md`.
- Migrations de domínio não foram aplicadas; aguardam Fase 03 e aprovação das regras de distribuição e apuração.


## 8. Esclarecimento de descoberta — marcação versus apuração (2026-12-19)

A inspeção do controle legado `ctrlCartela15.ocx` confirma um estado de realce visual por grupo de cinco; o estado “armado” após quatro/cinco marcas não é um padrão vencedor. Os requisitos FR-MARK-001 e FR-PATTERN-001 são independentes: marcações derivam dos eventos de bola; a apuração avalia máscaras versionadas no servidor. Nenhuma UI, cor, animação ou indicador de cartela pode declarar ganhador sem validação autoritativa.

A página ASP legada apresenta rótulos Linha/Bingo para códigos 10/11, mas não revela máscaras nem regra completa. FR-PATTERN-001 e FR-WIN-003 permanecem PENDENTES. O documento [LEGACY-CARD-DRAW-WINNING-RULES-EVIDENCE.md](LEGACY-CARD-DRAW-WINNING-RULES-EVIDENCE.md) registra a proveniência e as limitações.
