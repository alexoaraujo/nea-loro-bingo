# Fase 01 — modelo de ameaças e controles de segurança

Projeto: NEA Loto Bingo Online
Data: 2026-12-19
Estado: **THREAT MODEL INICIAL — REVISÃO PENDENTE**
Production: **HOLD**

## 1. Ativos a proteger

1. Integridade e ordem dos números sorteados.
2. Estado da rodada e versão das regras.
3. Cartelas atribuídas e associação jogador/rodada.
4. Identidade, sessões e permissões.
5. Resultados de validação e ganhadores.
6. Registros de premiação não monetária.
7. Histórico e trilha de auditoria.
8. Dados pessoais mínimos dos jogadores.
9. Segredos de infraestrutura e credenciais de banco.
10. Disponibilidade do serviço e dos painéis.

## 2. Limites de confiança

- Navegador/PWA é ambiente não confiável.
- Aplicações desktop legadas são clientes não confiáveis até integração por API.
- API é fronteira de autenticação/autorização.
- Domain/Application são autoridade das regras.
- PostgreSQL é fonte de verdade dos eventos confirmados.
- SignalR é canal de distribuição, não fonte de verdade.
- OIDC é autoridade de identidade externa; a API continua responsável por autorização local.
- Painel público é somente leitura e recebe payload minimizado.

## 3. STRIDE — ameaças e mitigação

| Categoria | Ameaça | Impacto | Controles obrigatórios |
|---|---|---|---|
| Spoofing | Roubo/replay de sessão | Acesso indevido | OIDC, cookies seguros, expiração, revogação, MFA para admin |
| Spoofing | Cliente forja papel/identidade | Escalada de privilégio | Claims validadas, RBAC server-side, nunca confiar em role enviado no payload |
| Tampering | Jogador altera cartela no navegador | Vitória fraudulenta | Cartela autoritativa no banco, cliente read-only para estrutura |
| Tampering | Operador repete/edita comando de sorteio | Número duplicado ou manipulado | Idempotency key, lock por rodada, constraints, auditoria |
| Tampering | Alteração retroativa de eventos | Perda de confiança | Append-only, hash chain, backups imutáveis e verificação |
| Repudiation | Operador nega pausa/cancelamento | Disputa sem evidência | Auditoria com ator, UTC, motivo, correlation ID e origem |
| Information Disclosure | Exposição de dados de jogadores | Privacidade violada | Minimização, autorização por recurso, logs redigidos |
| Information Disclosure | Tokens/segredos em logs ou Git | Comprometimento | Secret manager, secret scanning, redaction e rotação |
| Denial of Service | Flood REST/WebSocket | Indisponibilidade | Rate limit, quotas, limites de payload, proteção de conexão |
| Denial of Service | Sala/rodada com conexões excessivas | Degradação | Limite de capacidade, backpressure, métricas e escalabilidade |
| Elevation of Privilege | Jogador chama comandos de operador | Controle indevido | Policies por endpoint e hub; testes negativos |
| Elevation of Privilege | Runtime executa DDL | Compromisso do banco | Papéis separados owner/migrator/runtime/audit-reader |

## 4. Regras de segurança para o motor de sorteio

- Somente serviço de aplicação autorizado pode chamar Engine.
- Engine recebe configuração imutável e conjunto elegível persistido.
- Não aceitar número escolhido pelo cliente.
- O motor não depende de clock ou estado global para produzir elegibilidade.
- Usar CSPRNG criptográfico do runtime.
- Registrar versão do algoritmo, versão das regras e identificador de rodada.
- Não guardar semente secreta em logs.
- A sequência deve ser persistida antes de broadcast.
- Constraints do banco impedem ordinal e número duplicados.
- Comandos são serializados por rodada.
- Retentativas com mesma chave retornam o mesmo evento.
- Auditoria permite verificar ordem, limites e ausência de repetição.
- Se for necessário provar integridade de forma externa, publicar compromisso/hash da configuração antes da rodada e revelar material de verificação após o encerramento, sem permitir prever números futuros. O desenho de commit-reveal requer análise criptográfica específica antes de adoção.

## 5. Autorização mínima proposta

