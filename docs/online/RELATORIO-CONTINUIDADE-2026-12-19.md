# Relatório de continuidade técnica — NEA Loto Bingo Online

**Data de referência:** 19/12/2026 (horário local do projeto; registros GitHub em UTC podem indicar 20/12/2026)  
**Repositório:** `alexoaraujo/nea-loro-bingo`  
**Branch de implementação:** `platform/online-foundation`  
**Branch documental:** `development`  
**Último commit da branch de implementação consultado:** `bc7c3fafe561a3a5e9a40fda8384f1567da63192`  
**Produção:** **HOLD — não homologada**

## 1. Objetivo desta atualização

Registrar o estado real verificado da implementação, das execuções de integração contínua e do banco Neon exclusivo. Este documento não declara homologação funcional, equivalência integral ao legado ou prontidão para produção.

A documentação técnica `Referencia_Tecnica_Completa_Sorteio_Bingo.docx`, fornecida no projeto, foi lida e considerada como referência funcional. Ela própria ressalva que não substitui a validação dos executáveis, fontes recuperadas, esquemas SQL e testes de comportamento.

## 2. Decisões funcionais preservadas

- Modalidade do MVP: **LOTO de 90 bolas**, universo de 01 a 90, sem repetição na rodada.
- Cartela: **15 números**, organizados para apresentação em **3x9** e também em visão compacta **3x5**.
- As duas apresentações representam a mesma cartela lógica; não são duas modalidades de cartela independentes.
- Premiação tradicional implementada no domínio: **uma linha, duas linhas e cartela cheia**, com reconhecimento de todos os ganhadores simultâneos no mesmo corte.
- A regra de apuração é autoridade exclusiva do servidor. O navegador não declara vitória nem determina a sequência sorteada.
- O projeto permanece voltado ao entretenimento. Compra, venda, carteira, créditos, depósitos, saques e pagamentos não integram o MVP e não devem ser inferidos do fluxo financeiro histórico do legado.

### 2.1 Distinção necessária sobre a cartela histórica

A referência do `Sorteio.exe` descreve 15 números no universo 01–90, agrupados em três grupos de cinco, e menciona uma série histórica de 24.000 cartelas distintas. Ela não comprova, por si só, a geometria física 3x9, a distribuição por coluna, o algoritmo de geração nem a equivalência visual da nova cartela.

A implementação atual adota a cartela lógica 3x9 tradicional, com cinco números por linha e um a três por coluna, nas faixas 1–9, 10–19, 20–29, 30–39, 40–49, 50–59, 60–69, 70–79 e 80–90. A visão 3x5 é derivada das mesmas 15 posições. O gerador usa `RandomNumberGenerator`. Essa é uma decisão de implementação do NEA, não uma afirmação de equivalência comprovada ao controle ActiveX legado.

## 2.2 Requisitos históricos que permanecem pendentes de decisão

A referência técnica histórica acrescenta informações que não devem ser silenciosamente convertidas em regras do MVP:

- O material de perguntas e respostas informa mínimo de **dois jogadores**, mas não define se é regra global, configurável por modalidade ou específica daquela versão. O NEA ainda não aplica esse mínimo como regra global.
- A referência descreve **24.000 cartelas diferentes**, sem comprovar se eram catálogo fechado, conjunto de combinações ou limite operacional. O gerador atual cria cartelas sob demanda e não afirma reproduzir esse catálogo.
- São citadas as modalidades históricas **Quina, Loto, Duplo-Loto, TOP BOLA e acumulado**; o acumulado é associado a limite de 40 bolas. Duplo-Loto, TOP BOLA e acumulado não fazem parte da premiação tradicional aprovada para o MVP e dependem de regras e evidências adicionais.
- A referência descreve reservas direcionadas à rodada seguinte quando realizadas após determinado prazo, além de tratamento de rodadas especiais diante de falhas técnicas ou de comunicação. Compra, reserva e movimentação financeira continuam fora do MVP de entretenimento.
- O material informa marcação automática das cartelas e acompanhamento individual/geral; a marcação manual controlada do NEA é uma funcionalidade nova, subordinada à validação do servidor, e não deve ser apresentada como equivalência histórica.

Esses pontos foram registrados nas pendências PEND-013 a PEND-016. Não alterar o comportamento atual nem ativar essas regras sem decisão funcional e homologação.

## 3. Estado implementado verificado no repositório

Na branch `platform/online-foundation` foram localizados:

