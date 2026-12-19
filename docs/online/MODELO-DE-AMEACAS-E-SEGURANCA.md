# Fase 01 — modelo de ameaças e controles de segurança

Projeto: NEA Loto Bingo Online  
Data: 19/12/2026  
Estado: **MODELO INICIAL — REVISÃO PENDENTE**  
Produção: **BLOQUEADA**

## 1. Ativos a proteger

1. Integridade e ordem dos números sorteados.
2. Estado da rodada e versão das regras.
3. Cartelas atribuídas e associação jogador/rodada.
4. Identidades, sessões e permissões.
5. Resultados de validação e ganhadores.
6. Registros de premiação não monetária.
7. Histórico e trilha de auditoria.
8. Dados pessoais mínimos dos jogadores.
9. Segredos de infraestrutura e credenciais do banco.
10. Disponibilidade do serviço e dos painéis.

## 2. Limites de confiança

- Navegador/PWA: ambiente não confiável.
- Aplicativos desktop antigos: clientes não confiáveis até integração por API.
- API: fronteira de autenticação e autorização.
- Domínio/aplicação: autoridade das regras.
- PostgreSQL: fonte de verdade dos eventos confirmados.
- SignalR: canal de distribuição, não fonte de verdade.
- OIDC: autoridade de identidade externa; API mantém responsabilidade pela autorização local.
- Painel público: somente leitura e conteúdo minimizado.

## 3. Ameaças e controles

| Categoria | Ameaça | Impacto | Controle obrigatório |
|---|---|---|---|
| Falsificação de identidade | Roubo/repetição de sessão | Acesso indevido | OIDC, cookies seguros, expiração, revogação e autenticação multifator para administradores |
| Falsificação de identidade | Cliente forja papel | Elevação de privilégio | Declarações validadas e RBAC no servidor |
| Adulteração | Jogador altera cartela no navegador | Vitória fraudulenta | Cartela autoritativa no banco; cliente não altera estrutura |
| Adulteração | Operador repete/edita sorteio | Número duplicado/manipulado | Chave idempotente, bloqueio por rodada, restrições e auditoria |
| Adulteração | Alteração retroativa de eventos | Perda de confiança | Registro somente de acréscimo, cadeia de hashes e cópias imutáveis |
| Negação | Operador nega pausa/cancelamento | Disputa sem evidência | Ator, UTC, justificativa, correlação e origem |
| Exposição | Dados de jogadores vazam | Violação de privacidade | Minimização, autorização por recurso e ocultação nos registros |
| Exposição | Segredos em registros ou Git | Comprometimento | Cofre de segredos, varredura, ocultação e rotação |
| Indisponibilidade | Sobrecarga REST/WebSocket | Serviço indisponível | Limites de requisição, cotas, tamanho de conteúdo e proteção de conexão |
| Indisponibilidade | Excesso de conexões | Degradação | Limite de capacidade, controle de fluxo, métricas e escala |
| Elevação de privilégio | Jogador chama comando de operador | Controle indevido | Políticas por rota e hub; testes negativos |
| Elevação de privilégio | Aplicação executa DDL | Comprometimento do banco | Papéis separados para proprietário, migração, execução e leitura de auditoria |

## 4. Regras de segurança do motor

- Somente serviço autorizado pode chamar o motor.
- Motor recebe configuração imutável e conjunto elegível.
- Não aceitar número escolhido pelo cliente.
- Usar CSPRNG do ambiente de execução.
- Registrar versão do algoritmo, regras e identificador da rodada.
- Não gravar sementes secretas em registros.
- Persistir sequência antes da transmissão.
- Restrições impedem sequência/número duplicados.
- Serializar comandos por rodada.
- Repetição com a mesma chave retorna o mesmo evento.
- Auditoria permite verificar ordem, limites e ausência de repetição.

Uma eventual prova externa por compromisso e revelação de dados criptográficos exige projeto específico; não adotar sem revisão criptográfica.

## 5. Matriz mínima proposta de permissões