| Ação | Admin | Operador | Auditor | Jogador | Público |
|---|---:|---:|---:|---:|---:|
| Configurar modalidade | Sim | Não | Leitura | Não | Não |
| Criar sala/sessão | Sim | Conforme delegação | Leitura | Não | Não |
| Abrir/pausar/retomar rodada | Sim | Sim | Leitura | Não | Não |
| Sortear próxima bola | Sim | Sim | Não | Não | Não |
| Consultar cartela própria | Conforme regra | Suporte auditado | Conforme escopo | Sim | Não |
| Reivindicar vitória | Não | Conforme política | Não | Sim | Não |
| Validar ganhador | Serviço; override auditado | Conforme política | Leitura | Não | Não |
| Corrigir dados | Exige justificativa | Não por padrão | Não | Não | Não |
| Consultar auditoria | Sim | Escopo limitado | Sim | Próprios dados | Não |
| Ver painel público | Sim | Sim | Sim | Sim | Sim |

Matriz ilustrativa; aprovar antes de implementar. Administrador não deve poder apagar histórico nem alterar resultado sem evento de retificação.

## 6. Segurança de dados

- PostgreSQL não exposto diretamente à Internet.
- TLS com validação de certificado em ambientes não locais.
- Papéis distintos para migração, runtime e leitura de auditoria.
- Runtime sem CREATE/ALTER/DROP e sem privilégios de superuser.
- Queries parametrizadas.
- Secrets em cofre/variáveis protegidas; nunca no Git ou frontend.
- Backup criptografado, com retenção e teste de restore.
- Dados de CI/Preview sintéticos.
- Logs sem senha, tokens, connection strings ou payload pessoal excessivo.
- Política de retenção/exclusão de dados pessoais deve ser definida.
- Auditoria de eventos de negócio e logs de segurança em canais distintos.

## 7. Segurança Web e SignalR

- CORS restrito a origens conhecidas.
- Proteção CSRF se autenticação por cookie.
- CSP, HSTS, X-Content-Type-Options e política de referrer.
- Validação rigorosa de input e limites de tamanho.
- Rate limit por IP, usuário, sala e comando.
- WebSocket valida token/identidade na conexão.
- Autorização para ingressar em cada grupo.
- Revalidar membership e revogação em ações sensíveis.
- Não confiar em nome de grupo enviado pelo cliente.
- Não transmitir informação privada no grupo público.
- Limitar conexões por conta e mensagens por segundo.
- Não permitir que clientes publiquem eventos de domínio.

## 8. Incidentes e recuperação

Cenários obrigatórios:
- processo cai antes do commit do sorteio;
- processo cai após commit antes do broadcast;
- broadcast ocorre, mas outbox não marca entrega;
- duas instâncias recebem DrawNext simultaneamente;
- operador perde conexão durante o comando;
- usuário é revogado com WebSocket ativo;
- banco fica indisponível durante rodada;
- backup existe mas falha na restauração;
- hash da cadeia de eventos não confere.

Cada cenário deve ter runbook, alerta, evidência e teste de recuperação.

## 9. Riscos críticos abertos

| ID | Risco | Severidade | Gate |
|---|---|---|---|
| SEC-001 | Modalidade/padrões ainda não aprovados | Crítico | Não implementar validação |
| SEC-002 | Sem hospedagem definida para SignalR | Alto | Não dimensionar produção |
| SEC-003 | Provedor OIDC e MFA não escolhidos | Alto | Não liberar acesso externo |
| SEC-004 | RTO/RPO e retenção não definidos | Alto | Não liberar produção |
| SEC-005 | Procedures legadas e efeitos SQL incompletos | Alto | Não copiar fluxo de persistência |
| SEC-006 | Chave de hash chain e verificação externa sem desenho final | Médio/Alto | Revisar antes de certificação |
| SEC-007 | Política de dados pessoais/consentimento não definida | Alto | Revisão de privacidade |

## 10. Critério de aceite

- Threat model revisado por engenharia e segurança.
- Matriz de papéis aprovada.
- Fluxos de sessão e revogação especificados.
- Testes negativos por endpoint/hub definidos.
- Segredos e papéis do banco especificados.
- Plano de backup/restore e resposta a incidente aprovado.
- Nenhuma ameaça crítica sem controle ou aceitação formal.

**Estado: PARTIAL — modelo inicial documentado; revisão formal pendente.**