- Servidor ASP.NET Core em .NET 10.
- Domínio independente para cartelas, sorteio, apuração e estados da rodada.
- Persistência PostgreSQL com migrations numeradas de **001 a 019**.
- API REST com autenticação JWT/OIDC configurável e políticas de papéis.
- Hub SignalR autenticado.
- Salas públicas e privadas, participantes, perfis de jogador e distribuição de cartelas.
- Marcação automática calculada no servidor a partir das bolas persistidas.
- Solicitação de marcação manual auditável, com validação no servidor.
- Reivindicação que apenas confirma um ganhador já apurado; não cria ganhadores.
- Apuração transacional de uma linha, duas linhas e cartela cheia, com ganhadores simultâneos.
- Encerramento automático por cartela cheia ou ao completar 90 bolas sem cartela cheia.
- Outbox transacional, reserva de mensagens, retentativa exponencial, falha permanente e reativação administrativa auditável.
- Recuperação paginada de eventos por cursor e publicação SignalR para participantes ativos.
- Painéis React/PWA para jogador, operador, auditor e exibição pública.

A presença desses módulos no repositório não significa que todos estejam homologados em ambiente real.

## 4. Evidências de integração contínua

### 4.1 Execução integral com contagem publicada

- Workflow: **Testes do servidor .NET**.
- Run: **50564224188** (run number 321).
- Commit de código testado: `a7156aaa16a9280ea5c720acf84d1c0b038fa34e`.
- Resultado: **SUCCESS**.
- PostgreSQL: **52/52**.
- Domínio: **36/36**.
- API HTTP: **13/13**.
- Total: **101/101 testes aprovados**.
- Compilações: sem avisos ou erros.
- Job independente de backup/restauração PostgreSQL 18 descartável: aprovado.

### 4.2 Execução da revisão documental seguinte

- Run: **50564393967** (run number 322).
- Commit: `226404d023933f1a70d58c4c427fd48a1f1cc1d1`.
- Resultado geral: **SUCCESS**.
- Job de compilação e testes: **SUCCESS**, com todas as etapas registradas concluídas.
- Job de backup/restauração PostgreSQL 18: **SUCCESS**, com todas as etapas registradas concluídas.

A execução 322 confirma que a revisão documental não quebrou o pipeline. A contagem explícita 101/101 está documentada na execução 321; não se atribui uma nova contagem à execução 322 sem ler seus relatórios TRX.

### 4.3 Correção de disponibilidade e testes sem configuração do banco

Na revisão foram corrigidas duas lacunas relacionadas à indisponibilidade PostgreSQL:

1. Exceções não tratadas `NpgsqlException` e `TimeoutException` são convertidas em HTTP 503, sem expor detalhes internos.
2. Rotas de negócio retornam 503 quando `NEA_DATABASE_URL` não está configurada; saúde e identidade continuam disponíveis e prontidão retorna 503.

O primeiro ensaio do cenário sem configuração, run **50571809337** (run 326), aprovou PostgreSQL 52/52 e domínio 36/36, mas falhou em 4/18 testes HTTP. Causa raiz: parâmetros de repositório sem registro de serviço impediam o ASP.NET Core de construir o catálogo de endpoints antes da execução do middleware. Correção: atributos `[FromServices]` explícitos nos parâmetros de serviço/repositório das dez áreas de rotas. A falha e a correção estão registradas na pendência AUD-23.

As execuções intermediárias 327–335 também falharam porque cada commit continha somente parte das anotações de serviço. A causa foi a mesma: outras rotas ainda não tinham `[FromServices]` explícito. O snapshot completo foi validado somente no run 336, depois de anotar os 20 parâmetros nas dez áreas de rotas.

Testes de configuração ausente adicionados:
- rota de negócio: 503;
- identidade autenticada: 200;
- saúde pública: 200;
- prontidão: 503.

### 4.4 Execuções integrais após as correções

**Run 50571578373 (run 324):**
- PostgreSQL 52/52; domínio 36/36; HTTP 14/14.
- Total: **102/102**.
- Backup/restauração PostgreSQL 18 descartável: SUCCESS.

**Run 50572009578 (run 336), commit `bc7c3fafe561a3a5e9a40fda8384f1567da63192`:**
- Resultado geral: **SUCCESS**.
- PostgreSQL: **52/52**; domínio: **36/36**; API HTTP: **18/18**.
- Total: **106/106 testes aprovados**.
- Backup/restauração PostgreSQL 18 descartável: **SUCCESS**.
- Compilações sem avisos ou erros.

**Confirmação após a atualização do README:** run **50572144882** (run 337), commit `e3c0b9902790fcaaa39993cca0e8553954340027`, também terminou SUCCESS com PostgreSQL 52/52, domínio 36/36 e HTTP 18/18 (**106/106**). Entre os runs 336 e 337 não houve alteração de código; o segundo confirmou a revisão documental e a suíte integral.

### 4.5 Limites das evidências

