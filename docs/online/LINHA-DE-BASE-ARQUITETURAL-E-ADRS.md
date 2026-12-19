# NEA Loto Bingo Online — linha de base arquitetural e decisões técnicas

Data: 19/12/2026  
Estado: **PROPOSTA TÉCNICA PARA REVISÃO — NÃO REPRESENTA IMPLEMENTAÇÃO EXISTENTE**  
Produção: **BLOQUEADA**

## ADR-001 — Servidor e API

**Proposta:** .NET 10 LTS e ASP.NET Core Web API.

Motivos: tipagem forte, contratos explícitos, API REST, autenticação, autorização, verificações de saúde, tarefas em segundo plano e separação entre Domínio, Aplicação, Infraestrutura e API.

Alternativa considerada: Python + FastAPI. É tecnicamente viável; a proposta atual prioriza backend fortemente tipado e integração de SignalR, injeção de dependência, middleware e serviços hospedados.

Situação: aprovação pendente; validar SDK, ambiente e dependências no início da Fase 02.

## ADR-002 — Cliente multiplataforma

**Proposta:** React + TypeScript como cliente web responsivo e aplicativo web instalável (PWA).

- Navegadores de computador e celular como primeira plataforma.
- Interface adaptável a tablets, painéis e televisores com navegador compatível.
- Instalação PWA onde houver suporte.
- Acessibilidade por teclado, foco, contraste e leitores de tela.
- Aplicativos PySide6 permanecem separados e poderão consumir API por adaptadores HTTP/SignalR após estabilização dos contratos.
- Aplicativos nativos Android/iOS somente após validar PWA e requisitos de distribuição/notificações.
- Regras do jogo nunca serão duplicadas no cliente.

## ADR-003 — Persistência

**Proposta:** PostgreSQL em versão suportada e fixada no ambiente.

- EF Core + Npgsql ou SQL parametrizado em repositórios específicos.
- Migrações versionadas e revisadas.
- Papéis separados: proprietário, migrador, execução e leitor de auditoria.
- Papel de execução sem privilégios de definição de estrutura.
- TLS fora de ambientes locais descartáveis.
- Restrições e transações como última linha de integridade.
- Cópia de segurança com teste de restauração.

A versão final será registrada na Fase 02 após validar driver, ambiente e hospedagem.

## ADR-004 — Comunicação em tempo real

**Proposta:** ASP.NET Core SignalR, WebSocket como transporte preferencial e alternativas conforme plataforma.

REST responde por comandos e consultas duráveis. SignalR transmite notificações derivadas de eventos já confirmados no banco. Nunca transmitir bola antes do commit.

Cada evento terá identificador, rodada, sequência monotônica, tipo, data UTC, versão do esquema e hashes anterior/atual. Reconexão envia último cursor conhecido e recupera lacunas por REST.

## ADR-005 — Motor de sorteio

Biblioteca de domínio independente de interface, HTTP e ORM.

- CSPRNG da API criptográfica do ambiente.
- Seleção sem reposição no conjunto configurado.
- Limites definidos por modalidade versionada.
- Gravação transacional serializada por rodada.
- Unicidade de rodada/sequência e rodada/número.
- Controle de concorrência no servidor.
- Persistência antes da transmissão.
- Eventos somente de acréscimo e cadeia SHA-256 para detectar alteração posterior.
- Repetição idempotente por chave.
- Recuperação de clientes por cursor.

O cliente nunca escolhe, calcula ou confirma a bola. Jogadores não terão permissão de executar sorteio.

## ADR-006 — Arquitetura inicial

Monólito modular, com fronteiras claras. Separar serviços somente quando carga, isolamento ou operação justificarem.

Módulos de domínio:
1. Identidade e acesso.
2. Jogadores.
3. Salas.
4. Sessões.
5. Rodadas.
6. Cartelas.
7. Motor de sorteio.
8. Marcações.
9. Padrões vencedores.
10. Ganhadores e premiações.
11. Tempo real.
12. Auditoria.
13. Relatórios.
14. Administração.