| Ação | Administrador | Operador | Auditor | Jogador | Público |
|---|---:|---:|---:|---:|---:|
| Configurar modalidade | Sim | Não | Leitura | Não | Não |
| Criar sala/sessão | Sim | Delegado | Leitura | Não | Não |
| Abrir/pausar/retomar rodada | Sim | Sim | Leitura | Não | Não |
| Sortear próxima bola | Sim | Sim | Não | Não | Não |
| Consultar cartela própria | Conforme regra | Suporte auditado | Conforme escopo | Sim | Não |
| Reivindicar vitória | Não | Conforme política | Não | Sim | Não |
| Validar ganhador | Serviço; exceção auditada | Conforme política | Leitura | Não | Não |
| Corrigir dados | Com justificativa | Não por padrão | Não | Não | Não |
| Consultar auditoria | Sim | Escopo limitado | Sim | Próprios dados | Não |
| Ver painel público | Sim | Sim | Sim | Sim | Sim |

Matriz ilustrativa; precisa de aprovação. Administrador não poderá apagar histórico nem alterar resultado sem evento de retificação.

## 6. Segurança dos dados

- PostgreSQL não exposto diretamente à Internet.
- TLS com validação de certificado fora de ambientes locais descartáveis.
- Papéis distintos para migração, execução e leitura de auditoria.
- Papel de execução sem criação/alteração/exclusão de estrutura e sem superusuário.
- Consultas parametrizadas.
- Segredos em cofre/variáveis protegidas, nunca no Git ou cliente.
- Cópia de segurança criptografada, com retenção e teste de restauração.
- Dados sintéticos em integração contínua e prévia.
- Registros sem senha, token, cadeia de conexão ou conteúdo pessoal excessivo.
- Política de retenção/exclusão de dados pessoais a definir.
- Auditoria de negócio e registros de segurança em canais distintos.

## 7. Segurança web e SignalR

- CORS restrito a origens conhecidas.
- Proteção CSRF quando houver autenticação por cookie.
- CSP, HSTS e cabeçalhos de segurança.
- Validação rigorosa de entradas e limites de tamanho.
- Limitação por endereço, usuário, sala e comando.
- WebSocket autentica identidade na conexão.
- Autorização para entrar em cada grupo.
- Revalidar participação e revogação em ações sensíveis.
- Não confiar no nome de grupo enviado pelo cliente.
- Não transmitir dados privados no grupo público.
- Limitar conexões por conta e mensagens por segundo.
- Clientes não publicam eventos de domínio.

## 8. Incidentes e recuperação

Testar: queda antes do commit; queda após commit antes da transmissão; repetição da publicação; duas instâncias sorteando simultaneamente; desconexão do operador; revogação com WebSocket ativo; indisponibilidade do banco; falha de restauração; divergência da cadeia de hashes.

Cada cenário exige procedimento operacional, alerta, evidência e teste de recuperação.

## 9. Riscos críticos em aberto

| Identificador | Risco | Gravidade | Portão |
|---|---|---|---|
| SEC-001 | Modalidade/padrões não aprovados | Crítica | Não implementar validação |
| SEC-002 | Hospedagem SignalR não definida | Alta | Não dimensionar produção |
| SEC-003 | OIDC e autenticação multifator não escolhidos | Alta | Não liberar acesso externo |
| SEC-004 | RTO/RPO e retenção indefinidos | Alta | Não liberar produção |
| SEC-005 | Procedimentos antigos e efeitos SQL incompletos | Alta | Não copiar persistência |
| SEC-006 | Chaves da cadeia de hashes sem desenho final | Média/alta | Revisar antes da certificação |
| SEC-007 | Privacidade e consentimento sem política | Alta | Revisão de privacidade |

## 10. Critérios de aceite

- Modelo de ameaças revisado por engenharia e segurança.
- Matriz de papéis aprovada.
- Sessão e revogação especificadas.
- Testes negativos por rota e hub definidos.
- Segredos e papéis do banco especificados.
- Cópia de segurança, restauração e resposta a incidentes aprovadas.
- Nenhuma ameaça crítica sem controle ou aceitação formal.

**Situação: PARCIAL — modelo inicial documentado; revisão formal pendente.**