Os testes rodam em PostgreSQL 18 efêmero do GitHub Actions e usam dados sintéticos. O job de backup cria, restaura e confere uma massa sintética em bancos descartáveis. Isso não comprova backup operacional do Neon, RPO/RTO, retenção externa, recuperação point-in-time, transporte SignalR real, login em provedor OIDC real ou homologação em dispositivos físicos.

## 5. Estado observado do Neon novo

Inspeção somente de leitura realizada no projeto Neon exclusivo:

- Projeto: `nea-loto-bingo-online`.
- ID: `red-violet-87288642`.
- Região: `aws-sa-east-1`.
- PostgreSQL: 18.
- Branch: `main`.
- ID da branch: `br-fragrant-bird-b6uvmxao`.
- Banco: `nea_loto_bingo`.
- Estrutura encontrada: somente o schema `public`, sem tabelas ou visões de negócio.

**Nenhuma migration foi aplicada.** As migrations 001–019 e o script de papéis/grants continuam no repositório e foram validados no PostgreSQL descartável do CI. Não foram aplicados ao Neon nesta continuidade. A inspeção não executou DDL nem DML e não alterou dados.

Permanecem proibidos o uso do SQL Server legado, do projeto Neon `sorteio` e do clone `dbbingo`. A comparação com o legado é exclusivamente documental.

## 6. Pendências para a próxima sequência de implementação

As pendências abaixo não impedem desenvolver componentes isolados, desde que políticas provisórias estejam documentadas e desativadas para produção.

| ID | Pendência | Próximo critério objetivo |
|---|---|---|
| PEND-001 | Cartela 3x9/3x5 | Homologar visualmente em navegadores e dispositivos; ampliar testes estatísticos e documentar que equivalência com ActiveX não está certificada. |
| PEND-002 | Premiação tradicional | Homologar uma linha, duas linhas, cartela cheia, simultaneidade, rateio e encerramento com cenários funcionais aprovados. |
| PEND-003 | Empates e reivindicações | Teste distribuído de estresse, reprocessamento e contestação formal auditável. |
| PEND-004 | OIDC real | Configurar tenant/aplicação autorizados e executar login, callback, logout, expiração, revogação e matriz 401/403 com tokens reais. |
| PEND-005 | Neon | Revisar migrations 001–019 e papéis mínimos; executar plano de homologação somente após autorização operacional explícita e com verificação de backup/restore. |
| PEND-006 | SignalR | Testar transporte real, desconexão, reconexão, replay por cursor, deduplicação no navegador e revogação de participante. |
| PEND-007 | API | Ampliar testes HTTP dos fluxos de negócio, limites, rate limiting, versionamento e cenários de falha. |
| PEND-008 | Frontend | E2E de navegador, acessibilidade, responsividade, instalação PWA e validação de mensagens integralmente em pt-BR. |
| PEND-009 | Auditoria | Exportação verificável, cadeia de hashes, trilha completa de ações administrativas e validação independente. |
| PEND-010 | Outbox | Métricas, alertas, dead-letter operacional, aprovação em dupla para reativação e runbook de incidentes. |
| PEND-011 | Operação | Observabilidade, tracing, SLO, RPO/RTO, backup do provedor e ensaio de recuperação autorizado. |
| PEND-012 | Multiplataforma | Homologar Windows, Linux, macOS, Android, iOS, tablets e painéis/TVs compatíveis. |
| PEND-013 | Governança | Manter documentação na branch `development`, implementação isolada e produção em HOLD até aceite formal. |

## 7. Critério para avançar sem mascarar falhas

1. Toda falha crítica deve ter causa raiz registrada.
2. A correção deve ser aplicada antes da próxima funcionalidade dependente.
3. A suíte afetada deve ser executada novamente e a evidência deve indicar commit, run, resultado e contagem.
4. Falhas de persistência devem ser testadas em PostgreSQL descartável antes de qualquer homologação no Neon.
5. Não alterar ou apagar dados existentes para fazer testes passarem.
6. Hipóteses de regra não podem ser descritas como fatos históricos.
7. Todo texto de interface, documentação e operação deve permanecer em português do Brasil.
8. **Production permanece HOLD** até homologação integrada e aceite dos critérios críticos.

## 8. Próxima atividade recomendada

Prosseguir pela revisão de segurança e integridade da sequência completa de rodada — abertura, fechamento do conjunto elegível, extração persistida, apuração, publicação via Outbox, recuperação e encerramento — criando testes de falha e concorrência adicionais no PostgreSQL efêmero. Em paralelo, preparar a homologação OIDC real e a matriz de dispositivos, sem aplicar migrations no Neon nesta etapa.

---
**Registro de integridade:** este relatório descreve evidências consultadas no repositório, GitHub Actions e Neon. Não declara testes não executados, não declara equivalência integral ao legado e não libera produção.