Infraestrutura: API REST, hubs SignalR, PostgreSQL, tarefas em segundo plano, observabilidade, integração contínua e ambientes segregados.

## 1. Fluxo crítico do sorteio

1. Operador autenticado solicita próxima bola de rodada aberta.
2. API valida papel, estado, modalidade, limite e chave idempotente.
3. Serviço obtém bloqueio transacional da rodada.
4. Motor gera número elegível com CSPRNG e verifica ausência de repetição.
5. Transação grava evento, número, sequência e auditoria.
6. Banco confirma a transação.
7. Caixa de saída/publicador transmite pelo SignalR.
8. Clientes atualizam painel/cartelas; desconectados recuperam pelo cursor.
9. Validador consulta somente números e marcações persistidos.

Falha antes do commit: nenhum evento é publicado. Falha depois do commit e antes da transmissão: caixa de saída reprocessa o mesmo evento. Repetição da mesma chave idempotente retorna resultado já persistido.

## 2. Modelo de dados conceitual

Usuários, papéis, jogadores, salas, participantes, sessões, rodadas, modelos de cartela, cartelas, posições, bolas sorteadas, eventos de rodada, marcações, padrões versionados, reivindicações, resultados, premiações, auditoria e mensagens de caixa de saída.

Restrições essenciais:
- unicidade de número e sequência por rodada;
- unicidade de posição por cartela;
- unicidade de número por cartela quando exigida pela regra;
- chaves estrangeiras entre cartela, jogador e rodada;
- restrições de faixa e estado;
- índices por sala/estado, rodada/sequência, jogador/rodada e data;
- transações serializadas nas mudanças críticas.

O esquema físico depende das regras aprovadas de modalidade e cartela.

## 3. Segurança inicial

| Ameaça | Controle |
|---|---|
| Jogador tenta sortear/alterar estado | Autorização no servidor por papel e estado |
| Bola duplicada/concorrente | Bloqueio transacional e restrições únicas |
| Repetição de comando | Chave idempotente por ator/operação |
| Cliente manipula cartela | Cartela e marcação autoritativas no servidor |
| Evento transmitido sem persistência | Caixa de saída transacional |
| Histórico alterado | Registro somente de acréscimo, cadeia de hashes e cópia imutável |
| Vazamento de credenciais | Cofre, rotação e ocultação |
| Abuso de API/WebSocket | Limites, cotas, validação de origem e tamanho |
| Sequestro de sessão | Cookies seguros, expiração, revogação e CSRF |
| Elevação de privilégio | RBAC, menor privilégio e testes negativos |
| Indisponibilidade | Verificações de saúde, tentativas controladas e restauração testada |

## 4. Observabilidade e operação

- Registros estruturados com identificador de correlação, usuário interno e rodada; nunca tokens, senhas ou conteúdo sensível.
- Métricas de conexões, latência, falhas de transmissão, fila da caixa de saída, duração de transação, conflitos e eventos por rodada.
- Rastreamento distribuído para API, banco e publicação.
- Verificações separadas de disponibilidade e prontidão.
- Alertas para divergência de sequência, falha de cópia, fila crescente e erro de integridade.
- Retenção de auditoria documentada e testada.

## 5. Decisões pendentes

- Modalidades e limites efetivamente suportados.
- Geometria da cartela e existência de casa livre.
- Padrões vencedores e coexistência.
- Distribuição gratuita no MVP; compra fora do escopo até decisão explícita.
- Empate, reivindicação e prazo de contestação.
- Pausa, cancelamento e retomada.
- Hospedagem e regiões.
- Provedor OIDC e política de sessão.
- Escala, simultaneidade e retenção.
- Notificações e suporte a televisores.

## 6. Critérios de aprovação

Aprovação depende de validação das regras recuperadas, revisão de segurança, estimativa de carga e custo, compatibilidade de versões, plano de testes/migração e aprovação do mantenedor.

Até a aprovação, esta linha de base é uma proposta técnica, não uma implementação funcional.
