# Roteiro de evolução e critérios de aceite — NEA Loto Bingo Online

Data: 19/12/2026  
Produção: **BLOQUEADA até homologação formal**

## 1. Fases e portões de qualidade

| Fase | Objetivo | Condição para avançar |
|---|---|---|
| 01 — Descoberta e auditoria | Regras, evidências, requisitos, arquitetura e riscos | Decisões críticas aprovadas e rastreabilidade publicada |
| 02 — Fundação técnica | Solução compilável, contratos, estrutura de módulos e integração contínua | Compilação e testes básicos executados |
| 03 — Dados e persistência | Papéis, migrações, restrições e repositórios no Neon exclusivo | Testes de permissões, integridade, transação e restauração |
| 04 — Identidade e acesso | OIDC, sessão, papéis e autorização | Testes positivos e negativos por perfil |
| 05 — Salas e sessões | Ciclo de vida e participantes | Testes de concorrência e autorização |
| 06 — Cartelas | Geração, atribuição e marcações | Regras de cartela aprovadas e testes de propriedades |
| 07 — Motor de sorteio | CSPRNG, persistência, idempotência e concorrência | Testes de integridade e recuperação |
| 08 — Tempo real | SignalR, outbox e reconexão | Testes de ordenação, duplicidade e recuperação |
| 09 — Apuração | Padrões, reivindicações, empate e premiação | Regras versionadas e cenários aprovados |
| 10 — Interfaces | Administração, operação, jogador, painel e auditoria | Testes de acessibilidade e ponta a ponta |
| 11 — Auditoria e relatórios | Histórico, exportação e integridade | Verificação reproduzível |
| 12 — Segurança e desempenho | Análises, testes de carga e recuperação | Sem falhas críticas/altas sem tratamento |
| 13 — Homologação e implantação | Operação controlada e documentação | Aprovação explícita antes de produção |

## 2. Portão funcional do jogo

Não liberar geração/validação final de cartela ou ganhador enquanto não forem aprovados:
- distribuição numérica por posição/grupo e geometria final;
- padrões vencedores;
- empate e múltiplos ganhadores;
- encerramento e cancelamento.

## 3. Portão de integridade do sorteio

Não liberar sorteio em ambiente compartilhado até:
- persistência transacional antes da transmissão;
- restrições de unicidade no banco;
- concorrência serializada por rodada;
- idempotência de comandos;
- caixa de saída transacional, repetição e recuperação por cursor;
- trilha de auditoria validada;
- teste de reinício sem perda ou duplicação.

## 4. Portão de segurança

Não liberar acesso externo até:
- autorização no servidor e testes negativos;
- segredos fora do repositório;
- TLS e política de sessão;
- validação de entrada e limitação de requisições;
- registros sem credenciais;
- cópia de segurança, restauração e plano de incidentes.

## 5. Portão de produção

Produção permanece bloqueada até:
- todas as fases 01 a 13 aceitas;
- nenhum defeito crítico/alto sem mitigação aprovada;
- restauração de cópia de segurança concluída;
- testes de fumaça e ponta a ponta em homologação;
- revisão de segurança e operação;
- aprovação explícita do mantenedor.

## 6. Política de desenvolvimento

- Ramificação on-line separada das ramificações dos aplicativos de computador.
- Alterações pequenas, revisáveis e sem integração automática.
- Cada solicitação de integração informa escopo, testes executados, evidências e limitações.
- Migrações revisadas antes de aplicar em ambiente compartilhado.
- Dados sintéticos em desenvolvimento e integração contínua.
- Nunca usar banco legado ou de produção em testes exploratórios.
- Falha crítica interrompe o portão correspondente.

## 7. Evolução já realizada na Fase 01

- [x] Inventário inicial do repositório NEA.
- [x] Inventário inicial dos repositórios SORTEIO e LOTO/Lotogames.
- [x] Modalidade LOTO 90 aprovada.
- [x] Estrutura da cartela 15 posições/3 grupos de cinco aprovada.
- [x] Projeto Neon exclusivo provisionado e inspecionado.
- [x] Proibição de conexão ao legado documentada.
- [x] Comparação estrutural documental realizada.
- [x] Modelo relacional conceitual publicado.
- [x] Catálogo inicial de telas e componentes publicado.
- [x] Algoritmo legado Fisher–Yates com VB6 identificado e classificado como não reutilizável.
- [x] Contrato de cartela de 15 posições e grupos de cinco reconciliado.
- [x] Realce visual separado da regra de apuração.
- [x] Rótulos Linha/Bingo 10/11 registrados como evidência local, não regra universal.

## 8. Pendências para aceitar a Fase 01

- [ ] Distribuição numérica da cartela e invariantes do gerador.
- [ ] Geometria final e ordem de leitura.
- [ ] Máscaras e padrões vencedores com exemplos.
- [ ] Coexistência, progressão e precedência dos padrões.
- [ ] Empates, reivindicações simultâneas e prazo de validação.
- [ ] Encerramento após a bola 90 sem vencedor.
- [ ] Aprovação da arquitetura, OIDC e hospedagem persistente.
- [ ] Aprovação de capacidade, latência, disponibilidade, RTO/RPO e retenção.
- [ ] Revisão final do modelo de ameaças.
- [ ] Matriz requisito → módulo → teste → evidência aprovada.

Nenhum teste do novo sistema foi executado nesta sequência: motor, API e interface ainda não foram implementados. O banco novo permanece sem migrações. Produção continua bloqueada.
