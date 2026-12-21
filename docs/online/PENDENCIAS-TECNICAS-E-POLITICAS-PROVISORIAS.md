# Pendências técnicas e políticas provisórias

Data de atualização: 19/12/2026  
Projeto: NEA Loto Bingo Online  
Idioma: português do Brasil  
Estado: lista viva de pendências; não representa bloqueio ao desenvolvimento de componentes independentes.

## 1. Regra de trabalho

As pendências abaixo não impedem a implementação de código que possa ser construído com contratos explícitos e políticas substituíveis. Quando faltar uma decisão funcional, a implementação deve:

1. adotar uma política técnica provisória, simples e documentada;
2. isolar a política atrás de interfaces ou configuração versionada;
3. registrar a hipótese e os impactos;
4. criar testes para os invariantes conhecidos;
5. não apresentar a hipótese como equivalência ao legado ou regra oficialmente aprovada;
6. impedir a ativação de comportamento ainda não homologado em produção.

## 2. Pendências funcionais

| ID | Tema | Estado real | Pendência remanescente |
|---|---|---|---|
| PEND-001 | Distribuição numérica da cartela | Gerador tradicional 3x9 implementado; 15 números, cinco por linha, colunas por faixa e CSPRNG | Homologação visual e estatística ampliada |
| PEND-002 | Geometria da cartela | 3x9 e projeção compacta 3x5 implementadas sobre a mesma cartela | Testes visuais em dispositivos reais e equivalência com legado não certificada |
| PEND-003 | Padrões e premiação | Linha e Bingo principal padrão; Quadra, Dupla-Linha e Bingo Consolação opcionais já estão no enum/configuração, catálogo e apuração PostgreSQL; testes cobrem cantos `[0,4,10,14]`, Dupla-Linha configurável e Consolação na bola seguinte, excluindo vencedores do Bingo principal | Top Bola ainda não tem categoria/etapa própria: aparece apenas como rótulo associado ao resultado do Acumulado; Duplo-Loto não existe no código atual e requer reconstrução/validação do legado e aprovação da regra. Homologar regras e persistência; não inventar percentuais ou valores |
| PEND-004 | Validação de vitória | Máscaras completas verificadas pelo servidor; quatro marcas não geram vitória | Nenhuma alteração de autoridade do servidor; homologação funcional |
| PEND-005 | Empates e múltiplos ganhadores | Todos os cartões válidos no mesmo corte são persistidos; reconhecimento simultâneo confirmado | Formalizar unidade de rateio (cartela/jogador), fórmula por etapa, acumulado, precisão decimal e destinação de resíduos; implementar somente após política comercial aprovada |
| PEND-006 | Encerramento da rodada | Cartela cheia conclui automaticamente; 90 bolas sem cartela cheia também concluem a rodada; transições e cancelamento autorizados persistidos | Homologação operacional e recuperação após falha |
| PEND-007 | Reivindicação manual | Endpoint idempotente confirma somente ganhador já validado pelo motor; tentativas são auditadas | Fluxo formal de contestação e relatório/exportação |
| PEND-008 | Distribuição de cartelas | Associação jogador/rodada, distribuição pelo operador, entrada pública e capacidade de sala implementadas | Teste E2E de ponta a ponta e regras de moderação |
| PEND-009 | Identidade e OIDC | Configuração `NEA_OIDC_USE_LAST_KNOWN_GOOD_CONFIGURATION` e testes LKG/rotação aprovados no CI `50684234752` (run 484): PostgreSQL 73/73, domínio 42/42, API 49/49, total 164/164; artefatos `17389691470` (testes) e `17389153486` (backup/restore) | Homologar tenant remoto real, HTTPS/TLS externo, login/callback/logout, MFA, revogação e claims reais; definir explicitamente valor LKG por ambiente antes da homologação |
| PEND-010 | Hospedagem | API e SignalR implementados | Hospedagem persistente, domínio, TLS, CORS e operação |
| PEND-011 | Compra, venda, créditos e dinheiro | Fora do MVP de entretenimento | Não implementar sem nova decisão explícita |
| PEND-012 | E-mail e notificações externas | Outbox disponível; integrações externas fora do caminho crítico | Adaptadores permanecem desativados |
| PEND-013 | Mínimo de participantes | **Implementado e testado no CI 375:** dois usuários distintos e ativos exigidos antes de SORTEANDO | Ampliar teste de concorrência distribuída; manter política de entrada tardia separada |
| PEND-014 | Premiação e acumulado | Regras de Linha/Bingo e corte do Acumulado confirmadas; saldo progressivo entre rodadas e fórmula conceitual confirmados; unidade monetária indicada = R$ | Escopo do fundo (global/sala/modalidade/série), saldo inicial, contribuição por rodada, percentuais, aprovação de ajustes, rateio por cartela ou jogador, precisão, arredondamento, resíduos, estornos e evidência de pagamento. Livro-razão ainda não implementado; sem compra, wallet, saque ou integração de pagamento |
| PEND-015 | Reservas e prazos | Compra, venda e reservas fora do MVP de entretenimento | A referência histórica descreve direcionamento de reservas após prazo para rodada seguinte e tratamento de rodadas especiais em falhas técnicas/comunicação; não implementar sem decisão explícita |
| PEND-016 | Catálogo histórico de cartelas | Gerador atual cria cartelas sob demanda; não reproduz catálogo legado fixo | A referência cita uma série de 24.000 cartelas distintas; confirmar se era catálogo fechado, conjunto de combinações ou limite de distribuição, sem inferir algoritmo |
| PEND-017 | Agendamento de rodadas | **Implementação e validação automatizada concluídas na branch platform/online-foundation; homologação integrada pendente** | Migration 022, API, trabalhador com lease, listagem paginada, CRUD no PainelOperador e histórico imutável implementados. Servidor CI `50669213863`: 148/148; web CI `50669543681`: 15/15 unitários, 3/3 E2E e build. Testes cobrem concorrência, lease expirado, janela de queda após abertura e DST. Pendentes: OIDC real, ambiente hospedado/Neon, teste de kill abrupto, homologação em dispositivos/fusos reais, monitoramento e política de recorrência. |

## 3. Pendências técnicas de implementação

| ID | Item | Estado real | Critério remanescente |
|---|---|---|---|
| TEC-001 | Persistência PostgreSQL | Sorteio, rodadas, salas, participantes, cartelas, apuração e auditoria implementados | Testes adicionais de falha/recuperação e homologação Neon |
| TEC-002 | Migrations e papéis Neon | Migrations 001–019 criadas e testadas no PostgreSQL 18 descartável; inspeção somente de leitura confirma Neon novo sem tabelas de negócio | Revisar migrations e papéis mínimos; aplicar somente no plano de homologação autorizado |
| TEC-003 | Máquina de estados | Transições transacionais e eventos imutáveis implementados; encerramento automático por cartela cheia | Privilégios append-only, proteção contra alteração direta e trilha administrativa |
| TEC-004 | Outbox transacional | Persistência, reserva, tentativas e publicação SignalR implementadas | Dead-letter, métricas, alertas e teste de falha prolongada |
| TEC-005 | SignalR e recuperação | Hub autenticado, publicação privada por usuário e replay REST por cursor implementados | Testes reais de transporte, reconexão, perda de rede e deduplicação no navegador |
| TEC-006 | API REST | Rotas de identidade, salas, rodadas, participantes, cartelas, sorteio, apuração, painel público e auditoria implementadas; falha de banco/configuração retorna 503 | Testes HTTP adicionais de fluxos de negócio, limites, rate limiting e contratos versionados |
| TEC-007 | Interface React/PWA | Painéis de jogador, operador, auditor e público implementados | E2E navegador, acessibilidade, instalação PWA e dispositivos reais |
| TEC-008 | OIDC e RBAC | Validação JWT/OIDC e papéis Administrador, Operador, Jogador e Auditor implementados | Login real do provedor, sessão, revogação e E2E |
| TEC-009 | Auditoria e integridade | Eventos de rodada, alterações de estado de salas, marcações manuais e reivindicações persistidos; consulta de auditoria de sala restrita a Auditor/Administrador | Exportação, cadeia de hashes, trilha completa de ações administrativas e verificação independente |
| TEC-010 | Testes integrados | CI PostgreSQL 52/52, domínio 36/36 e HTTP 18/18: 106/106 aprovados; backup/restauração em PostgreSQL 18 descartável passou | E2E de navegador, transporte WebSocket, recuperação de rede, segurança OIDC real e homologação integrada |
| TEC-011 | Observabilidade e operação | Health/readiness, logs básicos e ensaio de backup/restauração PostgreSQL descartável implementados | Métricas, tracing, alertas, backup operacional Neon, retenção, RPO/RTO e runbooks |
| TEC-012 | Homologação multiplataforma | Layouts responsivos e PWA implementados | Testes em Windows, Linux, macOS, Android, iOS, tablets e TVs |
| TEC-013 | Agendador de rodadas | Implementação inicial no código; CI PostgreSQL ainda em execução no commit 8fbc514e; homologação pendente | Migration 022, serviço hospedado com lease/concorrência, execução idempotente, auditoria, rotas e UI implementados. Fechar CI, executar teste adicionado de lease expirado/reinício, validar atraso, concorrência e E2E. |
| TEC-014 | Livro financeiro da premiação | Não implementado como módulo completo; parâmetros comerciais continuam pendentes | Ledger append-only, carteiras separadas por modalidade, lançamentos idempotentes, rateio exato, compensações, reconciliação e testes PR-014/015/019 |
| TEC-015 | Acumulado Extra | Limite funcional de 40 bolas confirmado; persistência e movimentação financeira pendentes | Saldo progressivo persistente, contribuição versionada, preservação quando não conquistado e pagamento idempotente quando elegível |

## 4. Restrições de dados e segurança

- Não conectar nem copiar dados do SQL Server legado.
- Não conectar à base Neon do projeto `sorteio` nem ao clone `dbbingo`.
- Comparação com o legado exclusivamente documental, por código, relatórios e artefatos recuperados.
- O único banco de desenvolvimento autorizado é o projeto Neon novo `nea-loto-bingo-online`, banco `nea_loto_bingo`.
- Segredos e connection strings não podem ser gravados no Git.
- Não publicar resultados de sorteio antes da persistência durável.
- Não permitir que o cliente seja autoridade para marcações, ganhadores ou premiações.

## 5. Critérios para retirar uma pendência

Uma pendência só pode ser marcada como concluída quando houver:
- código ou decisão documentada;
- testes executados e resultado registrado;
- revisão de segurança quando aplicável;
- evidência de persistência/recuperação quando envolver banco;
- aprovação funcional quando alterar regra percebida pelo jogador.

## 6. Estado de produção

**PRODUCTION: HOLD.** A existência de código inicial ou testes unitários não equivale a homologação. Nenhum recurso de produção deve ser habilitado até o aceite integral dos critérios críticos.

## 7. Pendência de validação da automação

A primeira execução do fluxo `Testes do servidor .NET` (run **50531296418**, commit `8f63e68`) terminou como **failure** antes de iniciar qualquer etapa do job. A consulta ao job retornou lista de etapas vazia e não foi possível obter log de execução. Portanto:

- não há compilação confirmada;
- não há teste xUnit executado;
- não classificar a implementação como aprovada;
- obter uma nova execução com etapas registradas e analisar eventual erro de compilação/teste antes de considerar o domínio validado.

Os novos arquivos do domínio e dos testes foram enviados à branch `platform/online-foundation`; a execução automática correspondente precisa ser inspecionada.

## 8. Entrega desta continuação — máquina de estados

Arquivos adicionados:
- `apps/servidor/NeaLotoBingo.Dominio/Rodadas/EstadoRodada.cs`
- `apps/servidor/NeaLotoBingo.Dominio/Rodadas/TransicaoRodada.cs`
- `apps/servidor/NeaLotoBingo.Dominio/Rodadas/MaquinaEstadosRodada.cs`
- `apps/servidor/NeaLotoBingo.Dominio.Testes/MaquinaEstadosRodadaTests.cs`

O domínio agora representa os estados Rascunho, Pronta, Aberta, Pausada, Sorteando, Finalizando, Concluida e Cancelada. A máquina rejeita saltos de etapa, reabertura de estados terminais e cancelamento sem autorização explícita. Isso é validação de domínio em memória, não substitui transação nem controle de concorrência no PostgreSQL.

**Validação:** os testes foram escritos, mas ainda não foram executados. A máquina não está certificada até uma execução real do pipeline.


## 9. Diagnóstico e correção do primeiro erro reproduzível de CI

Na execução **50534576029**, o runner e o SDK .NET 10 foram inicializados corretamente, a restauração dos pacotes foi concluída e o projeto de domínio compilou. A etapa de testes falhou com erros `CS0246` para `Fact`, `Theory` e `InlineData`: o projeto de testes não importava o namespace `Xunit`.

Correção aplicada:
- arquivo `apps/servidor/NeaLotoBingo.Dominio.Testes/Usings.cs`;
- conteúdo: `global using Xunit;`;
- commit: `4eb1c9a376d462edc66ae0bd24ea9c17cb33df8e`.

A execução disparada por esse commit concluiu com **SUCCESS** (run **50534642596**, commit testado `4eb1c9a376d462edc66ae0bd24ea9c17cb33df8e`). Compilação e testes concluídos: **19 aprovados, 0 reprovados, 0 ignorados**. O relatório TRX foi publicado no artefato `testes-servidor-dotnet` (artifact ID `17327923262`).


## 10. Validação automatizada concluída

- Workflow: `Testes do servidor .NET`
- Execução: **50534642596**
- Commit testado: `4eb1c9a376d462edc66ae0bd24ea9c17cb33df8e`
- Resultado: **SUCCESS**
- Testes: **19 aprovados; 0 reprovados; 0 ignorados**
- Artefato TRX: `testes-servidor-dotnet`, ID `17327923262`
- Escopo: build e testes unitários do domínio em .NET 10 no runner GitHub Actions.

Essa aprovação cobre somente o projeto de domínio e os testes unitários presentes nessa execução. Não certifica PostgreSQL, concorrência entre instâncias, API, SignalR, autenticação, interface, recuperação ou produção.


## 11. Persistência PostgreSQL — implementação inicial compilada

Arquivos adicionados:
- `apps/servidor/NeaLotoBingo.Persistencia.PostgreSQL/NeaLotoBingo.Persistencia.PostgreSQL.csproj`
- `apps/servidor/NeaLotoBingo.Persistencia.PostgreSQL/RepositorioSorteioPostgreSQL.cs`
- `apps/servidor/NeaLotoBingo.Persistencia.PostgreSQL/Migrations/001_fundacao_sorteio.sql`

A implementação usa Npgsql e:
- abre transação SERIALIZABLE;
- bloqueia a linha da rodada com `SELECT ... FOR UPDATE`;
- consulta a chave idempotente antes de validar o estado, permitindo replay seguro;
- aceita sorteio somente nos estados ABERTA e SORTEANDO;
- impede número repetido e escolhe outro número disponível com CSPRNG quando o candidato já foi usado;
- persiste bola, chave idempotente e mudança ABERTA → SORTEANDO na mesma transação;
- retorna o evento somente depois do commit.

A migration cria `rodadas`, `bolas_sorteadas` e `chaves_idempotencia`, com PKs, FKs, CHECKs e unicidades por rodada. **A migration não foi aplicada ao Neon** e nenhum acesso ao banco foi realizado nesta etapa.

### CI após a inclusão da persistência

- Execução: **50534772445**
- Commit: `a7db74deaaaef0939a8583835481f7d5188c28ed`
- Resultado: **SUCCESS**
- Compilação do módulo PostgreSQL: **Build succeeded**
- Testes de domínio: **19 aprovados; 0 reprovados; 0 ignorados**
- Artefato TRX: `testes-servidor-dotnet`, ID `17328357639`

O CI valida compilação, não execução contra um PostgreSQL real. Permanecem pendentes testes de integração, concorrência, falhas de conexão, replay idempotente e recuperação transacional. A revisão da migration e a criação de papéis do banco também permanecem pendentes.


## 12. Testes de integração PostgreSQL preparados

Foi criado o projeto `apps/servidor/NeaLotoBingo.Persistencia.Testes`, com testes para:
- persistência e replay idempotente;
- substituição de candidato repetido por número disponível;
- rejeição de sorteio em rodada pausada;
- 24 chamadas concorrentes na mesma rodada, com sequência e números únicos.

O workflow passou a iniciar um serviço descartável `postgres:18-alpine`, aplicar a migration nesse banco efêmero por meio dos testes e compilar/executar a suíte de integração. A variável `NEA_TEST_DATABASE_URL` é fornecida apenas pelo job.

**Segurança de dados:** o teste automatizado não utiliza o projeto Neon, não usa SQL Server legado e não acessa o clone `dbbingo`. O banco do container é descartável.

A execução que inclui esse novo fluxo está aguardando runner no GitHub Actions: **run 50534915389**, commit `4202954e312c9d9a2707e79a678d71ec2347ec82`. A suíte de integração permanece **PENDENTE** até o resultado do job. A migration ainda não foi aplicada no Neon novo.


## 13. Correção do teste de replay e Outbox transacional

### Falha de integração identificada

A execução **50534915389** compilou a persistência e os testes, mas a suíte PostgreSQL terminou com **3 aprovados e 1 reprovado**. A falha ocorreu no teste de replay idempotente: a comparação integral do record incluía `DateTimeOffset`, enquanto `TIMESTAMPTZ` do PostgreSQL normaliza a precisão temporal para microssegundos. Os campos de identidade, sequência e número eram iguais; a comparação integral de ticks não era adequada.

Correção aplicada no commit `66481f66921697212d022bf1a6f070461ac41d82`: o teste agora compara os campos de identidade e o instante em milissegundos, sem confundir precisão de armazenamento com duplicidade do evento. A confirmação depende da nova execução do CI.

### Outbox criada

Arquivos:
- `Migrations/002_outbox_transacional.sql`
- `Migrations/003_reserva_outbox.sql`
- `Outbox/OutboxMensagem.cs`
- `Outbox/RepositorioOutboxPostgreSQL.cs`

A inserção de `BOLA_SORTEADA` agora ocorre na mesma transação que grava a bola e a chave idempotente. O repositório de Outbox implementa:
- reserva de lote com `FOR UPDATE SKIP LOCKED`;
- prazo de reserva e identificação do publicador;
- incremento de tentativas;
- confirmação de publicação vinculada ao publicador que reservou;
- liberação da reserva e registro de erro para nova tentativa.

A entrega projetada é **pelo menos uma vez**; consumidores devem deduplicar usando o identificador da mensagem. Ainda não há publicador SignalR, política de backoff, fila de mensagens mortas nem métricas operacionais. A Outbox ainda não foi executada contra o Neon.

### CI das alterações

Execuções disparadas em commits sucessivos estão em fila/em andamento, incluindo **50535260477** (commit `a4ad2783a0a600c5b5d3eae2f26544c23fdf7bb7`). A aprovação da nova suíte PostgreSQL ainda não foi observada. Não declarar a integração concluída antes do resultado.


## 14. Resultado confirmado dos testes PostgreSQL

A execução **50535180290**, commit `66481f66921697212d022bf1a6f070461ac41d82`, concluiu com **SUCCESS**:
- build da persistência: aprovado;
- build dos testes de integração: aprovado;
- PostgreSQL 18 efêmero: inicializado;
- integração: **4 aprovados, 0 reprovados**;
- domínio: **19 aprovados, 0 reprovados**.

Os quatro testes confirmaram replay idempotente, substituição de candidato repetido, rejeição de rodada pausada e serialização de 24 chamadas concorrentes na mesma rodada.

Esse resultado antecede a inclusão da gravação Outbox e dos testes adicionais da Outbox. As execuções que incluem esses últimos commits ainda precisam concluir. Portanto, os resultados acima não certificam as alterações posteriores.

## 15. Testes da Outbox adicionados

Foram adicionados dois testes de integração:
- reserva e confirmação de publicação, garantindo que uma mensagem publicada não volte ao lote;
- falha de publicação, liberação da reserva e nova tentativa por outro publicador, com contador incrementado.

A suíte de integração passa a conter seis testes previstos. A contagem só será confirmada após o CI concluir no commit que inclui esses testes.


## 16. API ASP.NET Core — base operacional

Criado o projeto `apps/servidor/NeaLotoBingo.Api` (.NET 10) com:
- `GET /api/v1/saude`: liveness HTTP sem expor informações internas;
- `GET /api/v1/prontidao`: readiness que valida conectividade PostgreSQL e retorna 503 quando a configuração/conexão está ausente;
- documento OpenAPI habilitado somente no ambiente Development;
- configuração de banco por `NEA_DATABASE_URL`, sem armazenar segredo no código.

Ainda não existem endpoints de comando de rodada, cartelas, ganhadores ou administração. Eles não serão expostos anonimamente: devem aguardar autenticação/autorização OIDC/RBAC e validação de contratos.

### Dependência OpenAPI e segurança

O primeiro build da API detectou `NU1903`: a dependência transitiva `Microsoft.OpenApi 2.0.0` estava sinalizada por vulnerabilidade de alta severidade GHSA-v5pm-xwqc-g5wc. O advisory informa que a linha 2.x está corrigida a partir da versão 2.7.5. Foi fixada referência direta à versão 2.7.5 para evitar restaurar a versão vulnerável. A confirmação depende do build subsequente. Fonte: https://github.com/advisories/GHSA-v5pm-xwqc-g5wc

## 17. Auditoria persistida das transições de rodada

Adicionados:
- `Migrations/004_auditoria_rodada.sql`
- `RepositorioRodadaPostgreSQL.cs`

A criação de rodada começa em RASCUNHO e grava evento inicial. As transições usam bloqueio `FOR UPDATE`, validam a máquina de estados de domínio e registram o evento sequencial em `eventos_rodada`, além de uma mensagem Outbox, na mesma transação. A trilha é append-only pela implementação do repositório; restrições de privilégios PostgreSQL e política de retenção ainda serão configuradas.

Testes de integração adicionados para transições válidas e rejeição de saltos de estado sem alteração da trilha. A nova suíte deve chegar a oito testes PostgreSQL, mas o total só será considerado confirmado após CI.


## 18. Homologação automatizada da API, persistência, Outbox e rodadas

A execução **50535540311** (commit `0084fbac0242cf63f52893a94a45dfffb34e10f1`) concluiu com **SUCCESS**. Etapas concluídas:
- build do módulo PostgreSQL: sucesso;
- build da API ASP.NET Core: sucesso;
- build dos testes de integração: sucesso;
- PostgreSQL 18 efêmero: inicializado;
- testes de persistência/rodadas/Outbox: **8 aprovados, 0 reprovados**;
- testes de domínio: **19 aprovados, 0 reprovados**.

Os oito testes PostgreSQL cobrem:
1. persistência e replay idempotente;
2. substituição de candidato já sorteado;
3. rejeição de rodada pausada;
4. 24 chamadas concorrentes com sequência/números únicos;
5. reserva e confirmação de mensagem Outbox;
6. liberação e nova reserva após falha de publicação;
7. criação e transições válidas com trilha sequencial;
8. rejeição de salto de estado sem evento adicional.

**Total confirmado nessa execução: 27 testes aprovados (19 domínio + 8 PostgreSQL), nenhum reprovado.**

A API foi compilada com a dependência Microsoft.OpenApi fixada em 2.7.5 para evitar a versão 2.0.0 sinalizada pelo advisory GHSA-v5pm-xwqc-g5wc. A execução não iniciou servidor HTTP em ambiente implantado e não testa OIDC, SignalR, Neon, papéis de banco, backup ou interface.

Aprovação restrita ao commit testado. Commits documentais posteriores não alteram o código validado, mas qualquer alteração de código subsequente deve disparar e passar novamente pelo CI.


## 19. Revalidação integral após correções e documentação

A execução mais recente **50535588822**, no commit `56bd22aa6913f28931491138229f6450d440ea7f`, concluiu com **SUCCESS** após compilar:
- persistência PostgreSQL;
- API ASP.NET Core;
- projeto de testes PostgreSQL;
- testes unitários do domínio.

Resultados repetidos nessa execução:
- PostgreSQL: **8/8 aprovados**;
- domínio: **19/19 aprovados**;
- total: **27/27 aprovados**, sem falhas ou testes ignorados.

Essa execução confirma que a correção da dependência OpenAPI (Microsoft.OpenApi 2.7.5), a auditoria persistida de rodadas, as migrations 001–004 e os testes Outbox/rodadas compilam e passam no PostgreSQL efêmero do CI.

Ainda não houve aplicação das migrations ao Neon novo nem teste de conexão da API implantada. A próxima etapa de dados reais exige revisão explícita e execução controlada no banco `nea_loto_bingo`; nenhum banco legado será conectado.


## 14. Identidade OIDC, autorização e SignalR — implementação inicial

Arquivos adicionados/alterados:
- `apps/servidor/NeaLotoBingo.Api/Program.cs`
- `apps/servidor/NeaLotoBingo.Api/NeaLotoBingo.Api.csproj`
- `apps/servidor/NeaLotoBingo.Api/TempoReal/HubBingo.cs`
- `docs/online/IDENTIDADE-E-AUTORIZACAO-OIDC.md`

Implementado:
- validação JWT Bearer por autoridade OIDC configurável;
- validação de emissor, audiência, assinatura e expiração;
- metadados HTTPS obrigatórios e tolerância de relógio de 60 segundos;
- papéis `administrador`, `operador`, `jogador` e `auditor`, com políticas nomeadas;
- política global de fallback que exige autenticação;
- endpoints de saúde e prontidão explicitamente anônimos;
- endpoint autenticado `GET /api/v1/identidade`;
- Hub SignalR autenticado em `/hubs/bingo`;
- associação da conexão ao grupo privado `usuario:{sub}`;
- leitura de `access_token` da query string limitada ao caminho do Hub, para compatibilidade WebSocket.

Limites deliberados:
- nenhum método de ingresso em sala/rodada foi exposto;
- não há publicação de bolas nem consumidor SignalR da Outbox;
- autorização de propriedade de cartela/rodada ainda não existe;
- tenant OIDC real, claims de papel reais e tokens de homologação ainda não foram configurados;
- testes específicos 401/403, assinatura, emissor, audiência, expiração, papéis, handshake e reconexão ainda estão pendentes;
- tokens em query string exigem HTTPS/WSS e redação de logs para evitar vazamento.

### Execuções de CI desta camada

- Run **50536103289**: **FAILURE** na compilação da API porque a alteração do código foi publicada antes da dependência `Microsoft.AspNetCore.Authentication.JwtBearer`; a falha de ordenação entre commits foi identificada nos logs.
- Run **50536106822**: **SUCCESS** após a dependência ser incluída; compilação da API, compilação dos testes PostgreSQL, testes de integração PostgreSQL e testes de domínio concluídos com sucesso.
- Run **50536188434**: **FAILURE** porque o commit do `Program.cs` foi testado antes de o arquivo `HubBingo.cs` estar presente no commit verificado; erro `CS0234` de namespace ausente, causado pela ordem dos commits. O arquivo já foi incluído na branch e uma execução posterior validou o conjunto completo.

A aprovação da run 50536106822 cobre a camada OIDC/RBAC sem o Hub adicionado depois. Não usar essa aprovação para declarar SignalR validado.

**Estado:** OIDC/RBAC implementado em nível inicial; Hub SignalR adicionado e aguardando CI; homologação real pendente. **PRODUCTION: HOLD.**


### CI do Hub SignalR

- Run **50536261870** (run number 45), commit **92d8fbb0c722e1d323e560aae7d8fcabaea71c6f**: **SUCCESS**.
- Compilação da persistência PostgreSQL: sucesso, 0 avisos e 0 erros.
- Compilação da API com OIDC/RBAC e Hub SignalR: sucesso, 0 avisos e 0 erros.
- Compilação dos testes de integração: sucesso.
- Testes PostgreSQL: **8 aprovados, 0 reprovados, 0 ignorados**.
- Testes de domínio: **19 aprovados, 0 reprovados, 0 ignorados**.
- Total desta execução: **27 aprovados, 0 reprovados, 0 ignorados**.

A execução **50536316190** (run number 46), commit `fe9d5a7952c8de9d97641bcd0853bc6cdd7e8e46`, concluiu com **SUCCESS**. A API e o Hub SignalR compilaram com 0 avisos e 0 erros; os testes PostgreSQL passaram (8/8) e os testes de domínio passaram (19/19). Essa run confirma o conjunto no commit sincronizado. Ainda não inclui testes específicos de autenticação HTTP ou handshake SignalR.


A execução de confirmação final **50536316190** terminou **SUCCESS**:
- API com Hub SignalR: compilação aprovada, 0 avisos e 0 erros.
- Persistência: compilação aprovada.
- Integração PostgreSQL: **8/8 aprovados**.
- Domínio: **19/19 aprovados**.
- Total: **27/27 aprovados, 0 reprovados, 0 ignorados**.


## 15. Participação em rodadas e entrega SignalR restrita

### Implementação

- Migration `005_participantes_rodada.sql`: cria associação por `rodada_id` e `usuario_sub`, com trilha de associação/revogação e índice parcial de participantes ativos.
- `RepositorioParticipacaoRodadaPostgreSQL`: associação idempotente, revogação, consulta de participação e listagem de destinatários ativos.
- `POST /api/v1/rodadas/{rodadaId}/participantes`: protegido pela política `Operador`; o ator é obtido exclusivamente do claim OIDC `sub`.
- Hub SignalR: identificador do cliente mapeado pelo claim OIDC `sub`, sem confiar em identificador enviado pelo navegador.
- Publicador Outbox: consulta participantes ativos no PostgreSQL para cada evento e usa `Clients.Users`; não transmite a um grupo aberto de rodada.
- Sem participantes ativos, a mensagem não é descartada: a reserva é liberada e a mensagem será tentada novamente.
- Entrega pelo menos uma vez; cliente deverá deduplicar pelo identificador de evento e reconciliar sequência após reconexão.

A revogação impede novas entregas cujo conjunto de destinatários seja consultado após a gravação da revogação. Uma mensagem já em trânsito no instante da revogação pode completar sua entrega.

### CI da associação de participantes

- Run **50537028950** (run 54), commit `426401f0db3e4baa89c45ef769d2aa83bb6aec62`: **SUCCESS**.
- Compilação da persistência, API e testes: sucesso, 0 avisos e 0 erros nas etapas .NET.
- Integração PostgreSQL: **11 aprovados, 0 reprovados, 0 ignorados**.
- Domínio: **19 aprovados, 0 reprovados, 0 ignorados**.
- Total: **30/30 aprovados**.
- Run **50537065741** (run 55), commit `3a004913660dba06555b9afb8dab127708454765`: **SUCCESS**, incluindo a consulta de destinatários ativos.
- Run **50537072612** (run 56), commit `e9f6f8e718bca8f73b1b04f6057c5e957d64b714`: **SUCCESS**, incluindo o mapeamento do usuário SignalR pelo `sub`.

### Pendências ainda abertas

- A execução CI do publicador usando `Clients.Users` e do registro de `IUserIdProvider` ainda precisa terminar.
- Testes específicos de publicação SignalR, destinatário revogado, falha entre envio e confirmação, deduplicação e reconexão.
- Dead-letter e métricas operacionais; o backoff atual é limitado, mas não substitui política de descarte/alerta.
- OIDC real, teste 401/403 e validação dos claims de papéis.
- Migration 005 ainda não aplicada ao Neon novo.
- Autorização por propriedade de cartela ainda não implementada.

**Estado:** associação por rodada implementada e testes PostgreSQL iniciais aprovados; entrega SignalR restrita em validação contínua. **PRODUCTION: HOLD.**


## 16. Correção da entrega offline e recuperação por cursor

Foi identificado que uma publicação SignalR bem-sucedida não comprova que um jogador desconectado recebeu o evento. Por isso, a entrega ao vivo foi complementada com uma trilha persistida e uma API de recuperação.

Implementado:
- `RepositorioSorteioPostgreSQL` também grava cada bola em `eventos_rodada`, na mesma transação da bola e da Outbox.
- A sequência de `eventos_rodada` é única por rodada e abrange transições e bolas; a bola mantém sua sequência própria de sorteio.
- `RepositorioEventosRodadaPostgreSQL` consulta a trilha por cursor e limite.
- `GET /api/v1/rodadas/{rodadaId}/eventos?aposSequencia=0&limite=100` valida participação do jogador; administrador, operador e auditor têm leitura privilegiada.
- O payload SignalR diferencia `eventoId` (identidade lógica do evento) de `mensagemOutboxId` (identidade da entrega), para deduplicação consistente.

A recuperação por cursor é necessária mesmo com Outbox: SignalR não é armazenamento histórico e um cliente offline pode não receber uma transmissão ao vivo. O cliente deverá reconectar, consultar os eventos posteriores à última sequência confirmada, aplicar em ordem e deduplicar pelo `eventoId`.

### Testes já confirmados da associação e destinatários

- Run **50537098596** (run 59), commit `b9f0c95adff1ac3bbf34524446c4644ecbcbfceb`: **SUCCESS**.
- Persistência PostgreSQL: **12 aprovados, 0 reprovados, 0 ignorados**.
- Domínio: **19 aprovados, 0 reprovados, 0 ignorados**.
- Total: **31/31 aprovados**.
- Compilações .NET: 0 avisos e 0 erros.

### CI da trilha unificada e endpoint de replay

Execuções acionadas:
- Run **50537233500**: gravação de bolas na trilha unificada.
- Run **50537245007**: repositório de consulta de eventos.
- Run **50537258890**: endpoint REST de recuperação.
- Run **50537273580**: teste de paginação e sequência unificada.

Essas execuções ainda precisam terminar. Os testes de API e de transporte SignalR não foram adicionados; o teste de persistência verifica a trilha e a paginação diretamente no PostgreSQL.

**Estado:** recuperação por cursor implementada; validação CI do conjunto completo pendente. Migration 005 e demais migrations ainda não foram aplicadas ao Neon. **PRODUCTION: HOLD.**


### Atualização de validação da trilha unificada

- Run **50537233500** (run 61), commit `fcaec8bae3a96fe82e5e5a8f36419aa82b7c80d0`: **SUCCESS**; compilação completa, PostgreSQL **12/12** e domínio **19/19**.
- Run **50537245007** (run 62), commit `ef2c5eb3e7cf692506d574a8dbffc5f2e72e8039`: **SUCCESS**; repositório de consulta paginada compilado e suites existentes aprovadas.
- Run **50537258890** (run 63), commit `cfaa4690f4ec4d58caeffcb592334def8316f656`: **SUCCESS**; endpoint REST de recuperação compilado e suites existentes aprovadas.
- Runs **50537273580** (run 64), **50537283817** (run 65) e **50537306105** (run 66): **FAILURE** no teste preexistente `OutboxReservaMensagemEConfirmaPublicacao`. A asserção esperava que a reserva global da Outbox contivesse exatamente uma mensagem, mas a trilha ampliada passou a registrar corretamente criação/transições de outras rodadas. O erro era o isolamento da asserção do teste; não houve erro de compilação nem falha na nova consulta de eventos.
- Correção: teste agora seleciona a mensagem pelo `AgregadoId` da rodada sob teste e confirma que essa mensagem não volta a ser reservada após a publicação. Commit corretivo: `a61fddc86a5e22efbc9c928276886d5c1fc65b43`.
- A nova execução após a correção está pendente. Não considerar a recuperação por cursor homologada até essa execução concluir.

### Ajuste operacional do publicador

O lote foi reduzido para cinco mensagens e a reserva ampliada para dez minutos. Isso evita que o processamento sequencial de um lote com backoff por falha ultrapasse facilmente o prazo da reserva. O dead-letter e as métricas continuam pendentes.


### Resultado da correção do teste da Outbox

- Run **50537424632** (run 68), commit `a61fddc86a5e22efbc9c928276886d5c1fc65b43`: testes concluídos com **SUCCESS**.
- Persistência PostgreSQL: **13 aprovados, 0 reprovados, 0 ignorados**.
- Domínio: **19 aprovados, 0 reprovados, 0 ignorados**.
- Total: **32/32 aprovados**.
- Compilações: 0 erros. Essa execução ainda apresentou avisos xUnit2031 em duas asserções, corrigidos no commit `9b43e9b33201228886db54d76c4b9f018b5f6d74`.
- A falha das runs 64–67 foi causada pela asserção global do teste Outbox e foi corrigida; não se deve ocultar as execuções FAILURE do histórico.

Runs **50537466433** (run 69) e **50537475073** (run 70): **SUCCESS**, incluindo o isolamento do teste de retry da Outbox e a compilação do contrato de revogação. Runs **50537485394** (run 71), **50537501810** (run 72) e **50537524077** (run 73) ainda estão em andamento, validando o endpoint de revogação e a remoção dos avisos xUnit. Registrar o resultado final após conclusão.


## 17. Módulo inicial de jogadores e cartelas — implementação em validação

### Escopo implementado na branch de trabalho

- Migration `006_jogadores_cartelas.sql`: tabelas `jogadores`, `cartelas` e `cartela_numeros`, com chaves, restrições de faixa, posição, unicidade e vínculo com participante da rodada.
- Domínio `CartelaDistribuida`: identifica cartela, rodada, usuário proprietário, ordem e instante de criação; reutiliza a validação de 15 números distintos entre 1 e 90.
- `RepositorioCartelasPostgreSQL`: bloqueia a rodada com `FOR UPDATE`, só distribui em `RASCUNHO` ou `PRONTA`, exige participante ativo e grava cartela e suas 15 posições na mesma transação.
- `POST /api/v1/rodadas/{rodadaId}/cartelas`: protegido pela política `Operador`; o servidor gera os números e não aceita números definidos pelo cliente.
- `GET /api/v1/rodadas/{rodadaId}/minhas-cartelas`: protegido pela política `Jogador`; usa exclusivamente o claim `sub` para filtrar a propriedade.
- Testes de domínio do vínculo cartela/rodada/jogador.
- Testes PostgreSQL para distribuição, consulta por proprietário, isolamento entre usuários, participante revogado e bloqueio de distribuição após abertura da rodada.

### Decisões e limites

- A distribuição é permitida somente antes da abertura da rodada. O bloqueio da linha da rodada serializa distribuição com transições concorrentes que também respeitem o bloqueio.
- A associação à rodada é uma pré-condição; cartela não pode ser criada para usuário não participante ou participante revogado.
- A geração atual permanece provisória: 15 números aleatórios distintos de 1..90, ordenados e divididos em três grupos consecutivos de cinco. Não equivale a uma matriz tradicional por dezenas/colunas.
- Marcação e apuração ainda não foram adicionadas ao módulo de cartelas. As marcações serão derivadas das bolas persistidas e validadas pelo servidor; não confiar em estado visual enviado pelo cliente.
- A tabela `jogadores` foi criada como base para perfil, mas o fluxo de perfil/nome de exibição ainda precisa de endpoint e política próprios.
- Limites de quantidade de cartelas por jogador permanecem configuráveis e não foram inventados como regra oficial.
- A migration 006 não foi aplicada ao Neon. O CI executa migrations em PostgreSQL descartável.

### Incidente e validação

- Run **50537822796** (run 78), commit `bf3c4075...`: **FAILURE** na compilação da API. A etapa de domínio e persistência compilou; o build da API falhou após inclusão das rotas. A causa reproduzida no código foi parâmetro/variável não utilizado no tratamento de exceção, com `TreatWarningsAsErrors=true`.
- Correção aplicada no commit `51beb09a...`: remoção do parâmetro não utilizado e ajuste da assinatura da rota.
- Runs 79 e 80 e run 81, que inclui os testes de integração de cartelas, foram disparadas; seus resultados devem ser registrados após conclusão.
- Não declarar módulo aprovado até o CI do commit final concluir com sucesso e incluir os testes PostgreSQL.

### Próximas atividades

1. Confirmar runs 79–81 e corrigir qualquer falha de build/teste antes de avançar.
2. Acrescentar endpoint e persistência de perfil do jogador, sem guardar credenciais.
3. Implementar leitura de cartelas e marcações automáticas derivadas da trilha de bolas.
4. Implementar reivindicação manual como comando idempotente, validado integralmente no servidor.
5. Criar testes de concorrência de distribuição, duplicidade de ordem e corrida com revogação/abertura da rodada.
6. Criar testes HTTP 401/403 e ownership; testar SignalR e reconexão.
7. Revisar privilégios mínimos e triggers/constraints de integridade antes da aplicação de migrations no Neon.

**Estado atual:** código inicial de jogadores/cartelas implementado na branch isolada; CI em andamento após uma falha de compilação já corrigida. **PRODUCTION: HOLD.**


### Registro de falhas e correções após a primeira implementação

- Runs **50537822796** (78) e **50537832123** (79): falharam na compilação da API porque o tratamento de `UnauthorizedAccessException` declarava uma variável não utilizada; o projeto trata avisos como erros. Correção no commit `51beb09a...`; run **50537839148** (80) concluiu **SUCCESS**, incluindo build da API e as suítes anteriores.
- Run **50537893269** (81): compilação dos testes de integração falhou por uma sequência literal `
` inserida antes do método auxiliar no arquivo de testes. O erro foi confirmado nos logs como `CS1056: Unexpected character '\\'` na linha 365. Correção aplicada no commit `a218d83a...`, substituindo o texto literal por quebra de linha real.
- Run **50537934102** (82): também testou o conteúdo anterior à correção e terminou com **FAILURE**; não representa o commit corrigido.
- Run **50538018550** (83), commit `a218d83a...`: nova execução acionada para validar a correção e executar os três novos testes PostgreSQL. Resultado ainda pendente nesta atualização.
- Nenhuma falha foi omitida. O módulo permanece em validação até a run 83 (ou posterior) confirmar build e testes de integração.



### Resultado final da execução 83 — módulo inicial aprovado no CI

- Run **50538018550** (run 83), commit testado `a218d83ac45e933929424f7e6356d475847c4252`: **SUCCESS**.
- Compilação persistência PostgreSQL: sucesso.
- Compilação API ASP.NET Core: sucesso.
- Compilação dos testes de integração: sucesso.
- PostgreSQL 18 descartável, migrations 001–006: aplicadas com sucesso durante os testes.
- Testes de integração PostgreSQL: **16 aprovados, 0 reprovados, 0 ignorados**.
- Testes de domínio: **19 aprovados, 0 reprovados, 0 ignorados**.
- Total: **35/35 testes aprovados**.

Os três testes novos confirmaram:
1. distribuição transacional e leitura da cartela pelo jogador proprietário, sem exposição na consulta de outro usuário;
2. rejeição de distribuição para participante revogado;
3. rejeição de distribuição após abertura da rodada.

A execução também confirmou a criação das tabelas da migration 006 no PostgreSQL efêmero do CI. **Não houve aplicação ao Neon.** O resultado valida build e testes no commit indicado; não certifica autenticação real, rotas HTTP em execução, marcação de cartelas, apuração, SignalR, OIDC ou produção.

**Estado:** módulo inicial de distribuição/consulta de cartelas aprovado em CI no commit 83. Próxima etapa: perfil do jogador, marcação automática derivada da trilha de bolas e reivindicação validada no servidor. **PRODUCTION: HOLD.**


## 18. Perfil básico do jogador — implementação inicial

Arquivos adicionados:
- `apps/servidor/NeaLotoBingo.Dominio/Jogadores/PerfilJogador.cs`
- `apps/servidor/NeaLotoBingo.Persistencia.PostgreSQL/RepositorioJogadoresPostgreSQL.cs`
- `apps/servidor/NeaLotoBingo.Api/Jogadores/RotasJogadores.cs`

Rotas:
- `PUT /api/v1/jogadores/meu-perfil`: cria ou atualiza somente o perfil do usuário autenticado.
- `GET /api/v1/jogadores/meu-perfil`: consulta somente o perfil vinculado ao claim `sub`.

O perfil guarda apenas identificador OIDC, nome de exibição e datas. Não armazena senha, e-mail ou credenciais do provedor. O upsert preserva a data de criação e atualiza o nome/data de atualização. Nome obrigatório, sem espaços nas extremidades e limitado a 100 caracteres.

Foi adicionado teste PostgreSQL para criação, atualização, preservação da data de criação e isolamento entre usuários. As execuções 84–89 estão sendo disparadas em sequência após os commits; o resultado final deve ser consultado antes de declarar o perfil aprovado.

Pendências: política de alteração de nome, moderação de conteúdo, testes HTTP 401/403, limites de frequência e integração real com OIDC. O endpoint não permite consultar perfil de terceiros.

**Estado:** perfil básico implementado; CI em validação. **PRODUCTION: HOLD.**


### Resultado do CI do perfil do jogador

- Run **50538186772** (run 89), commit `38d6fb14d3c0da238877b9d874778aa5a13161c9`: **SUCCESS**.
- Persistência, API e projeto de integração: compilação aprovada.
- PostgreSQL 18 efêmero e migrations 001–006: sucesso.
- Integração PostgreSQL: **17 aprovados, 0 reprovados**.
- Domínio: **19 aprovados, 0 reprovados**.
- Total: **36/36 aprovados**.

O teste de perfil confirmou criação e atualização do nome público, preservação da data de criação e ausência de perfil ao consultar outro identificador. A run 88 falhou por quebra de linha literal no arquivo de testes; a correção foi aplicada antes da run 89 e o histórico de falhas foi preservado.

## 19. Marcação automática derivada das bolas sorteadas

Adicionado:
- `CartelaComMarcacoes.cs`: visão de domínio com números e posições marcadas calculadas a partir da lista de bolas sorteadas.
- `RepositorioCartelasPostgreSQL.ListarDoUsuarioComMarcacoesAsync`: consulta cartelas do usuário autenticado e faz LEFT JOIN com `bolas_sorteadas` da mesma rodada.
- `GET /api/v1/rodadas/{rodadaId}/minhas-cartelas` agora retorna a visão com marcações automáticas calculadas no servidor.
- Teste de integração que distribui cartela antes da abertura, abre a rodada, persiste uma bola e confirma que somente a posição correspondente aparece marcada.

As marcações não são gravadas como estado autoritativo separado: são derivadas da trilha persistida de bolas, evitando divergência entre cartela e sorteio e impedindo que o cliente declare números marcados. A consulta é restrita pelo claim `sub`.

A validação CI dessa camada está em execução a partir do commit `63570a0b...`; aguardar o resultado antes de declarar a marcação automática aprovada. Reivindicação de vitória, padrões configuráveis e validação de premiação continuam pendentes.


## 20. Reconciliação obrigatória das apresentações e premiação tradicional

A decisão funcional anterior foi recuperada: “both” significa oferecer as duas apresentações da mesma cartela, e não dois cartões diferentes:
- **3x9:** matriz lógica tradicional do bingo de 90 bolas, com 15 números, cinco por linha, um a três números em cada coluna e faixas numéricas tradicionais;
- **3x5:** apresentação compacta das mesmas 15 posições, agrupadas pelas três linhas. Não gera nem compra uma cartela adicional.

A regra de premiação **traditional** define três etapas:
1. uma linha completa;
2. duas linhas completas;
3. cartela cheia.

O domínio recebeu Cartela90, PosicaoCartela90, geração CSPRNG com validação por faixa/linha/coluna, projeção compacta 3x5, catálogo de máscaras e avaliador das etapas tradicionais. A migration 006 foi ampliada com coordenadas de linha/coluna e validação diferida no PostgreSQL para exigir 15 posições, cinco por linha, uma a três por coluna, faixas numéricas e ordenação vertical.

A API de distribuição passa a retornar a matriz 3x9 e a visão compacta 3x5. A persistência passa a gravar as coordenadas para reconstruir ambas as apresentações. A implementação ainda depende da confirmação do CI após a correção SQL; a falha detectada na validação de coluna ambígua foi registrada e corrigida no commit 228715af.

Permanecem pendentes: interface visual 3x9/3x5, persistência de apurações por etapa, ganhadores simultâneos, política de encerramento e homologação funcional das regras tradicionais. **PRODUCTION: HOLD.**


### Resultado CI da matriz 3x9 e premiação tradicional

- Run **50538694216** (run 114), commit testado `228715af92be149285b7e301340dee4454724b19`: **SUCCESS**.
- Persistência PostgreSQL, API e testes: compilação aprovada.
- Migrations 001–006 aplicadas no PostgreSQL 18 descartável; triggers diferidos da cartela 3x9 executados durante os testes.
- Integração PostgreSQL: **18 aprovados, 0 reprovados, 0 ignorados**.
- Domínio: **23 aprovados, 0 reprovados, 0 ignorados**.
- Total: **41/41 aprovados**.

A run 114 validou geração da matriz tradicional 3x9, cinco números por linha, um a três por coluna, faixas numéricas, projeção 3x5, persistência das coordenadas e catálogo/avaliação das etapas tradicionais. A falha da run 109 (18 testes: 16 aprovados e 2 reprovados) identificou ambiguidade SQL no nome da coluna `coluna`; correção qualificada por `g.coluna` aplicada no commit `228715af` e confirmada pela run 114. As falhas anteriores 102–108 de compilação por assinatura antiga da rota e testes ainda não atualizados foram preservadas no histórico.

O resultado confirma somente o commit 228715af. Alterações posteriores para incluir posição marcada 3x9 e ajustes de descrição exigem nova execução CI.


### Revalidação da marcação nas duas apresentações

- Run **50538750771** (run 116), commit testado `81716d9a4e5964de3982d8de5b3a5c96e542898b`: **SUCCESS**.
- Compilações persistência, API e testes: sucesso.
- Integração PostgreSQL: **18/18 aprovados**.
- Domínio: **23/23 aprovados**.
- Total: **41/41 aprovados**.

O teste de marcação agora confirma que a mesma bola persistida aparece marcada tanto no índice da projeção 3x5 quanto na coordenada linha/coluna da matriz 3x9. O commit também atualiza a descrição da distribuição. A validação ainda não cobre a interface web real.


## 21. Apuração tradicional transacional e ganhadores simultâneos

Implementação adicionada:
- Migration 007: tabelas `etapas_premiacao_rodada` e `ganhadores`, com chaves estrangeiras para rodada, cartela, participante e bola; unicidade impede duplicidade de uma cartela na mesma etapa.
- `ApuradorTradicionalPostgreSQL`: executa dentro da mesma transação da bola sorteada, inicializa etapas, consulta cartelas e bolas persistidas, calcula vencedores e fecha cada etapa no primeiro corte vencedor.
- Todos os cartões que completam a etapa no mesmo corte são gravados como ganhadores; não há desempate artificial por ordem de consulta.
- Evento `ETAPA_PREMIACAO_CONCLUIDA` e mensagem Outbox são gravados na mesma transação. O timestamp de Outbox é ordenado após o evento da bola, preservando a ordem de publicação.
- Dados pessoais de `usuario_sub` permanecem no banco e não são enviados no payload SignalR; o evento público contém os identificadores das cartelas vencedoras.
- `RepositorioApuracaoPostgreSQL` e `GET /api/v1/rodadas/{rodadaId}/premiacoes`: consulta autenticada por jogador participante, com nome público e todas as etapas/ganhadores.

### Resultado CI da apuração transacional

- Run **50539243561** (run 129), commit testado `91ad136a502df88379af194f183ba77c01b224d8`: **SUCCESS**.
- Build da persistência, API e testes: sucesso.
- Migrations 001–007 no PostgreSQL 18 efêmero: sucesso.
- Integração PostgreSQL: **19/19 aprovados**.
- Domínio: **25/25 aprovados**.
- Total: **44/44 aprovados**.

O teste de integração comprovou dois jogadores com cartelas equivalentes vencendo a etapa UMA_LINHA no mesmo quinto sorteio; ambos foram gravados, a etapa foi encerrada na sequência 5 e a mensagem da etapa ficou ordenada após a mensagem da bola. A repetição da mesma chave idempotente não duplicou o resultado.

Falhas preservadas: run 121 detectou constraint composta não idempotente; runs 122–128 identificaram a correção incompleta do bloco DO na migration 007 (erro SQL perto de `$`). O bloco foi substituído por índice único `IF NOT EXISTS`; run 129 confirmou o funcionamento.

Pendências: validar sequência das três etapas em integração (uma linha, duas linhas e cartela cheia), endpoint de consulta das premiações no CI do commit final, tela de painel público, regras de encerramento/pausa, e testes HTTP 401/403. **PRODUCTION: HOLD.**


### Consulta de resultados e nomes públicos — CI

- Run **50539322595** (run 133), commit testado `5d3ea96231554de61bd3d6cd0ae48d0545e8d0e7`: **SUCCESS**.
- Integração PostgreSQL: **19/19 aprovados**; domínio: **25/25 aprovados**; total **44/44**.
- Build da persistência, API e testes: sucesso.
- A consulta de etapas/ganhadores retornou os dois cartões vencedores com seus nomes públicos, sem expor o claim `sub`; a consulta é restrita a jogador participante ativo.

A sequência completa das três etapas tradicionais (uma linha, duas linhas e cartela cheia) foi adicionada como teste de integração subsequente e aguarda nova execução CI.


### Validação das três etapas em sequência — CI

- Run **50539395342** (run 134), commit testado `d7154b28f49cb7be7d401baeb9bb5f21e7a8ebe6`: **SUCCESS**.
- Integração PostgreSQL: **20/20 aprovados**.
- Domínio: **25/25 aprovados**.
- Total: **45/45 aprovados**.

O teste executou as 15 bolas de uma única cartela em ordem por linha e confirmou encerramento de UMA_LINHA na sequência 5, DUAS_LINHAS na sequência 10 e CARTELA_CHEIA na sequência 15, com um ganhador persistido em cada etapa.


### Revogação de participante aplicada à consulta e à apuração — CI

- Run **50539545800** (run 143), commit testado `af8d4c4fa45290e54500be57e9efe8583b0fd726`: **SUCCESS**.
- Integração PostgreSQL: **21/21 aprovados**.
- Domínio: **25/25 aprovados**.
- Total: **46/46 aprovados**.

O teste adicional distribuiu cartelas a dois participantes, revogou um deles antes da abertura e confirmou que o participante revogado não consulta mais a cartela e não entra na apuração; o participante ativo permaneceu elegível. A consulta de cartelas e o apurador agora filtram a associação ativa no PostgreSQL; o endpoint de cartelas também verifica participação ativa antes de responder.


### Unicidade da ordem de cartela e tratamento de conflito — CI

- Run **50539680931** (run 146), commit testado `2396d2e4...`: **SUCCESS**.
- Integração PostgreSQL: **22/22 aprovados**.
- Domínio: **25/25 aprovados**.
- Total: **47/47 aprovados**.

O teste confirma que duas cartelas do mesmo jogador não podem compartilhar a mesma ordem na rodada; a segunda inserção é rejeitada pela constraint e a primeira permanece íntegra. A API converte violação de unicidade em HTTP 409, sem retornar erro interno 500.


## 22. Painel web React/PWA — primeira versão

Foi criado o aplicativo em apps/web com React 19, TypeScript, Vite, OIDC SPA/PKCE e cliente SignalR. A interface está em português do Brasil, com layout responsivo, autenticação, perfil básico, abertura por identificador de rodada, matriz 3x9 e visão 3x5, bolas sorteadas, marcações do servidor e etapas/ganhadores tradicionais. O hook SignalR usa reconexão automática e chama o endpoint REST de replay por cursor após eventos/reconexão. O PWA armazena somente o shell estático; APIs e Hub não são armazenados offline.

Documentação: apps/web/README.md. Modelo de ambiente público: apps/web/.env.example. Nenhum segredo de cliente foi adicionado.

### CI web

- Workflow Web React e PWA, run **50540035495** (run 1), commit `febf38b964e643326aaa9c6a85c20a5426d987b9`: **SUCCESS**.
- Testes Vitest: **3/3 aprovados**.
- Build TypeScript/Vite: sucesso (62 módulos transformados).

### Limites e pendências

- Ainda não há catálogo de salas/rodadas; o jogador informa o identificador.
- OIDC real, CORS/hosting final, API e SignalR não foram homologados em tenant/ambiente real.
- Painéis de administrador, operador e exibição pública sem autenticação ainda não existem.
- O painel atual consulta premiações por atualização periódica; pode evoluir para atualização dirigida por eventos.
- A recuperação SignalR tem reconexão automática após conexão inicial, mas a falha na primeira tentativa ainda exige nova tentativa do usuário/recarga.
- Sem lockfile npm versionado; o CI usa npm install. Criar package-lock e fixar dependências antes de homologação.
- Acessibilidade automatizada, testes E2E de navegador, responsividade real em dispositivos e instalação PWA ainda pendentes.

**Estado:** painel web inicial compilado e testado em CI; integração real e demais perfis ainda pendentes. **PRODUCTION: HOLD.**


## 23. Salas e associação de rodadas

Migration 008 adiciona salas públicas/privadas, estado ATIVA/INATIVA, código de acesso, capacidade configurada e vínculo opcional de rodada. A nulabilidade de sala em rodadas preserva compatibilidade com testes e registros internos já existentes; novas rodadas da API são criadas vinculadas a uma sala ativa.

Componentes:
- `RepositorioSalasPostgreSQL`: criação com código aleatório, validação de nome/descrição/tipo/capacidade e listagem conforme visibilidade.
- `RepositorioRodadaPostgreSQL.CriarNaSalaAsync`: bloqueia a sala e só cria rodada quando ela está ativa.
- Rotas `POST /api/v1/salas`, `GET /api/v1/salas`, `GET /api/v1/salas/{salaId}/rodadas` e `POST /api/v1/salas/{salaId}/rodadas`.
- Jogadores listam somente salas públicas ativas; administrador/operador também visualizam salas privadas e inativas.
- O endpoint de transição de rodada e o endpoint de sorteio protegido por Operador também foram adicionados em seguida, com CI em validação.

### Resultado CI das salas — run 155

- Run **50540409714** (run 155), commit testado `8def8bb71d507b5a701a535ac5ed95001d9edec7`: **SUCCESS**.
- Integração PostgreSQL: **23/23 aprovados**.
- Domínio: **25/25 aprovados**.
- Total: **48/48 aprovados**.

O teste confirmou visibilidade pública/privada, listagem de rodadas por sala e criação de rodada vinculada a sala ativa.

### Pendências de salas

- Capacidade configurada ainda não é aplicada atomicamente na associação de participantes.
- Entrada voluntária do jogador em sala pública ainda não foi implementada; a associação continua sendo feita por operador.
- Atualização/inativação de sala e bloqueio de novas rodadas após inativação ainda pendentes.
- Painel web ainda recebe o identificador da rodada manualmente e não consome catálogo de salas.


## 24. Capacidade, estado de sala e ciclo operacional da rodada

Complementos implementados:
- Associação de participantes bloqueia a rodada e verifica a sala dentro da mesma transação; conta participantes ativos e rejeita excedente à capacidade configurada.
- Sala só pode ser inativada quando todas as rodadas vinculadas estiverem CONCLUIDA ou CANCELADA; a operação bloqueia a linha da sala.
- Nova rodada não pode ser criada em sala inativa.
- `PUT /api/v1/salas/{salaId}/estado` ativa/inativa com política transacional.
- `POST /api/v1/rodadas/{rodadaId}/transicoes` expõe máquina de estados protegida para operador.
- `POST /api/v1/rodadas/{rodadaId}/sorteio/proxima` solicita bola por CSPRNG; a bola, trilha, apuração e Outbox são persistidas antes da resposta. A chave de idempotência é exigida pelo corpo da requisição.

### Evidências de CI

- Run **50540500571** (run 159): **SUCCESS**, 23 testes PostgreSQL + 25 domínio = **48/48**; validou compilação e ciclo de transição/sorteio.
- Run **50540672959** (run 168), commit `75ca18af...`: **SUCCESS**, 26 testes PostgreSQL + 25 domínio = **51/51**.
- Run 165 falhou porque o teste tentou cancelar uma rodada diretamente de RASCUNHO, transição proibida pela máquina de estados. O teste foi corrigido para passar por PRONTA antes de CANCELADA; run 166 e seguintes confirmaram a regra.

O teste de capacidade usa sala com limite 1 e confirma que a segunda associação é rejeitada. Os testes de inativação confirmam bloqueio enquanto existe rodada não terminal e permitem inativação após cancelamento autorizado.

### Pendências remanescentes

- Não há entrada voluntária do jogador em sala pública; a associação ainda é feita por operador.
- A interface do operador foi iniciada, mas não foi homologada com OIDC real nem testada em navegador E2E.
- Regras de capacidade ainda precisam de teste de concorrência específico com várias associações simultâneas, além do bloqueio transacional já implementado.
- O fluxo de encerramento automático após cartela cheia ainda não está implementado; o operador deve executar a transição final conforme política configurada.


## 25. Painéis web de jogador e operador

O painel React foi ampliado:
- Jogador consulta salas públicas e rodadas, abre a rodada, acompanha bolas, cartelas 3x9/3x5 e ganhadores.
- Administrador/operador recebe painel de operação para criar salas públicas/privadas, criar rodadas, listar rodadas, ativar/inativar salas, associar jogador pelo claim `sub`, executar transições e solicitar sorteio.
- O comando de sorteio mantém a mesma chave de idempotência em caso de falha de rede; só gera nova chave após sucesso.
- Os controles do operador são exibidos conforme os papéis retornados pela API de identidade.
- A associação do jogador continua sendo executada por operador; o catálogo público informa essa dependência.

### CI do painel completo

- Run **50540844661** (run 20), commit `f68a5eb3...`: **SUCCESS**.
- Vitest: **3/3 aprovados**.
- Build TypeScript/Vite: sucesso, **64 módulos transformados**.

O build cobre painel de jogador, painel de operador, cliente REST, OIDC/PKCE, SignalR/replay e manifesto PWA. Não substitui teste E2E com navegador, provedor OIDC real ou API implantada.

Pendências: testes de navegador/fluxos de operador, acessibilidade, instalação PWA em dispositivos reais, associação voluntária em sala pública, moderação de nome público e homologação de CORS/hosting.


## 26. Entrada voluntária, capacidade global e distribuição no painel

- Jogador pode entrar voluntariamente em rodada de sala pública, somente nos estados RASCUNHO/PRONTA.
- Salas privadas continuam exigindo associação pelo operador.
- A associação pública valida tipo/estado da sala, estado da rodada e capacidade sob bloqueios transacionais.
- A capacidade é contada por sala entre todas as rodadas não terminais, com usuários distintos; participantes de rodadas concluídas/canceladas deixam de ocupar capacidade.
- O painel do jogador apresenta “Participar” antes da abertura e “Acessar” após a rodada iniciar.
- O painel do operador permite associar jogador e distribuir cartelas geradas pelo servidor, com ordem por jogador/rodada.
- A chave de idempotência do sorteio é mantida em caso de falha de rede, evitando uma segunda bola ao repetir o mesmo comando.

### CI final desta sequência

- Run **50541100179** (run 177), commit `30f6170e...`: **SUCCESS** — 27 PostgreSQL + 25 domínio = **52/52**.
- Run **50541134333** (run 24), commit `ff47cba8...`: **SUCCESS** — 3/3 testes web e build TypeScript/Vite, 64 módulos.

A entrada voluntária foi testada em sala pública antes da abertura, rejeitada em sala privada e bloqueada após a rodada abrir. A capacidade global foi validada entre rodadas da mesma sala; a capacidade é liberada quando a rodada fica CONCLUIDA/CANCELADA.

## 27. Estado Neon confirmado

Consulta somente leitura em 19/12/2026 confirmou o projeto `red-violet-87288642`, branch `br-fragrant-bird-b6uvmxao`, PostgreSQL 18, banco `nea_loto_bingo`, estado READY, estrutura pública vazia e zero bytes escritos. Migrations 001–008 e papéis de aplicação permanecem não aplicados/não criados. O plano está em `PLANO-HOMOLOGACAO-NEON.md`. A aplicação de migrations no Neon aguarda autorização operacional específica; o CI segue usando PostgreSQL efêmero.


## 28. Marcação manual auditável

Migration 009 cria solicitacoes_marcacao_manual com resultado, motivo, bola/sequência quando aceita, chave idempotente e vínculos com cartela e participante. O endpoint POST /api/v1/rodadas/{rodadaId}/cartelas/{cartelaId}/marcacoes valida a propriedade da cartela, participação ativa, presença do número na cartela e existência da bola persistida. Solicitações inválidas são registradas como REJEITADA; solicitações válidas são ACEITA. A marcação visual continua derivada das bolas sorteadas e nunca é alterada diretamente pelo cliente.

O painel do jogador permite solicitar validação manual de um número; em caso de aceite, consulta novamente as marcações calculadas pelo servidor. A chave de idempotência é preservada durante uma falha de rede.

Pendências: homologar endpoint HTTP com OIDC real, aplicar migration 009 em ambiente Neon de homologação após autorização, limitar taxa de solicitações e expor relatório de tentativas rejeitadas no painel de auditoria.


### CI do painel com marcação manual — run 27

- Run **50541455121** (run 27), commit `8711f003...`: **SUCCESS**.
- Vitest: **3/3 aprovados**.
- Build TypeScript/Vite: sucesso.

A interface passou a oferecer solicitação manual em cada número não marcado; a resposta do servidor determina aceite/rejeição e, quando aceita, a cartela é consultada novamente. A interface não grava marcação local como resultado oficial.

### CI do servidor com marcação manual — run 183

- Run **50541391156** (run 183), commit `cb140240...`: **SUCCESS**.
- Integração PostgreSQL: **28/28 aprovados**.
- Domínio: **25/25 aprovados**.
- Total: **53/53 aprovados**.

O teste cobriu aceite de número pertencente à cartela e já sorteado, rejeição de número ainda não sorteado, rejeição de número fora da cartela e repetição idempotente. A verificação adicional de propriedade da cartela foi incluída em execução subsequente e aguarda conclusão.


### Revalidação final da marcação manual — run 186

- Run **50541497805** (run 186), commit `b231e78c5e7019f2e9adba39ec39923c8f16454b`: **SUCCESS**.
- Integração PostgreSQL: **28/28 aprovados**.
- Domínio: **25/25 aprovados**.
- Total: **53/53 aprovados**.

Inclui a verificação de que outro usuário não consegue solicitar marcação na cartela alheia. O schema 009 foi executado no PostgreSQL descartável do CI com a FK de bola referenciando a chave primária existente.


## 29. Painel público de exibição

- Endpoint anônimo `GET /api/v1/painel-publico/rodadas/{rodadaId}` permite somente rodadas vinculadas a salas PUBLICA.
- A resposta contém nome da sala, estado, bolas e etapas/ganhadores com nomes de exibição; não retorna `usuario_sub`, ator, identificadores internos de usuário ou IDs de cartela.
- A UI pública é acessada por `/?publica={rodadaId}`, não exige OIDC e é somente leitura.
- A tela foi projetada para monitor/TV, com grade 1..90, última bola, progresso e ganhadores.
- Atualização atual por polling a cada 3 segundos; não há grupo SignalR público.

Pendências: teste de integração da rota HTTP anônima, rate limit/antiabuso, teste de tela em TV real, ajuste de legibilidade a distância, e confirmação da política de retenção/visibilidade de resultados públicos.


### CI do painel público e atualização automática das cartelas

- Run **50541816076** (run 192), commit `108ef9c4110e1c6b2ce4547ef0e7de98965e1e53`: **SUCCESS**.
- Integração PostgreSQL: **29/29 aprovados**.
- Domínio: **25/25 aprovados**.
- Total: **54/54 aprovados**.
- O teste verifica que o painel consulta sala pública, apresenta bolas/etapas e não serializa o claim `sub`; rodada de sala privada retorna não encontrada.
- Run **50541910504** (run 36), commit `e24256ee...`: **SUCCESS** — 3/3 testes web e build Vite com 65 módulos.

A atualização do painel do jogador também foi corrigida: após cada novo evento recuperado, o cliente consulta novamente cartelas e premiações, para que as marcações automáticas apareçam sem depender de clique manual. O painel público usa a URL base configurada e atualiza a cada 3 segundos.


## 30. Consulta de auditoria de marcações manuais

- Repositório possui consulta limitada (até 500) de solicitações manuais por rodada, ordenadas da mais recente.
- `GET /api/v1/auditoria/rodadas/{rodadaId}/marcacoes-manuais` exige papel Auditor (ou Administrador, conforme política) e retorna jogador, cartela, número, resultado, motivo, bola e data; não expõe chave de idempotência.
- Painel web restrito a Administrador/Auditor permite consultar os registros por rodada.
- Teste PostgreSQL verifica que o relatório retorna 1 ACEITA e 2 REJEITADAS para os três cenários auditados.

Pendências: exportação CSV/PDF, paginação por cursor, filtros por jogador/período, trilha de auditoria de associação/revogação de participantes e teste HTTP de autorização negativa (Jogador/Operador não podem consultar).


### CI do painel de auditoria — run 42

- Run **50542108228** (run 42), commit `3328add9...`: **SUCCESS**.
- Vitest: **3/3 aprovados**.
- Build TypeScript/Vite: sucesso, **66 módulos transformados**.

### CI do servidor de auditoria — run 198

- Run **50542095636** (run 198), commit `f867dd8a...`: **SUCCESS**.
- Integração PostgreSQL: **29/29 aprovados**.
- Domínio: **25/25 aprovados**.
- Total: **54/54 aprovados**.

A consulta de auditoria está protegida pela política Auditor; o relatório não expõe a chave de idempotência. A autorização HTTP negativa para papéis sem permissão e a exportação/paginação avançada continuam pendentes.

### Revalidação de segregação de papéis no frontend — run 45

- Run **50542269011** (run 45), commit `4fad9c7e...`: **SUCCESS**.
- Vitest: **3/3 aprovados**.
- Build TypeScript/Vite: sucesso, **66 módulos transformados**.

O cliente agora carrega a identidade antes de exibir módulos: Administrador/Operador acessam o painel operacional; Administrador/Auditor acessam auditoria; Jogador/Operador/Administrador acessam o painel de jogador. O catálogo de jogador filtra somente salas públicas ativas. O hook SignalR e as chamadas de cartelas não são iniciados para um perfil somente Auditor.


### Concorrência de capacidade por sala — run 200

- Run **50542375878** (run 200), commit `7230ddb388d39d76a3d85ff90a5774b89ad29fb7`: **SUCCESS**.
- Integração PostgreSQL: **30/30 aprovados**.
- Domínio: **25/25 aprovados**.
- Total: **55/55 aprovados**.

O teste dispara dez associações concorrentes em dez rodadas diferentes da mesma sala com capacidade cinco. Exatamente cinco associações são aceitas e cinco rejeitadas, comprovando o bloqueio da sala e a contagem global entre rodadas não terminais.


## 31. Reivindicação manual de ganhador

Migration 010 cria reivindicacoes_ganhador. O endpoint POST /api/v1/rodadas/{rodadaId}/cartelas/{cartelaId}/reivindicacoes valida que a cartela pertence ao jogador ativo e consulta a tabela oficial ganhadores. A reivindicação só é CONFIRMADA se a apuração automática já registrou aquela cartela naquela etapa. Caso contrário, registra REJEITADA com motivo (etapa não iniciada, etapa ainda aberta ou cartela não validada). A reivindicação não cria, altera nem remove ganhadores.

A chave idempotente é única por rodada/jogador. O servidor serializa as solicitações por bloqueio da rodada e registra o resultado antes de responder.

Pendências: endpoint/painel de auditoria das reivindicações, teste HTTP de autorização e teste concorrente com duas reivindicações iguais.


### Registro de falha — teste de reivindicação manual

- Runs **50542522189** (206), **50542570264** (207), **50542582353** (208) e **50542601876** (209): **FAIL**, mesma falha de compilação no teste novo, não no motor de apuração. O teste acessava Matriz3x9 pela projeção Cartela15 e comparava int com short nullable.
- Correção aplicada: acessar `CartelaDistribuida.Matriz.Matriz3x9` e comparar com `short?`.
- Reexecução CI pendente; não considerar reivindicação manual aprovada até o resultado verde.


### Revalidação da reivindicação manual — run 210

- Run **50542673872** (run 210): **SUCCESS**.
- Integração PostgreSQL: **31/31 aprovados**.
- Domínio: **25/25 aprovados**.
- Total: **56/56 aprovados**.

O teste confirma que uma cartela só pode reivindicar etapa que já esteja registrada como vencedora pelo motor, rejeita etapa ainda aberta, mantém idempotência e impede outro usuário de reivindicar cartela alheia. A falha de compilação dos runs 206–209 foi corrigida e o run 210 ficou verde.

## 32. Encerramento automático após cartela cheia

O repositório de sorteio agora consulta a etapa CARTELA_CHEIA após a apuração da bola. Quando ela é encerrada, na mesma transação grava os eventos RODADA_FINALIZANDO e RODADA_CONCLUIDA, atualiza o estado final e registra a mensagem na Outbox. Não é possível persistir outra bola depois da conclusão.

### CI do encerramento automático — run 212

- Run **50542802772** (run 212): **SUCCESS**.
- Integração PostgreSQL: **32/32 aprovados**.
- Domínio: **25/25 aprovados**.
- Total: **57/57 aprovados**.

O teste distribui uma cartela, sorteia seus 15 números e confirma um ganhador de cartela cheia, eventos de finalização/conclusão, estado CONCLUIDA e rejeição de nova bola.


### Auditoria de reivindicações — CI runs 216 e 55

- Servidor run **50542903647** (run 216): **SUCCESS**, 32 PostgreSQL + 25 domínio = **57/57**.
- Web run **50542965295** (run 55): **SUCCESS**, 3/3 testes e build Vite com 66 módulos.
- A API de auditoria lista reivindicações confirmadas/rejeitadas sem chaves de idempotência.
- O painel Auditor/Administrador consulta solicitações de marcação e reivindicações por rodada.
- A cartela do jogador permite selecionar etapa e solicitar validação; o servidor não cria ganhadores, apenas confirma os já registrados pela apuração automática.


### CI após reconciliação documental e auditoria completa — runs 217 e 56

- Servidor run **50543026596** (run 217): **SUCCESS**, 32 PostgreSQL + 25 domínio = **57/57**.
- Web run **50543036133** (run 56): **SUCCESS**, 3/3 testes e build Vite com 66 módulos.
- A migration 010 e a consulta de auditoria das reivindicações foram compiladas/testadas no PostgreSQL descartável.
- O painel de auditoria mostra solicitações manuais e reivindicações, separadas por categoria.
- O painel do jogador oferece reivindicação por etapa, mas o servidor só confirma ganhadores já persistidos pelo motor.


### Encerramento sem ganhador após 90 bolas — run 219

- Run **50543262080** (run 219): testes executados com **SUCCESS**.
- Integração PostgreSQL: **33/33 aprovados**.
- Domínio: **25/25 aprovados**.
- Total: **58/58 aprovados**.

O teste executa as 90 bolas sem cartelas, confirma estado CONCLUIDA, zero ganhadores e rejeição da tentativa de uma 91ª bola. A mesma rotina registra os eventos de finalização/conclusão e a mensagem Outbox na transação da 90ª bola.

### Painel público após conclusão sem ganhador — run 59

- Run **50543313435** (run 59): **SUCCESS**, 3/3 testes web e build Vite com 66 módulos.
- O painel público agora distingue etapa concluída, rodada cancelada e etapa sem ganhador após o limite de 90 bolas.


## 33. Governança do repositório e estado de integração

- Branch de trabalho: `platform/online-foundation`.
- HEAD acompanha as atualizações desta branch; consultar o SHA diretamente no GitHub para evitar registrar referência documental obsoleta.
- Branch `main` preservada; nenhuma integração foi realizada.
- Nenhuma Pull Request aberta.
- A API do GitHub informa que a branch de trabalho não está protegida (`protected=false`). Configurar regras de proteção/CI obrigatório antes de qualquer integração.
- O CI do servidor run 239 aprovou 33 PostgreSQL + 25 domínio + 7 HTTP = 65/65 testes; o CI web run 60 aprovou 3/3 testes e build com 66 módulos. Run 240 também aprovou 65/65, incluindo teste de idempotência da auditoria de sala.

**PRODUCTION: HOLD.** Não iniciar implantação pública ou promover código para `main` sem homologação integrada, OIDC real, banco Neon preparado, backup/restauração e aceite dos testes pendentes.


### Registro de falha — projeto de testes HTTP

- Run **50543610770** (run 224): **FAIL** na compilação de `NeaLotoBingo.Api.Testes`; o arquivo não importava `Xunit`, portanto `Fact` e `IClassFixture` não eram resolvidos. Os testes PostgreSQL (33/33) e domínio (25/25) passaram antes dessa etapa.
- Correção aplicada: `using Xunit;` adicionado.
- Estado: falha corrigida. A execução posterior run 226 (ID `50543913511`) aprovou os seis testes HTTP; run 227 (ID `50544075269`) repetiu a aprovação.


### Segunda falha — inicialização do host nos testes HTTP

- Run **50543746778** (run 225): testes PostgreSQL 33/33 e domínio 25/25 passaram; os seis testes HTTP falharam durante a inicialização do host com `Failure to infer one or more parameters`.
- Causa: os testes não configuravam `NEA_DATABASE_URL`, então serviços de persistência usados na assinatura dos endpoints não estavam registrados no contêiner de DI.
- Correção aplicada: a fábrica de testes registra `NpgsqlDataSource` e os repositórios necessários com uma connection string fictícia; nenhum teste de autorização abre conexão com o banco.
- Estado: falha corrigida pela configuração de dependências da fábrica de testes; a execução posterior run 226 e a revalidação run 227 passaram.


### Testes HTTP reais da API — run 226

- Run **50543913511** (run 226): **SUCCESS**.
- Integração PostgreSQL: **33/33 aprovados**.
- Domínio: **25/25 aprovados**.
- API HTTP: **6/6 aprovados**.
- Total: **64/64 aprovados**.

Os seis testes HTTP verificam: saúde pública (200), identidade anônima (401), identidade autenticada (200), jogador impedido de criar sala (403), jogador impedido de consultar auditoria (403) e auditor impedido de solicitar marcação de jogador (403). A fábrica registra dependências de persistência com connection string fictícia e não abre conexão ao banco.

### Revalidação do README e da suíte HTTP — run 227

- Run **50544075269** (run 227): **SUCCESS**.
- PostgreSQL: 33/33; domínio: 25/25; API HTTP: 6/6.
- Total: **64/64 testes aprovados**.


## 34. Revisão documental e de consistência — 19/12/2026

- Corrigida a contradição no README web: o painel de auditoria de marcações manuais e reivindicações existe; o painel administrativo completo e relatórios gerenciais ainda não existem.
- Corrigido o comentário XML do publicador SignalR: a entrega atual é direcionada aos usuários ativos associados à rodada, não a grupos SignalR por rodada.
- Atualizado o índice pt-BR para separar a descoberta inicial da implementação posterior.
- Acrescentada à Fase 01 uma atualização com as evidências atuais de implementação e CI; os trechos históricos foram preservados e datados.
- As falhas antigas dos runs 224 e 225 foram marcadas como corrigidas pelos runs 226 e 227.
- Inspeção read-only do Neon em 19/12/2026: projeto `red-violet-87288642`, branch `br-fragrant-bird-b6uvmxao`, banco `nea_loto_bingo`; somente schema `public`, sem tabelas de aplicação, sem escrita observada.
- Revisão de auditoria encontrou alteração de estado de sala sem registrar o operador. Corrigido com migration `011_auditoria_salas.sql`, captura obrigatória do claim `sub` na API e gravação atômica em `eventos_sala`.
- Revisão do código identificou que a aplicação atualiza o painel público por polling de 3 segundos; não há Hub público. O publicador SignalR entrega eventos aos usuários ativos e o replay REST permanece necessário.
- A inspeção da branch confirmou `protected=false`; proteção da branch permanece pendente.

**Limite desta revisão:** não foram aplicadas migrations no Neon, não foi executado teste com tenant OIDC real, nem teste de transporte SignalR em navegador/dispositivo real. Não há certificação de produção.


### Correção de auditoria de salas — migration 011

A revisão identificou que a alteração de estado de sala não registrava a identidade do operador nem o estado anterior/novo. A correção adiciona a tabela `eventos_sala`, com restrições para estados válidos e transição efetiva, e índice por sala/data. A rota exige o claim `sub` e o repositório grava o evento de auditoria na mesma transação da alteração. A falha em impedir a inativação por rodada ativa provoca rollback também do evento, evitando auditoria de operação não realizada.

A migration 011 será exercitada no PostgreSQL efêmero do CI. Ela **não foi aplicada ao Neon**.


### Consulta de auditoria de salas

- Criado `GET /api/v1/auditoria/salas/{salaId}/eventos`, protegido pela política `Auditor` (Administrador também permitido).
- Consulta retorna ator, estado anterior, estado novo e data; limite validado entre 1 e 200; ordenação mais recente primeiro.
- Teste HTTP adicionado para confirmar que Jogador recebe 403.
- Run 239 (`50545345634`) aprovou: PostgreSQL 33/33, domínio 25/25 e API HTTP 7/7 = **65/65**. A migration 011, consulta da auditoria e restrição de acesso foram compiladas/testadas.


- Run 234 (**50545250419**) aprovou 33 testes PostgreSQL + 25 de domínio + 6 HTTP = **64/64**, incluindo migration 011 e teste de rollback da auditoria.


- Run 239 (**50545345634**) confirmou **65/65** testes: 33 PostgreSQL, 25 domínio e 7 HTTP. A consulta de auditoria de sala e a política 403 para Jogador passaram.


- Run 240 (**50545458529**) terminou **SUCCESS**: PostgreSQL 33/33, domínio 25/25 e API HTTP 7/7 = **65/65**. O teste adicional confirmou que repetir a atribuição do mesmo estado da sala não duplica evento de auditoria.


## 12. Continuação — auditoria das cartelas e testes adicionais (19/12/2026)

### Evidência e decisão
- Criado `docs/online/AUDITORIA-GERACAO-E-ESTRUTURA-CARTELAS.md`.
- A auditoria confirma 15 posições e três grupos de cinco no contrato do `ctrlCartela15`.
- A distribuição numérica e o algoritmo específico de geração do legado continuam não recuperados.
- O gerador online 3x9 com projeção 3x5 já existe, usa CSPRNG e valida as regras tradicionais de matriz; sua equivalência ao legado não está certificada.
- Não se deve interpretar o realce visual de quatro/cinco posições como vitória.
- A divergência dos códigos legados 10/11 (Quina/Loto no catálogo VB6; Linha/Bingo na página ASP) permanece sem resolução universal.

### Alterações no código de testes
- Adicionado `apps/servidor/NeaLotoBingo.Dominio.Testes/CartelasTests.cs`.
- Incluída verificação de 1.000 cartelas geradas em uma execução de teste.
- Incluídos cenários para quantidade, posição duplicada, número duplicado, distribuição por linha, faixa de coluna, ordenação vertical e limites do índice de coluna.
- Incluída conferência de que a projeção compacta preserva os mesmos 15 valores da matriz 3x9.
- Nenhuma regra de geração ou premiação foi alterada nesta etapa.

### CI
- Run **241**, ID **50554620927**, commit **5f219a182f31479c1b9efca10de65aad45d17500**.
- Estado observado nesta atualização: **IN_PROGRESS**; inicialização do container e checkout concluídos; configuração do .NET 10 em execução.
- Não declarar os novos testes aprovados até a conclusão do workflow e a inspeção dos resultados.

### Próximos critérios
1. Confirmar resultado do run 241 e corrigir qualquer falha reproduzível.
2. Inspecionar a geração e a transformação 3x5/3x9 em mais profundidade.
3. Ampliar testes de distribuição e casos-limite sem impor frequências artificiais.
4. Homologar o layout com exemplos legados e em dispositivos reais.
5. Manter Neon sem migrations aplicadas e Production em HOLD.


### 12.1 Resultado final dos testes adicionais de cartelas

- Run **241** — ID **50554620927**, commit `5f219a182f31479c1b9efca10de65aad45d17500`: **SUCCESS**.
  - PostgreSQL: 33/33.
  - Domínio: 34/34.
  - API HTTP: 7/7.
  - Total: **74/74**.
- Run **242** — ID **50554714788**, commit `b9cc60574c156404d6d82f5ae67da3f8d3c30188`: **SUCCESS**.
  - PostgreSQL: 33/33.
  - Domínio: 36/36.
  - API HTTP: 7/7.
  - Total: **76/76**.

A run 242 inclui a correção do cenário de faixa de coluna (valor 12, fora da faixa da primeira coluna, mas dentro do universo 1–90) e testes específicos para valores fora do universo (0 e 91). As duas execuções utilizaram PostgreSQL 18 efêmero no GitHub Actions. Nenhuma migration foi aplicada ao Neon.

**Interpretação:** a suíte automatizada aprova os invariantes implementados e os cenários testados. Isso não comprova equivalência do gerador com o legado, uniformidade estatística, validação visual em dispositivos reais, homologação funcional ou produção.

### 12.2 Atualização de interfaces — AUD-02

- Criado `docs/online/AUDITORIA-INTERFACES-RESPONSIVIDADE-ACESSIBILIDADE.md`.
- Atualizado `docs/online/CATALOGO-INTERFACES-E-COMPONENTES-MVP.md` para refletir que as telas já existem, mas a homologação permanece pendente.
- O índice oficial pt-BR foi atualizado para incluir AUD-01 e AUD-02.
- A aplicação possui painéis de jogador, operador, auditor e público; o painel público usa consulta periódica de três segundos, sem Hub público.
- Os testes web existentes cobrem somente três casos da projeção compacta 3x5. Testes de componente, E2E, leitores de tela e dispositivos reais continuam pendentes.


## 13. Continuação — apuração, encerramento e apresentação do resultado

### Correção transacional do encerramento sem ganhador
- Identificada inconsistência: ao atingir 90 bolas sem cartela cheia, a rodada era concluída, mas etapas ainda abertas podiam continuar com estado `ABERTA`.
- Corrigido em `RepositorioSorteioPostgreSQL.cs`: no motivo `LIMITE_90_BOLAS_SEM_GANHADOR`, todas as etapas abertas são encerradas na mesma transação, vinculadas à última bola persistida e à sequência final.
- Teste de regressão ampliado em `RepositorioSorteioPostgreSQLTests.cs`: verifica as três etapas encerradas, bola/seq. 90, instante preenchido, ausência de ganhadores e rejeição da 91ª bola.

### CI da correção
- Run **243** — ID **50554897446** — SUCCESS.
- Run **244** — ID **50554905835** — SUCCESS.
- PostgreSQL 33/33, domínio 36/36 e API HTTP 7/7 = **76/76**.
- A correção foi testada somente no PostgreSQL 18 efêmero do pipeline. Neon permanece sem migrations aplicadas.

### Correção de apresentação
- Criado `apps/web/src/utilitarios/etapa.ts` para classificar etapa concluída, sem ganhador, em andamento ou rodada cancelada.
- Atualizados `App.tsx` e `PainelPublico.tsx` para não exibir “Aguardando ganhador” em etapa encerrada sem vencedor.
- Criados cinco testes unitários em `etapa.test.ts`.
- Workflow Web React/PWA run **64** — ID **50555007460** — estava em execução nesta atualização; aguardar resultado para declarar PASS.

### Pendências remanescentes
1. Confirmar run 64 (testes e build web).
2. Testar a exibição sem ganhador em navegador real e nos dois painéis.
3. Cobrir cancelamento manual e recuperação de rodada interrompida.
4. Homologar padrões de premiação e regra de rateio/benefício simbólico.
5. Manter OIDC real, SignalR em navegador/dispositivo, backups e homologação multiplataforma como bloqueios de produção.


## 14. Continuação — reivindicações, empates e ciclo de vida da rodada

### AUD-04 — Empates e reivindicações
- Revisado o fluxo de reivindicação: a API usa o `sub` do token; a cartela precisa pertencer ao jogador e estar ativa; a participação precisa estar ativa.
- A reivindicação só confirma registro previamente criado pelo motor na tabela `ganhadores`; não cria nem altera ganhadores.
- O endpoint exige a política `Jogador`; a leitura de auditoria exige `Auditor`.
- O teste de empate simultâneo já verifica dois ganhadores na mesma bola.
- Adicionado teste para impedir reivindicação por participante revogado e garantir que nenhuma reivindicação seja gravada.
- Run **245**, ID **50555162344**, commit `d239ed8c3bae66e207fafc267c865a38df205cc4`: integração PostgreSQL e testes de domínio concluídos sem falha observada; compilação/testes HTTP ainda em execução nesta atualização.

### AUD-05 — Ciclo de vida
- Documentados estados e transições permitidas, bloqueio `FOR UPDATE`, trilha append-only e Outbox transacional.
- Distribuição de cartelas bloqueada após a abertura.
- Sorteio e transição da rodada usam bloqueio da mesma linha, serializando operações concorrentes.
- Cancelamento exige confirmação explícita na interface e política `Operador` no servidor.
- Pendente homologar se operador pode cancelar ou se a permissão deve ser exclusiva do administrador.
- Pendente E2E com duas sessões, pausa/retomada, cancelamento concorrente e perda de conexão.


### 14.1 Resultado final da execução 245
- Run **245** — ID **50555162344** — commit `d239ed8c3bae66e207fafc267c865a38df205cc4`: **SUCCESS**.
- PostgreSQL **34/34**, domínio **36/36**, API HTTP **7/7** — total **77/77**.
- O novo teste confirma que participante revogado não pode reivindicar prêmio e não gera registro de auditoria.
- PostgreSQL 18 foi efêmero no CI. Nenhum banco Neon ou legado foi alterado.


## 15. Continuação — segurança, OIDC e privilégios Neon

- Criado `AUDITORIA-SEGURANCA-OIDC-E-PRIVILEGIOS-NEON.md`.
- Revisadas as políticas atuais: Administrador, Operador, Jogador e Auditor.
- Confirmado que o endpoint de reivindicação deriva o jogador do claim `sub`, verifica propriedade/participação ativa e só confirma ganhador previamente persistido.
- Confirmado que a consulta de auditoria exige política Auditor e as rotas de sorteio/transição exigem Operador.
- O projeto Neon dedicado permanece vazio; apenas `nea_loto_owner` existe. `nea_loto_migrator`, `nea_loto_runtime` e `nea_loto_audit_reader` ainda não foram criados.
- Nenhuma migration foi aplicada ao Neon; CI usa PostgreSQL 18 efêmero.
- Corrigido o plano de homologação para incluir a migration 011 de auditoria de salas.

### Bloqueios críticos
1. Criar papéis separados e grants mínimas no Neon dedicado.
2. Testar runtime sem DDL e leitor de auditoria sem escrita.
3. Homologar tenant OIDC real e claims de papéis.
4. Testar 401/403, Hub, revogação e recuperação.
5. Definir MFA de administradores, retenção, backup independente e restauração.


## 16. Continuação — integridade da marcação manual

- Auditoria identificou que a FK de `solicitacoes_marcacao_manual.bola_id` verificava a bola por ID, mas não impunha que ela pertencesse à mesma rodada.
- Criada migration aditiva `012_integridade_marcacao_manual.sql`, substituindo a FK simples por chave composta `(rodada_id, bola_id)` para `bolas_sorteadas(rodada_id, id)`.
- Criado teste de integração `MarcacaoManualRejeitaReferenciaDeBolaDeOutraRodada`, que deve receber SQLSTATE 23503 ao tentar gravar uma bola de rodada diferente.
- Atualizado índice pt-BR e plano de homologação Neon para incluir a migration 012.
- **Concluído no CI:** migration 012 e teste cruzado aprovados no run 248. A aplicação no Neon continua pendente, aguardando papéis separados, grants mínimos, backup/restauração e homologação.


### 16.1 Causa raiz da primeira falha da migration 012
- Runs **246** e **247** falharam com PostgreSQL SQLSTATE **42710**: a constraint `fk_marcacao_manual_bola_rodada` já existia quando o runner reaplicou a migration.
- Causa: a migration removia a FK antiga, mas não removia a nova FK composta antes de recriá-la.
- Correção aplicada: migration 012 agora remove as duas constraints possíveis antes de criar a FK composta.
- Run **248**, ID **50555526123**, commit `399f3004067a7ad3eaa0e5097f8e34726adb26d3`: **QUEUED**. A migration continua bloqueada para Neon até o resultado verde.


### 16.2 Resultado final da migration 012
- Run **248** — ID **50555526123** — commit `399f3004067a7ad3eaa0e5097f8e34726adb26d3`: **SUCCESS**.
- PostgreSQL **35/35**, domínio **36/36**, API HTTP **7/7** — total **78/78**.
- O teste cruzado confirmou rejeição da bola de outra rodada pela FK composta (SQLSTATE 23503).
- A migration passou por reaplicação no runner sem colisão após remover também a constraint composta anterior.
- A aprovação vale para PostgreSQL 18 efêmero do CI. **Aplicação no Neon permanece PENDENTE**, aguardando criação dos papéis separados, grants, backup/restore e homologação.


## 17. Continuação — integridade estrutural do PostgreSQL (AUD-08)

### 17.1 Migration 013 — rodada, idempotência e cartelas
- Identificada FK incompleta em `chaves_idempotencia`: o banco não exigia que o evento de bola pertencesse à mesma rodada indicada pela chave.
- Identificada falha no gatilho diferido: ao mover uma posição entre cartelas, a cartela de origem não era revalidada.
- Criada migration aditiva `013_integridade_rodada_idempotencia_cartela.sql`.
- Adicionada FK composta `(rodada_id, evento_id)` para `bolas_sorteadas(rodada_id, id)`.
- Função de validação e gatilhos recriados para verificar origem e destino de atualizações e remoções.
- Pré-validação impede prosseguir se houver chave de idempotência cruzada; nenhum registro é apagado ou corrigido automaticamente.
- Testes: `ChaveDeIdempotenciaNaoPodeApontarParaBolaDeOutraRodada` e `MovimentacaoDePosicaoNaoPodeDeixarCartelaDeOrigemIncompleta`.

### 17.2 Migration 014 — propriedade da cartela e estados
- Identificada ausência de garantia estrutural de que o jogador gravado em uma marcação, reivindicação ou ganhador fosse o proprietário da cartela.
- Criada migration aditiva `014_integridade_proprietario_cartela.sql`, com índice único composto e FKs compostas em `solicitacoes_marcacao_manual`, `reivindicacoes_ganhador` e `ganhadores`.
- Adicionados CHECKs para os estados anterior/novo em `eventos_rodada` e para a relação código/ordem das etapas de premiação.
- Pré-validação aborta se encontrar associação de jogador diferente do proprietário, preservando os dados para correção auditada.
- Teste `MarcacaoEReivindicacaoNaoPodemUsarCartelaDeOutroJogador` aprovado; teste complementar da tabela `ganhadores` foi adicionado e aguarda o CI 255.

### 17.3 Resultados e correção de falha de teste
- Run 249 — ID `50557142934`: SUCCESS; 78/78 testes.
- Run 250 — ID `50557166198`: SUCCESS; 80/80 testes, incluindo as duas regressões da migration 013.
- Run 251 — ID `50557175958`: FAILURE por chamada redundante a `RollbackAsync` após o PostgreSQL já ter encerrado a transação ao rejeitar o COMMIT por constraint diferida.
- Causa registrada e teste corrigido: a falha de constraint no COMMIT já reverte a transação; a chamada adicional foi removida.
- Run 254 — ID `50557299146`, commit `f36ee247b51a7d98a1de6f38d5c56127162d23df`: SUCCESS.
- Run 254: persistência 38/38, domínio 36/36, API 7/7 — **81/81**; zero avisos e zero erros de compilação.
- Run 255 — ID `50557438188`, commit `bcb9ab59f10bf5f1fe3999a72bc377c6ab43d077`: SUCCESS; teste complementar confirmou rejeição de ganhador cuja cartela pertence a outro jogador. Suíte 81/81.

### 17.4 Pendências que permanecem
1. Confirmar o resultado do CI 255.
2. Continuar revisão de constraints, índices, unicidade e relações entre bolas, eventos e etapas.
3. Executar análise de consultas e índices com `EXPLAIN (ANALYZE, BUFFERS)` em banco descartável.
4. Criar e testar papéis PostgreSQL separados: migrator, runtime e leitor de auditoria.
5. Validar runtime sem DDL e auditor sem escrita.
6. Preparar backup independente e teste real de restauração.
7. Somente após revisão, backup e autorização, planejar homologação das migrations no Neon dedicado.

**Nenhuma migration 013 ou 014 foi aplicada ao Neon. Banco legado e dbBingo preservados. Produção permanece BLOQUEADA.**


### 17.5 Migration 015 — integridade do número e sequência da bola
- Identificada lacuna residual: a FK de rodada e bola não garantia que número e sequência gravados na marcação manual, no ganhador ou no fechamento da etapa fossem os mesmos da bola persistida.
- Criada migration aditiva `015_integridade_bola_sequencia_resultado.sql`.
- Adicionadas FKs compostas para marcações aceitas (rodada, bola, número e sequência), ganhadores (rodada, bola e sequência) e etapas encerradas (rodada, bola e sequência).
- A pré-validação bloqueia dados divergentes; não corrige nem exclui registros.
- Teste `RegistrosDeApuracaoExigemNumeroESequenciaExatosDaBola` verifica rejeição de número e sequência divergentes em marcação, etapa e ganhador.
- CI 256, ID `50557534142`, e CI 257, ID `50557551111`, concluídos com SUCCESS. CI 258, ID `50557563111`, commit `3f619e955ac42df1f5d0d95bcc22c433facd94c1`, também SUCCESS; migration 015 aprovada no PostgreSQL efêmero.

**Importante:** migrations 013, 014 e 015 permanecem sem aplicação no Neon. Banco legado preservado. Produção BLOQUEADA.


### 17.6 Resultado final da migration 015
- Run 256 — ID `50557534142`: SUCCESS.
- Run 257 — ID `50557551111`: SUCCESS.
- Run 258 — ID `50557563111`, commit `3f619e955ac42df1f5d0d95bcc22c433facd94c1`: SUCCESS.
- Persistência 39/39, domínio 36/36, API 7/7 — **82/82 testes**.
- Compilações sem avisos e sem erros.
- Teste confirmou rejeição de número divergente na marcação aceita e de sequência divergente em etapa encerrada e ganhador.
- AUD-08 (migrations 013–015) concluída quanto às correções implementadas e testes automatizados. Revisões adicionais de índices/consultas e privilégios continuam pendentes.
- Nenhuma migration 013–015 aplicada ao Neon. Produção permanece BLOQUEADA.


## 18. Continuação — imutabilidade das trilhas auditáveis (AUD-09)

### 18.1 Migration 016
- Criada `016_imutabilidade_registros_auditaveis.sql`.
- Gatilhos bloqueiam UPDATE, DELETE e TRUNCATE em bolas sorteadas, chaves de idempotência, eventos de rodada, eventos de sala, ganhadores, solicitações de marcação manual, reivindicações e números de cartela.
- SQLSTATE de bloqueio: 55000.
- Etapas de premiação não podem ser excluídas; sua única transição de atualização permitida é ABERTA para ENCERRADA. Etapa encerrada não pode ser reaberta ou alterada.
- A migração não altera registros existentes.

### 18.2 Falhas e correções de testes
- Runs 259–261 falharam porque um teste anterior da AUD-08 tentava excluir uma posição de cartela para simular movimentação. A nova regra bloqueou corretamente a exclusão.
- A expectativa do teste foi atualizada: agora tenta movimentar diretamente uma posição e confirma SQLSTATE 55000, verificando que ambas as cartelas continuam com 15 posições.
- A migration foi revisada e a execução final passou.

### 18.3 Resultado final
- Run 262 — ID `50557915456`, commit `d4dfb2faaa3e415121aae7c84385b250b37d065f`: **SUCCESS**.
- Persistência PostgreSQL 41/41, domínio 36/36, API HTTP 7/7 — **84/84 testes**.
- Zero avisos e zero erros de compilação.
- Criado documento `AUDITORIA-IMUTABILIDADE-TRILHAS-AUDITAVEIS.md` e atualizado índice oficial pt-BR.

### 18.4 Próximas atividades
1. Revisar política de mutabilidade de metadados de cartelas, participantes, rodadas e salas.
2. Concluir modelo de papéis PostgreSQL e grants mínimos.
3. Provar runtime sem DDL/alteração de trilhas e auditor somente leitura.
4. Preparar backup independente e teste de restauração.
5. Homologar OIDC real, SignalR, E2E e navegadores/dispositivos.

**Migration 016 não aplicada ao Neon. Bancos legados preservados. Produção BLOQUEADA.**


## 19. Continuação — papéis e privilégios mínimos do PostgreSQL (AUD-10)

### 19.1 Modelo de papéis
- `nea_loto_owner`: propriedade administrativa; nunca usado pela aplicação.
- `nea_loto_migrator`: LOGIN, NOINHERIT; só assume owner explicitamente durante migrations.
- `nea_loto_runtime`: LOGIN, NOINHERIT; SELECT/INSERT e UPDATE limitado a tabelas operacionais; sem DELETE, TRUNCATE ou DDL.
- `nea_loto_audit_reader`: LOGIN, NOINHERIT; somente SELECT.
- Script `apps/servidor/NeaLotoBingo.Persistencia.PostgreSQL/Seguranca/01_papeis_e_grants_neon.sql`.
- O script não define senhas e não foi aplicado ao Neon.

### 19.2 Teste e correção
- Teste `PapeisDoBancoAplicamPrivilegiosMinimos`: runtime lê, mas não cria tabela nem apaga; auditor lê, mas não insere; migrator não cria sem assumir owner; após `SET ROLE nea_loto_owner`, o migrator cria e remove objeto de teste.
- Run 266 — ID `50558194658`: FAILURE por delimitador DO incorreto no script SQL (o bloco tinha `DO $` em vez de `DO $$`).
- Causa: substituição textual interpretou `$$` como marcador especial.
- Correção: restaurados delimitadores `DO $$ ... $$;`.
- Run 267 — ID `50558327710`, commit `c18cc6e1aa7d656da5e98b878711f445361b7b47`: SUCCESS; 85/85 testes.
- Endurecimento posterior: CONNECT/TEMPORARY de PUBLIC revogados; acesso ao schema e EXECUTE de funções revogados de PUBLIC; grants explícitas aos papéis.
- Run 274 falhou por delimitador DO inválido após substituição textual; corrigido.
- Run 276 falhou por escopo de variável no teste ACL; corrigido.
- Run 277 — ID `50559074405`, commit `8ebe074b192b48bbf95197a60b2fb16c067f20a8`: SUCCESS.
- Persistência 43/43, domínio 36/36, API 7/7 — **86/86 testes**.
- O teste verifica ACLs de PUBLIC, runtime com SELECT/INSERT/UPDATE operacional permitido e negação de DDL/DELETE/alteração de bola, audit reader sem escrita e migrator somente após SET ROLE owner.
- Zero avisos e zero erros de compilação.

### 19.3 Pendências para Neon
1. Revisar a capacidade real do papel `nea_loto_owner` de assumir ownership do schema e conceder associação ao migrator no provedor.
2. Criar credenciais no console/cofre, nunca no Git.
3. Aplicar o script somente após aprovação explícita e backup verificado.
4. Testar connection strings reais de runtime e audit reader.
5. Rodar E2E integral da API com runtime e consultas de auditoria com audit reader.
6. Confirmar privilégios de funções, extensões e limites específicos do Neon.

**Nenhum papel ou grant foi criado no Neon. Bancos legados preservados. Produção BLOQUEADA.**


## 20. Continuação — índices e consultas PostgreSQL (AUD-11)

### 20.1 Revisão estática
- Revisadas migrations 001–017 e consultas dos repositórios de sorteio, Outbox, cartelas, apuração, marcação manual, reivindicações, eventos e salas.
- Confirmada cobertura de bolas por rodada/sequência e rodada/número; Outbox pendente/reservas; participantes ativos; cartelas por rodada/jogador; apuração; eventos de sala.
- Identificado índice redundante `ix_eventos_rodada_historico`, duplicando a B-tree criada pela constraint UNIQUE `(rodada_id, sequencia)`.
- Identificadas listagens de auditoria por rodada com ordenação cronológica que não eram atendidas diretamente pelos índices compostos existentes.
- Identificado índice de eventos de sala sem a coluna de desempate `id`.

### 20.2 Migration 017
- Criada `017_indices_consultas_auditoria.sql`.
- Removido índice redundante de eventos de rodada, preservando a constraint UNIQUE.
- Criados `ix_marcacao_manual_rodada_data` e `ix_reivindicacoes_rodada_data`.
- Substituído `ix_eventos_sala_sala_data` por `ix_eventos_sala_sala_data_id`.
- Criado teste `IndicesDeAuditoriaCobremListagensPorRodadaEOrdemCronologica`, validando o catálogo `pg_indexes`.

### 20.3 Resultado
- Run 270 — ID `50558602417`, commit `5287b1812d66c6cdbde4463247a0be10aaf7cdcc`: **SUCCESS**.
- Persistência 43/43, domínio 36/36, API 7/7 — **86/86 testes**.
- Zero avisos e zero erros de compilação.
- Documento `AUDITORIA-INDICES-E-CONSULTAS-POSTGRESQL.md` e índice oficial atualizados.

### 20.4 Pendências
1. Criar massa sintética representativa e executar `EXPLAIN (ANALYZE, BUFFERS)`.
2. Medir custo de escrita, armazenamento, estimativas e latência.
3. Validar runtime e leitor de auditoria com connection strings reais no ambiente de homologação.
4. Aplicar migrations somente após backup independente, revisão e autorização.

**Migration 017 não aplicada ao Neon. Bancos legados preservados. Produção BLOQUEADA.**


## 21. Continuação — desempenho PostgreSQL (AUD-12)

### 21.1 Ensaio de alta cardinalidade
- Implementado teste `HistoricoDeRodadaComAltaCardinalidadeUsaIndiceOrdenado`.
- Massa sintética de 50.000 eventos em uma rodada isolada no PostgreSQL efêmero.
- Execução de `ANALYZE eventos_rodada`.
- Consulta de histórico com `ORDER BY sequencia DESC LIMIT 50`.
- Execução de `EXPLAIN (ANALYZE, BUFFERS, COSTS, FORMAT TEXT)`.
- Asserções verificam `Index Scan`, índice `uq_eventos_rodada_sequencia` e estatísticas de buffers.
- Não foi imposto limite rígido de milissegundos para evitar falso negativo por variação do executor.

### 21.2 Evidência CI
- Run `50560539917`, commit `cd7c9327e45df665f7520941375d912a5c9ee31e`: **SUCCESS**.
- Persistência PostgreSQL 44/44; domínio 36/36; API HTTP 7/7.
- Total: **87/87 testes aprovados**.
- Compilações sem avisos ou erros.
- O teste comprova o caminho indexado; o resumo do workflow não expõe a saída integral do EXPLAIN, portanto latência e buffers numéricos não são declarados.

### 21.3 Pendências
1. Montar massa sintética relacional válida para marcações manuais, reivindicações, cartelas e participantes.
2. Medir consultas da Outbox e apuração com concorrência.
3. Repetir volumes de 10 mil, 50 mil e 250 mil eventos.
4. Coletar planos e métricas completas, sem inferir capacidade produtiva a partir deste único ensaio.
5. Executar teste de recuperação de backup antes da homologação.

**Nenhum dado persistente real foi criado ou alterado. O ensaio ocorreu exclusivamente no PostgreSQL descartável do CI. Neon e bases legadas permanecem intocados. Produção BLOQUEADA.**


## 22. Continuação — concorrência da Outbox (AUD-13)

### 22.1 Ensaio implementado
- Teste `OutboxReservaMilMensagensEmDezPublicadoresSemDuplicidade`.
- 1.000 mensagens sintéticas e dez publicadores concorrentes.
- Cada publicador reserva um lote de 100.
- Verificação de 1.000 IDs distintos e 1.000 mensagens efetivamente reservadas.

### 22.2 Primeira execução e correção
- Run `50560774139`: falhou; 44 testes passaram e 1 falhou.
- Resultado esperado: 1.000 mensagens sintéticas reservadas; observado: 970.
- Causa: 30 mensagens pendentes de testes anteriores eram mais antigas e foram selecionadas primeiro pela consulta global da Outbox.
- Não foi identificado defeito em `SKIP LOCKED`; a falha era isolamento inadequado da massa sintética.
- Correção: data de criação sintética fixada em 2000-01-01, mantendo o relógio de reserva atual. Nenhuma mensagem anterior é apagada ou atualizada.
- Commit corretivo: `9d72cc1a5638ff2d27de6f484eed5afc2a1dd3ff`.
- Run `50560901809` — commit `9d72cc1a5638ff2d27de6f484eed5afc2a1dd3ff`: **SUCCESS**.
- Persistência 45/45; domínio 36/36; API 7/7 — **88/88 testes aprovados**.
- As 1.000 mensagens foram reservadas em dez lotes de 100, sem duplicidade.
- Compilações sem avisos ou erros.

**A falha foi registrada e corrigida antes de avançar. Nenhum dado real foi alterado.**


## 23. Continuação — backup e restauração PostgreSQL (AUD-14)

Foi acrescentado ao workflow .github/workflows/servidor-dotnet.yml o job independente backup-restauracao-postgresql. Ele cria dois registros sintéticos no PostgreSQL 18 efêmero, gera backup customizado com pg_dump -Fc, calcula SHA-256, restaura em outro banco descartável e confere a quantidade e o conteúdo dos registros.

**Resultado real:** run 50561723158 — SUCCESS. O job de backup/restauração foi concluído; criação da massa sintética, pg_dump, SHA-256, pg_restore, consulta de conferência e publicação de artefatos passaram. O mesmo job voltou a passar no run 50561814139. O aceite é limitado ao ensaio descartável descrito na AUD-14.

Limites: o ensaio não acessa Neon, SQL Server legado, projeto Sorteio ou clone dbBingo. Também não certifica RPO/RTO, retenção externa, criptografia, recuperação point-in-time nem backup operacional do provedor.

Pendências subsequentes: executar o job; definir RPO/RTO e retenção; validar custódia externa; preparar runbook específico do Neon após autorização operacional.

**PRODUCTION: HOLD.**


## 24. Continuação — recuperação da Outbox após interrupção (AUD-15)

Foi acrescentado o teste de integração ReservaExpiradaPermiteRecuperacaoEImpedeConfirmacaoDoPublicadorAntigo. O cenário reserva uma mensagem por um publicador que simula interrupção, comprova que outro publicador não a recebe antes do vencimento, recupera a mensagem após a expiração, verifica incremento de tentativas e confirma que o publicador antigo não consegue confirmar nem registrar falha sobre a reserva já transferida.

O teste também confirma que o publicador atual consegue concluir a mensagem e que ela deixa de ser reservável após a confirmação.

**Resultado real:** run 50561814139 — SUCCESS. Persistência PostgreSQL 46/46, domínio 36/36 e API HTTP 7/7; total 89/89. O teste de expiração e recuperação da reserva passou. Compilações com zero avisos e zero erros. O job AUD-14 de backup/restauração também passou no mesmo run.



## 25. Continuação — carga concorrente da apuração e das operações do jogador (AUD-16)

Implementado teste de integração com 20 jogadores sintéticos, 20 cartelas válidas e 40 operações concorrentes de marcação manual e reivindicação de ganhador, após apuração automática simultânea da primeira linha.

O teste exige 20 ganhadores persistidos, 20 marcações aceitas e 20 reivindicações confirmadas, com IDs distintos e contagens conferidas diretamente no PostgreSQL.

**Resultado real:** run 50562422268 — SUCCESS. Persistência 47/47, domínio 36/36 e API HTTP 7/7 — total 90/90. Compilações sem avisos ou erros. O ensaio não é benchmark de throughput ou SLA. Nenhum dado real, Neon ou banco legado foi utilizado.



## 26. Continuação — retentativa exponencial e falha permanente da Outbox (AUD-17)

Identificada ausência de intervalo progressivo e de limite de tentativas na Outbox. Implementada migration 018, com data de disponibilidade, estado terminal de falha permanente, índice parcial e filtro de reserva. O método de registro de falha passa a calcular backoff exponencial com teto e limite configurável.

Política padrão provisória: 5 segundos de atraso-base, teto de 1 hora e 10 tentativas. Ao atingir o limite, a mensagem é preservada, marcada como falha permanente e excluída da reserva automática. Não há exclusão de mensagens.

**Resultado real:** run 50562888596 — SUCCESS. Persistência 48/48, domínio 36/36 e API HTTP 7/7 — total 91/91. Compilações sem avisos ou erros. Migration 018 validada no PostgreSQL 18 efêmero; não aplicada ao Neon. Painel, alertas, consulta/reativação operacional e trilha auditável de reprocessamento permanecem pendentes.


### 26.1 Causa raiz da primeira execução AUD-17 e correção

- Runs 50562702953 e 50562706101 falharam porque DEFAULT CURRENT_TIMESTAMP em disponivel_em_utc podia ficar ligeiramente à frente do relógio lógico fornecido pelo chamador; a Outbox não disponibilizava imediatamente as mensagens recém-criadas.
- A falha contaminou também os testes de reserva concorrente e de retentativa, pois mensagens sintéticas permaneceram pendentes na fila.
- Correção: DEFAULT '-infinity' na migration 018. Mensagens novas ficam disponíveis imediatamente; somente o registro de falha programa uma data futura de retentativa.
- Run 50562888596 — SUCCESS após a correção. A suíte integral passou com 91/91 testes; a migration 018 foi aplicada no PostgreSQL 18 efêmero. O Neon permanece intocado.


## 27. Continuação — visibilidade operacional da Outbox (AUD-18)

Adicionados métodos de consulta somente leitura para resumo operacional e listagem limitada de mensagens em falha permanente. A API disponibiliza os endpoints /api/v1/operacao/outbox/resumo e /api/v1/operacao/outbox/falhas-permanentes, ambos restritos ao papel Administrador. O papel Auditor não recebe detalhes dos erros operacionais.

**Resultado real:** run 50563198884 — SUCCESS. Persistência 49/49, domínio 36/36 e API HTTP 9/9 — total 94/94. Compilações sem avisos ou erros. Reprocessamento manual, alertas, dashboard, métricas exportadas e trilha auditável de reativação permanecem pendentes. Nenhuma mensagem é excluída ou reativada por esses endpoints.


## 28. Continuação — reativação administrativa auditável da Outbox (AUD-19)

Implementada a migration 019 e os métodos para reativar mensagem em falha permanente com justificativa, preservando o contador histórico total de tentativas e reiniciando apenas o ciclo de retentativas. Cada mensagem pode receber até três reativações administrativas. A operação e a trilha imutável são gravadas na mesma transação.

Endpoints administrativos: POST e GET /api/v1/operacao/outbox/{mensagemId}/reativacoes. Ambos exigem Administrador. A rota POST exige justificativa entre 10 e 500 caracteres; a tabela de auditoria impede UPDATE, DELETE e TRUNCATE.

**Resultado real:** run 50563456608 — SUCCESS. Persistência 50/50, domínio 36/36 e API HTTP 11/11 — total 97/97. Compilações sem avisos ou erros. Migration 019 validada no PostgreSQL 18 efêmero; não aplicada ao Neon. Aprovação em dupla, procedimento de produção e alertas permanecem pendentes.


## 29. Continuação — recuperação de eventos e autenticação SignalR (AUD-20)

Adicionados testes para recuperar a trilha persistida em páginas de sete eventos, com cursor monotônico e verificação de sequência/IDs sem lacunas ou duplicidades. Adicionados testes HTTP da negociação do Hub SignalR: anônimo deve receber 401 e usuário autenticado deve receber 200.

**Resultado real:** run 50563874710 — SUCCESS. Persistência 51/51, domínio 36/36 e API HTTP 13/13 — total 100/100. Compilações sem avisos ou erros. Perda de rede real, reconexão automática no navegador, WebSocket em dispositivos móveis e E2E multiplataforma continuam pendentes.


### 29.1 Causa raiz da primeira execução AUD-20 e correção

Run 50563753621: persistência e domínio passaram, mas a suíte HTTP ficou em 12/13. O teste de negociação SignalR usava GET; o protocolo exige POST, por isso recebeu 405. Corrigido o método HTTP nos testes anônimo e autenticado. Run 50563874710 — SUCCESS após a correção; 100/100 testes aprovados. O POST autenticado recebeu 200 e o anônimo 401.


## 30. Continuação — Outbox sem destinatários (AUD-21)

Corrigida uma condição operacional: ausência temporária de jogadores conectados não deve ser contabilizada como falha de publicação. O publicador agora libera a reserva, agenda nova disponibilidade após cinco segundos e neutraliza o incremento de tentativas causado pela reserva, sem registrar falha permanente.

**Resultado real:** run 50564224188 — SUCCESS. Persistência 52/52, domínio 36/36 e API HTTP 13/13 — total 101/101. Compilações sem avisos ou erros. O teste verifica contadores, reserva, prazo e reaquisição.


### 30.1 Causa raiz da primeira execução AUD-21 e correção

Run 50564095859 falhou em uma única asserção por diferença de 100 ns na comparação do timestamp. PostgreSQL TIMESTAMPTZ armazena microssegundos, não ticks de 100 ns. Corrigida a asserção para comparar em milissegundos. O restante da suíte de persistência passou (51/52). Run 50564224188 — SUCCESS após a correção; 101/101 testes aprovados.


## 31. Continuação — indisponibilidade do PostgreSQL e resposta HTTP 503 (AUD-22)

Na revisão das rotas, foi identificada uma lacuna de resiliência: exceções de conectividade PostgreSQL não tratadas por cada endpoint poderiam escapar como HTTP 500, embora a indisponibilidade do banco deva ser comunicada como serviço indisponível.

Correção implementada em `apps/servidor/NeaLotoBingo.Api/Program.cs`:
- middleware central converte exceções não tratadas `NpgsqlException` e `TimeoutException` em HTTP 503, sem expor detalhes internos;
- rotas de negócio falham fechadas com 503 quando a configuração do banco está ausente;
- saúde, prontidão e identidade permanecem acessíveis sem conexão de negócio;
- erros específicos tratados pelas rotas continuam mantendo seus códigos próprios.

Teste HTTP adicionado: `BancoIndisponivelRetorna503EmRotaDeNegocio`, usando somente configuração sintética de teste; nenhum Neon ou banco legado foi acessado.

**Resultado real:** run **50571578373** (run 324), commit `1b1c06797d4aed8a6310b61ff9606d70fdad50e4` — **SUCCESS**. Persistência PostgreSQL 52/52, domínio 36/36 e API HTTP 14/14: **102/102 testes aprovados**. O job independente de backup/restauração PostgreSQL 18 descartável também passou. Compilações sem avisos ou erros.

O teste comprova a tradução de falha de conexão para 503 no cenário automatizado. Ainda deve ser executado um ensaio de homologação com banco realmente indisponível no ambiente isolado autorizado, além de validar RPO/RTO e alertas operacionais.

**Nenhum dado real foi alterado. PRODUCTION: HOLD.**


## 32. Continuação — rotas inicializam sem conexão PostgreSQL configurada (AUD-23)

A primeira tentativa de testar o modo sem `NEA_DATABASE_URL` revelou falha de inicialização do host. A execução 50571809337 (run 326) aprovou PostgreSQL 52/52 e domínio 36/36, mas falhou em 4 dos 18 testes HTTP. Causa raiz: Minimal APIs tentavam inferir como serviços parâmetros de repositório não registrados quando a configuração de banco estava ausente; a aplicação falhava ao construir o catálogo de endpoints, antes do middleware 503.

Correção aplicada:
- atributos `[FromServices]` explícitos nos parâmetros de repositório/serviço das rotas de apuração, reivindicações, auditoria, cartelas, marcações, jogadores, Outbox, painel público, salas e sorteio;
- a construção dos endpoints deixa de depender da presença do registro de conexão;
- o middleware verifica a configuração e responde 503 antes de executar a rota de negócio;
- rotas de saúde e identidade continuam acessíveis sem banco; prontidão informa 503.

Testes adicionais na fábrica `FabricaApiSemBanco`:
- rota de negócio com banco não configurado: 503;
- identidade autenticada sem banco: 200;
- saúde sem banco: 200;
- prontidão sem banco: 503.

As execuções intermediárias **327 a 335** também falharam porque cada commit continha apenas parte das anotações explícitas necessárias; a inicialização ainda encontrava outros parâmetros de serviço sem registro. Esses commits parciais não foram considerados aceitos. A correção foi concluída em todas as dez áreas de rotas (20 parâmetros de serviço/repositório anotados) antes da execução final 336.

**Resultado real após correção:** run **50572009578** (run 336), commit `bc7c3fafe561a3a5e9a40fda8384f1567da63192` — **SUCCESS**. Persistência PostgreSQL 52/52, domínio 36/36 e API HTTP 18/18 — total **106/106 testes aprovados**. Backup/restauração PostgreSQL 18 descartável: SUCCESS. Compilações sem avisos ou erros.

A falha anterior permanece registrada para rastreabilidade; foi corrigida e reexecutada com sucesso. Nenhum Neon, SQL Server legado ou clone dbBingo foi acessado.

A revisão documental seguinte também disparou o run **50572144882** (run 337), commit `e3c0b9902790fcaaa39993cca0e8553954340027`, que terminou **SUCCESS** com os mesmos 52/52 + 36/36 + 18/18 = **106/106**. Não houve alteração de código entre os runs 336 e 337.

**Nenhum dado real foi alterado. PRODUCTION: HOLD.**


## 33. Continuação — CI da branch development

### 33.1 Correção do gatilho

Foi identificado que o workflow `.github/workflows/servidor-dotnet.yml` executava automaticamente em pushes para `platform/online-foundation`, mas não para `development`. O gatilho foi ampliado, preservando a branch original:

```yaml
on:
  push:
    branches: [development, platform/online-foundation]
```

Commit da correção: `cd26c959ce67eed794a36326d1e961192466b182`.

### 33.2 Resultado verificado

- Workflow: **Testes do servidor .NET**.
- Execução: **50573018781** (run 338).
- Branch: `development`.
- Commit: `cd26c959ce67eed794a36326d1e961192466b182`.
- Resultado: **SUCCESS**.
- Persistência PostgreSQL 18 descartável: **33/33**.
- Domínio: **25/25**.
- API HTTP: **7/7**.
- Total desta execução: **65/65**, sem falhas ou testes ignorados.
- Compilações da persistência, API, testes de persistência e testes HTTP: concluídas com sucesso.
- Artefato TRX: `testes-servidor-dotnet`, ID `17344256833`; SHA-256 `27771fb8691be1db33919e74f58a88d512345d92711cc665a36eb5e403c18de8`.

A inspeção dos logs confirmou que a suíte PostgreSQL foi executada contra o serviço efêmero PostgreSQL 18 do GitHub Actions. O artefato contém três arquivos TRX. A execução 338 não deve ser confundida com a execução 336 (106/106), pois os commits e o estado de código testado são diferentes.

### 33.3 Limites e próximas verificações

1. Comparar a cobertura e os projetos presentes em `development` com `platform/online-foundation`, sem mesclar automaticamente.
2. Verificar a execução e a existência de um job independente de backup/restauração no workflow da branch `development`; não considerar o run 338 como evidência desse ensaio.
3. Revisar migrations 001–019 e o script de papéis/grants antes de qualquer aplicação no Neon.
4. Manter testes com Neon real, OIDC real, WebSocket/reconexão, E2E de navegador e homologação de dispositivos como pendências.
5. Não alterar dados persistentes nem executar migrations no Neon nesta etapa.

**Resultado desta continuação:** gatilho CI corrigido e validado; 65/65 testes aprovados na execução 338. **PRODUCTION: HOLD.**


## 34. Bloqueio de integração — divergência entre development e platform/online-foundation

### 34.1 Evidência Git verificada

Comparação realizada pelo GitHub entre `development` (base) e `platform/online-foundation` (head):

- Estado: **diverged**.
- `platform/online-foundation`: **235 commits à frente** de `development`.
- `development`: **35 commits à frente** de `platform/online-foundation` (quatro commits documentais adicionais foram registrados após a primeira comparação).
- Base comum: `f8961982494d8fa077809dd4d68ffa81595c2cf2`.
- Referência da comparação: commit de `development` `1649f283652388022aef2c326d7aa12e29c2c66d` ponta de `platform/online-foundation` `d8e152bd0823c6e218a75f3b08ff6fa4085b2e94` e ponta de `development` antes dos registros documentais subsequentes `c204339bf68bb6f7de0bf9956ee5d10e8f2cd71b`; a ponta atual após este registro é `145f22e4afbe890a54c57b457e6bd7312f674c8d`.

A comparação listou, entre outras diferenças, migrations 012–019, script de papéis/grants Neon, reforços de autorização, rotas operacionais da Outbox, testes adicionais de domínio/persistência/API e auditorias documentais como presentes na linha `platform/online-foundation`.

A tentativa de ler diretamente pela branch `development` os arquivos `Migrations/016_imutabilidade_registros_auditaveis.sql`, `Migrations/018_politica_retentativa_outbox.sql`, `Migrations/019_reprocessamento_auditavel_outbox.sql` e `Seguranca/01_papeis_e_grants_neon.sql` retornou HTTP 404. Portanto, esses arquivos não foram confirmados em `development`.

### 34.2 Interpretação e risco

- A aprovação 65/65 da run 338 valida somente o código de `development` no commit `cd26c959ce67eed794a36326d1e961192466b182`.
- A aprovação 106/106 da run 336 pertence a outro commit/estado de código e não pode ser atribuída à ponta atual de `development`.
- A documentação de servidor em `development` descreve funcionalidades que podem pertencer à linha mais avançada; até reconciliação arquivo a arquivo, não é prova suficiente de que todos esses artefatos estejam presentes na branch.
- Merge automático, cherry-pick em lote ou promoção direta pode perder correções, reintroduzir defeitos ou produzir duplicidade de migrations.

### 34.3 Decisão operacional segura

1. **Não mesclar automaticamente** as branches.
2. Preservar ambas as linhas e todos os dados.
3. Construir matriz de commits/arquivos e classificar mudanças em: código exclusivo de cada branch, documentação, correções de segurança, migrations, testes e workflows.
4. Executar CI independente nas duas pontas antes de qualquer integração.
5. Definir uma estratégia de reconciliação por grupos pequenos, com revisão de conflitos e testes após cada grupo.
6. Só considerar PR de integração depois de verificar migrations, histórico de schema, API/contratos e cobertura.
7. Manter Neon sem alterações até revisão e autorização específica.

**Estado: BLOQUEIO DE INTEGRAÇÃO REGISTRADO. Nenhum merge foi realizado. Nenhuma migration foi aplicada. PRODUCTION: HOLD.**



## 35. Revalidação da divergência e inspeção estática da linha online — 2026-12-20

### 35.1 Pontas e contagem atualizadas

Nova comparação GitHub, realizada em 2026-12-20:

- Base comum: `f8961982494d8fa077809dd4d68ffa81595c2cf2`.
- Ponta de `development`: `a865c77e05f83ffe347b352292b5c47ffbf0d091`.
- Ponta de `platform/online-foundation`: `d8e152bd0823c6e218a75f3b08ff6fa4085b2e94`.
- Estado: **diverged**.
- `platform/online-foundation`: **235 commits à frente**.
- `development`: **38 commits à frente**.

A contagem anterior de 35 commits de `development` ficou desatualizada após novos commits documentais. A comparação atual identificou 38 commits exclusivos de `development`; não se deve reaproveitar a contagem anterior.

### 35.2 Conteúdo online confirmado por leitura direta

Na ponta `platform/online-foundation`, foram lidos diretamente:

- Migrations 012–016, 018 e 019; a migration 017 também consta na comparação e no README técnico.
- Script `Seguranca/01_papeis_e_grants_neon.sql`.
- Rota administrativa da Outbox `RotasOutboxOperacional.cs`.
- Inicialização da API `Program.cs`.
- Workflow `.github/workflows/servidor-dotnet.yml`.
- README técnico do servidor.

A migration 012 vincula marcação manual à bola da mesma rodada. A 013 reforça vínculo da idempotência e validação da matriz de cartela. A 014 exige correspondência entre proprietário e cartela. A 015 vincula número/sequência ao registro da bola. A 016 protege registros auditáveis contra UPDATE/DELETE/TRUNCATE e protege etapas de premiação encerradas. A 018 implementa disponibilidade/retentativa e falha permanente da Outbox. A 019 registra reativações administrativas em trilha imutável, preservando o contador histórico.

A API expõe resumo, falhas permanentes e reativações da Outbox sob política Administrador. O `Program.cs` configura JWT/OIDC, RBAC, SignalR autenticado, resposta 503 para indisponibilidade PostgreSQL e recuperação paginada de eventos. O workflow da linha online executa testes de domínio, persistência PostgreSQL 18 efêmero, testes HTTP e job separado de backup/restauração PostgreSQL 18 efêmero.

### 35.3 Limites da evidência de CI

A consulta de execuções associadas ao SHA da ponta online não retornou runs de evento `push` para esse SHA exato. Portanto, nesta continuação não foi possível confirmar um CI recente da ponta atual `d8e152bd...`. O README da linha online registra execuções históricas 336/337 com 106/106 testes e backup/restauração aprovados, mas esses registros históricos não substituem uma execução vinculada à ponta atual.

Na branch `development`, permanece comprovada somente a execução 338 (run ID `50573018781`), com 65/65 testes, conforme seção 33. Não atribuir os resultados históricos 106/106 à ponta atual de nenhuma branch sem correspondência exata de SHA e execução.

### 35.4 Revisão estática e riscos a resolver

1. O README técnico da linha online contém descrições conflitantes sobre o escopo de migrations testadas: a seção de migrations lista 001–019 e informa que não foram aplicadas ao Neon; a seção de limites ainda menciona 001–010 como testadas. Corrigir a documentação para indicar precisamente quais migrations foram efetivamente executadas em CI e em qual execução.
2. O mesmo README contém referência textual a funcionalidades da Outbox como implementadas “na branch de desenvolvimento”; o código inspecionado pertence à referência `platform/online-foundation`. Corrigir a atribuição para evitar falsa indicação de disponibilidade em `development`.
3. A consulta de workflow por SHA não retornou execução atual; executar/obter CI da ponta online antes de promover.
4. Revisar o script de papéis/grants com teste específico no PostgreSQL/Neon compatível, incluindo propriedade do schema, associação SET ROLE, privilégios de funções e privilégios padrão. O script não foi aplicado ao Neon.
5. Fazer revisão independente de segurança das rotas de reativação Outbox, incluindo autorização administrativa, justificativa, limite de reativações, concorrência e auditoria.
6. Confirmar comportamento real de reconexão SignalR e deduplicação no cliente; os testes HTTP de negociação e recuperação paginada não comprovam perda de rede em dispositivos reais.
7. O workflow usa PostgreSQL efêmero para backup/restauração; isso não valida retenção externa, criptografia, RPO/RTO ou recuperação do Neon.

### 35.5 Ações realizadas e decisão

- Recomparadas as branches e corrigida a contagem para 235/38.
- Inspecionados diretamente os artefatos centrais de integridade, segurança, Outbox, API e workflow na branch online.
- Nenhum merge, cherry-pick ou rebase foi executado.
- Nenhuma migration foi executada em banco persistente.
- Neon, SQL Server legado e clone dbBingo permaneceram intocados.

**Decisão: manter as duas branches preservadas; preparar CI da ponta online e corrigir a documentação contraditória antes de qualquer integração. PRODUCTION: HOLD.**



## 36. Registro pós-atualização documental — 2026-12-20

Após registrar a auditoria na seção 35 e corrigir o README técnico na branch online, nova comparação Git apontou:

- Base comum: `f8961982494d8fa077809dd4d68ffa81595c2cf2`.
- Estado: **diverged**.
- `platform/online-foundation`: **236 commits à frente**.
- `development`: **39 commits à frente**.
- Ponta de `development` antes deste registro: `dc627d23573464d4b48979fb6cd695ce332f438e`.
- A ponta online já inclui a correção documental `b4f6facdfbd1b5a6947ac80648b45f06e3df4088`.

A correção em `platform/online-foundation/apps/servidor/README.md` removeu a atribuição indevida da implementação Outbox à branch `development` e substituiu a afirmação imprecisa de que somente migrations 001–010 foram testadas por uma declaração cautelosa: migrations 001–019 estão versionadas, mas a aprovação individual/conjunta deve ser rastreada por execução e SHA. A migration 017 foi lida diretamente e confirma otimizações de índices de auditoria; não foi executada em banco persistente.

A consulta de execuções `push` para o commit documental `b4f6fac...` retornou lista vazia. Assim, não há evidência de CI disparado/associado a esse SHA nesta consulta. O commit alterou README sob `apps/servidor/**`, caminho incluído no gatilho do workflow; investigar a ausência de run e obter execução vinculada à ponta atual é pendência explícita. Não declarar aprovação.

**Sem merge, sem aplicação de migrations e sem acesso/modificação de banco persistente. PRODUCTION: HOLD.**



## 37. Correção de pré-condição de chave estrangeira composta — 2026-12-20

### 37.1 Falha encontrada

Na revisão estática da cadeia de migrations da branch `platform/online-foundation`, foi identificado que:

- Migration 012 cria FK `(rodada_id, bola_id)` referenciando `bolas_sorteadas(rodada_id, id)`.
- Migration 013 cria FK `(rodada_id, evento_id)` referenciando a mesma lista de colunas.
- Migration 001 declara `id` como PK individual, mas não declara UNIQUE específico para `(rodada_id, id)`.
- A migration 015 cria índices únicos com colunas adicionais (`sequencia`), que não satisfazem a referência composta exata de 012/013.

No PostgreSQL, a lista de colunas referenciada por uma FK composta precisa estar coberta por uma chave/índice único compatível. Portanto, a cadeia poderia falhar ao aplicar a migration 012.

### 37.2 Correção implementada

Na branch `platform/online-foundation`, migration 012 foi alterada para criar, antes da FK:

```sql
CREATE UNIQUE INDEX IF NOT EXISTS uq_bolas_sorteadas_rodada_id
    ON bolas_sorteadas (rodada_id, id);
```

- Commit da correção: `97c06ba905d18306e847ddd6b01c7fae75a2fd22`.
- Commit documental na branch online: `6e7a7501d347e9df1919199fec97ac92c3cf7069`.
- A operação é aditiva; não remove nem reescreve registros.
- A PK individual de `id` continua preservada.
- A criação do índice antecede as FKs das migrations 012 e 013.

### 37.3 Verificação e pendências

A correção foi verificada por leitura do arquivo atualizado. A consulta de GitHub Actions para o SHA `97c06ba905d18306e847ddd6b01c7fae75a2fd22` não retornou execuções `push`. Assim, **não declarar CI aprovado**.

Próximos critérios obrigatórios:
1. Executar a cadeia completa 001–019 em PostgreSQL 18 descartável, com `ON_ERROR_STOP=1`.
2. Confirmar criação da FK 012 e da FK 013.
3. Confirmar que a migration 015 cria suas referências compostas sem erro.
4. Testar cenário de FK inválida (bola de outra rodada) e comprovar rejeição.
5. Testar rollback da transação em ambiente descartável.
6. Executar suíte de persistência e domínio vinculada ao SHA corrigido.
7. Só depois revisar novamente o diff e planejar integração controlada.

Nenhuma migration foi executada em Neon, SQL Server legado ou dbBingo. Nenhum dado persistente foi alterado. **PRODUCTION: HOLD.**



## 38. Revisão ampliada — correção de falso positivo sobre chave composta — 2026-12-20

A análise da migration 012 foi inicialmente feita sem percorrer integralmente as dependências anteriores. A leitura posterior da migration 007 demonstrou que ela já cria:

```sql
CREATE UNIQUE INDEX IF NOT EXISTS uq_bolas_sorteadas_rodada_id
    ON bolas_sorteadas (rodada_id, id);
```

Esse índice é criado antes das migrations 012 e 013 e satisfaz a referência composta `(rodada_id, id)`. Assim, a hipótese de falha de FK levantada na seção 37 estava incorreta: **não foi identificada falha nessa pré-condição**.

Para não manter SQL redundante, o índice temporariamente acrescentado à migration 012 foi removido em commit subsequente:
- inclusão provisória: `97c06ba905d18306e847ddd6b01c7fae75a2fd22`;
- remoção do bloco redundante: `b2dc122ee0fe1fbe975a0eb95e42816c8199330e`;
- esclarecimento documental na linha online: `f22c14a5c72528c007e964a523170a294b34af1f`.

A migration 012 permanece funcionalmente como estava antes dessa tentativa. A seção 37 deve ser lida em conjunto com esta correção; sua hipótese de defeito foi invalidada pela inspeção da migration 007.

### Estado correto da revisão

- Chave composta `bolas_sorteadas(rodada_id, id)`: pré-condição presente na migration 007.
- Referências compostas das migrations 007, 012 e 013: estruturalmente cobertas pelo índice único encontrado.
- Migration 014: cria índice único `(rodada_id, usuario_sub, id)` antes de criar as FKs de propriedade.
- Migration 015: cria índices únicos compostos incluindo sequência antes das FKs correspondentes.
- Execução real da cadeia 001–019: **ainda não realizada nesta continuação**.
- CI associado aos commits recentes: não foi retornada execução pela consulta por SHA.

A falha crítica anteriormente anunciada foi reclassificada como **falso positivo de revisão estática**, e a alteração redundante foi removida. Nenhum dado foi alterado. PRODUCTION: HOLD.



## 39. CI da linha online — execução 346 em andamento — 2026-12-20

- Workflow: **Testes do servidor .NET**.
- Run ID: `50626034240` (run 346).
- SHA ao qual a execução está associada: `f22c14a5c72528c007e964a523170a294b34af1f`.
- Job `Validar backup e restauração PostgreSQL 18`: **SUCCESS**. Massa sintética criada, backup customizado gerado, restauração em banco descartável independente concluída e evidências publicadas.
- Job `Compilar e testar domínio`: em andamento na última consulta; restore de dependências concluído, compilação da persistência PostgreSQL em execução.
- Testes de integração PostgreSQL e testes HTTP ainda não concluídos na última consulta.
- Resultado global do workflow: **IN_PROGRESS**. Não declarar aprovação integral.

### Revisão adicional do script de privilégios

O script `Seguranca/01_papeis_e_grants_neon.sql` foi lido estaticamente. Ele cria papéis sem senha, limita privilégios de runtime e leitor de auditoria, configura privilégios padrão para objetos criados pelo proprietário e exige que o migrador assuma explicitamente `nea_loto_owner`. Ainda é necessário comprovar sua execução com papéis não-superusuários em PostgreSQL 18 compatível com Neon, especialmente a transferência de propriedade do schema `public`, a associação do papel administrativo ao proprietário e a aplicação de privilégios padrão. Não foi aplicado em Neon nem em banco persistente.

**Nenhuma migration foi executada em banco persistente. PRODUCTION: HOLD.**


## 40. Resultado final do CI 346 da linha online — 2026-12-20

Esta seção atualiza e substitui o estado provisório “em andamento” registrado na seção 39. A consulta final ao GitHub Actions confirmou:

- Repositório: `alexoaraujo/nea-loro-bingo`.
- Branch executada: `platform/online-foundation`.
- Workflow: **Testes do servidor .NET**.
- Run: **346**, ID `50626034240`.
- Commit exato testado: `f22c14a5c72528c007e964a523170a294b34af1f`.
- Resultado global: **SUCCESS**.
- Job “Compilar e testar domínio”: **SUCCESS**.
- Job “Validar backup e restauração PostgreSQL 18”: **SUCCESS**.

### 40.1 Contagem de testes confirmada nos logs

Os logs integrais do job de domínio registram:

| Suíte | Aprovados | Falhas | Ignorados |
|---|---:|---:|---:|
| Persistência / integração PostgreSQL 18 | 52 | 0 | 0 |
| Domínio | 36 | 0 | 0 |
| API HTTP | 18 | 0 | 0 |
| **Total** | **106** | **0** | **0** |

As três compilações reportadas nos logs terminaram com **0 warnings e 0 errors**. O job de backup/restauração criou dois registros sintéticos, gerou backup PostgreSQL em formato customizado, restaurou-o em banco descartável independente e verificou a consulta de integridade com retorno `2:integridade-pos-restauracao:registro-sintetico-de-validacao`.

### 40.2 Evidências publicadas

- Artefato de testes: `testes-servidor-dotnet`, ID `17365229247`, SHA-256 do pacote `fec678e6462962b9710eb58933547b143b96e63cfae7dda20613c18d12414797`.
- Artefato de backup/restauração: `evidencia-backup-restauracao-postgresql`, ID `17365982780`, SHA-256 do pacote `0e6af98f4349d4ac59340cdfbc92dd8162b39455707693334567b4197ea95a58`.
- SHA-256 do dump PostgreSQL: `c99c73f9d104e0f9ec657a38cb62392ccbb9c2501623c67c43078fddab93908e`.

### 40.3 Interpretação técnica e limites

O PostgreSQL registrou mensagens ERROR/FATAL durante testes de integridade negativa, incluindo rejeições de FKs, unicidade, imutabilidade, privilégios e autenticação. Essas mensagens aparecem nos logs do servidor porque os testes exercitam operações inválidas e esperam sua rejeição; as 52 verificações da suíte de persistência terminaram aprovadas. Não classificar tais mensagens isoladamente como falhas da execução, mas mantê-las disponíveis para auditoria.

O resultado comprova a execução das suítes listadas no SHA informado e o fluxo de backup/restauração sintético. **Não comprova**:
- aplicação de todas as migrations 001–019 em banco persistente;
- compatibilidade integral do script de papéis/grants com Neon;
- homologação funcional completa de cliente, operador e administrador;
- testes multiplataforma, carga, segurança externa ou operação real de WebSocket;
- prontidão para produção.

### 40.4 Próximas atividades e bloqueios

1. Executar e registrar a cadeia completa de migrations 001–019 em PostgreSQL 18 descartável, com validação de constraints e rollback.
2. Criar teste descartável específico para o script de papéis/grants, usando papéis não-superusuários e reproduzindo as restrições do Neon; não executar no projeto Neon persistente.
3. Revisar os artefatos TRX e os testes negativos para confirmar cobertura e intenção de cada rejeição.
4. Continuar a matriz de testes de concorrência, reconexão/recuperação de eventos SignalR, autorização e auditoria.
5. Preservar a divergência entre `development` e `platform/online-foundation`; nenhuma integração automática autorizada.
6. Atualizar a documentação de referência na branch `development` com resultados por SHA, sem atribuir a ela os testes executados na branch online.

**Conclusão:** CI 346 aprovado para o escopo executado: **106/106 testes, 0 falhas, 0 ignorados**, mais backup/restauração sintéticos aprovados. Isso é aprovação de CI, não homologação final do produto. Nenhum banco persistente foi modificado. **PRODUCTION: HOLD.**


## 41. Auditoria de escopo do CI 346 — cadeia de migrations e limites do backup — 2026-12-20

Após a aprovação do CI 346, foi feita leitura direta do workflow e do código de integração na branch `platform/online-foundation`, no SHA `f22c14a5c72528c007e964a523170a294b34af1f`.

### 41.1 Cadeia de migrations executada pela suíte de persistência

O arquivo `NeaLotoBingo.Persistencia.Testes/RepositorioSorteioPostgreSQLTests.cs` implementa `IAsyncLifetime`. Em `InitializeAsync()`, ele:

1. Abre conexão PostgreSQL usando `NEA_TEST_DATABASE_URL`.
2. Enumera os arquivos `*.sql` do diretório de saída com ordenação.
3. Lê cada script e executa o SQL no PostgreSQL por `NpgsqlCommand.ExecuteNonQueryAsync()`.
4. Só depois inicializa os cenários de teste.

O projeto de testes inclui os scripts de `Migrations/*.sql` na raiz do diretório de saída. A configuração separa os scripts de segurança em `Seguranca/`; o enumerador mostrado busca apenas `*.sql` diretamente na raiz, portanto o script de papéis/grants não é executado por esse mecanismo.

A listagem da pasta de migrations na branch online contém os arquivos numerados 001 a 019. Com isso, a suíte de integração PostgreSQL que passou (52/52 no CI 346) executou a cadeia de migrations da aplicação em PostgreSQL 18 descartável antes dos testes. Esta evidência corrige a pendência anterior da seção 40.4 quanto à execução descartável da cadeia: **a execução 001–019 ocorreu dentro da suíte de integração**.

### 41.2 O que permanece não comprovado

- O script `Seguranca/01_papeis_e_grants_neon.sql` não foi executado pelo ciclo acima; seu teste com papéis não-superusuários continua pendente.
- A execução das migrations foi feita com a credencial de serviço de teste `postgres` (superusuário do container), não com o papel `nea_loto_migrator`.
- O workflow não registra uma etapa explícita de rollback completo da cadeia 001–019 nem uma segunda aplicação idempotente isolada com verificação de estado.
- Não foi demonstrado que a mesma sequência e permissões funcionam no Neon com os papéis de produção.
- Nenhuma migration foi aplicada a Neon, SQL Server legado ou dbBingo.

### 41.3 Escopo real da validação de backup

O workflow `.github/workflows/servidor-dotnet.yml` cria uma tabela sintética `evidencia_recuperacao` com dois registros, executa `pg_dump -Fc`, gera SHA-256, restaura em banco descartável separado e compara a consulta de retorno esperada.

Portanto, o job aprovado comprova o fluxo técnico básico de dump customizado, checksum e restauração de uma massa sintética pequena. **Não é ainda um ensaio de backup/restore do banco completo do NEA Loto Bingo**, nem valida RPO/RTO, roles, extensões, grandes volumes, restauração de ambiente ou consistência de dados de uma rodada real.

### 41.4 Próximas ações priorizadas

1. Criar teste descartável dedicado para `01_papeis_e_grants_neon.sql`, com usuários não-superusuários e privilégios equivalentes aos suportados no Neon.
2. Testar a cadeia 001–019 com papel migrador dedicado, em PostgreSQL 18 descartável, sem privilégios de superusuário.
3. Testar reaplicação/idempotência e rollback em banco descartável, documentando o resultado real.
4. Ampliar o backup/restore para incluir o schema completo produzido pelas migrations, dados sintéticos relacionais e verificação de constraints, índices, funções e triggers.
5. Manter os bancos persistentes intocados até autorização e plano de homologação.

**Conclusão:** a aprovação 106/106 do CI 346 inclui execução da cadeia de migrations 001–019 dentro dos testes de persistência, em PostgreSQL 18 descartável e com usuário superusuário de teste. Não inclui execução do script de grants Neon nem backup integral do banco da aplicação. **PRODUCTION: HOLD.**


## 42. Revisão estática do motor aleatório e geração de cartelas — 2026-12-20

Revisão dos arquivos da branch `platform/online-foundation`, no SHA `f22c14a5c72528c007e964a523170a294b34af1f`:

### 42.1 Sorteio de 90 bolas

- `Dominio/Sorteio/Loto90.cs` usa `RandomNumberGenerator.GetInt32` no algoritmo Fisher–Yates descendente para construir uma permutação dos números 1 a 90.
- O método de validação rejeita números fora do intervalo 1–90.
- `ServicoSorteio` não publica diretamente: solicita persistência ao repositório e só retorna o evento após a conclusão da operação.
- `RepositorioSorteioPostgreSQL` abre transação, bloqueia a linha da rodada com `SELECT ... FOR UPDATE`, consulta a chave de idempotência, valida estado, impede repetição, persiste bola, chave, evento, Outbox e apuração na mesma transação.
- Em colisão do candidato, o repositório escolhe um número disponível com `RandomNumberGenerator.GetInt32`.
- A suíte de persistência contém teste concorrente com 24 chamadas para a mesma rodada e verifica 24 números distintos e sequência ordenada.

**Observação de eficiência, não falha funcional:** `ServicoSorteio` cria uma permutação completa de 90 números e utiliza somente o primeiro como candidato. O algoritmo é criptograficamente seguro, mas realiza mais chamadas aleatórias e trabalho de CPU do que o necessário por bola. Como o repositório já controla duplicidade e concorrência, pode-se avaliar futuramente um método de candidato único com CSPRNG, mantendo `CriarSequencia()` para usos que precisem da permutação completa. Nenhuma mudança foi feita neste ciclo para evitar alteração sem teste comparativo específico.

### 42.2 Cartela LOTO 90

- `GeradorCartela15` usa `RandomNumberGenerator.GetInt32` para distribuição das quantidades por coluna, seleção de linhas, embaralhamento das combinações e seleção dos números em cada faixa.
- A estrutura gerada é 3x9, 15 números, cinco por linha, um a três por coluna.
- A visão compacta 3x5 é derivada das mesmas posições da matriz 3x9, não constitui outra cartela.
- Os testes de domínio verificam 15 números distintos, limites 1–90, cinco números por linha, ordenação dentro das colunas e equivalência da projeção 3x5.

### 42.3 Limites da verificação

A revisão acima é estática e complementa os testes aprovados no CI 346. Não representa análise estatística de distribuição de milhões de sequências/cartelas, certificação independente de aleatoriedade, auditoria criptográfica externa ou homologação regulatória. Esses ensaios permanecem fora do escopo executado.

### 42.4 Próximas ações

1. Adicionar ensaios estatísticos reproduzíveis para distribuição de candidatos e cartelas, com limiares e metodologia documentados, sem tratar testes estatísticos como prova de segurança criptográfica.
2. Avaliar o candidato único CSPRNG para reduzir trabalho por bola e comparar resultados/tempo antes de alterar o motor.
3. Adicionar teste de esgotamento das 90 bolas e garantir que a rodada conclua sem aceitar uma 91ª bola.
4. Manter a persistência transacional e o bloqueio por rodada como autoridade para idempotência e concorrência.
5. Preservar a sequência de eventos e o registro Outbox como fonte de recuperação para clientes reconectados.

**Sem alteração funcional nesta revisão.** PRODUCTION: HOLD.


## 43. Teste isolado de privilégios e conciliação com a referência do Sorteio.exe — 2026-12-20

### 43.1 Novo teste automatizado criado

Na branch `platform/online-foundation`, commit `52ab3c0418c1161a260b2b861db96fb2e3ba2190`, foi adicionado `PapeisNeonPostgreSQLTests.cs`. O teste foi projetado para:

- exigir uma instância PostgreSQL descartável e validar que a conexão bootstrap é superusuária;
- criar banco exclusivo e um administrador de teste com `CREATEROLE`, mas sem `SUPERUSER`;
- executar as migrations da aplicação no banco temporário assumindo o papel proprietário;
- executar `01_papeis_e_grants_neon.sql` com a identidade administrativa não-superusuária;
- verificar associação do migrador ao proprietário (`INHERIT FALSE`, `SET TRUE));
- verificar privilégios de runtime e auditoria, negação de criação/exclusão e privilégios padrão em tabela criada depois do script;
- remover banco e papéis temporários ao final.

O teste não acessa Neon, não utiliza credenciais persistentes e não modifica o banco usado pelos testes comuns: cria outro banco no cluster descartável do CI.

**Estado:** implementação adicionada; CI 347 disparado no commit informado. Resultado de compilação e execução ainda deve ser consultado antes de declarar aprovação. A ausência de ferramenta .NET/PostgreSQL local nesta sessão impede execução local independente.

### 43.2 Nota técnica sobre a autorização de GRANT no PostgreSQL 18

A documentação oficial do PostgreSQL descreve que a concessão de associação a um papel depende da opção `ADMIN`; a capacidade `CREATEROLE` não deve ser confundida com ser membro com `ADMIN OPTION` de qualquer papel preexistente. A associação criada automaticamente quando um papel CREATEROLE cria outro papel também tem opções próprias, que precisam ser verificadas. O teste foi estruturado para exercitar explicitamente esse limite com uma associação administrativa concedida no bootstrap descartável. Referência: documentação oficial PostgreSQL 18, comandos GRANT e CREATE ROLE.

### 43.3 Conciliação com a referência funcional do legado

Foi lido o documento `Referencia_Tecnica_Completa_Sorteio_Bingo.docx` (versão 1.0, 19/12/2026). Ele é uma referência funcional e declara expressamente que não substitui a validação dos binários, fontes descompiladas, banco e execução do legado. Foram incorporadas à matriz de requisitos as seguintes distinções:

- manter separados jogadores, cartelas adquiridas, reservadas, confirmadas, elegíveis e efetivamente concorrentes;
- impedir que uma cartela cancelada/estornada ou destinada a outra rodada concorra;
- registrar a bola confirmada antes da publicação, sem avanço silencioso em falhas;
- apurar todos os ganhadores simultâneos no mesmo corte de bolas;
- manter Quina, Loto e modalidades especiais vinculadas à regra/versão aplicada;
- separar prêmio apurado, crédito disponibilizado, solicitação administrativa, pagamento e conciliação.

### 43.4 Divergências e limites que não devem ser preenchidos por suposição

- A referência menciona historicamente série de 24.000 cartelas diferentes; o número e a regra real dependem da confirmação do catálogo legado. Não assumir esse catálogo no gerador online atual.
- A referência descreve compra, saldo, créditos, saque e pagamento, mas o escopo mestre do NEA Loto Bingo não presume apostas ou dinheiro real. Não implementar movimentação financeira real nem copiar prazos/percentuais históricos sem decisão formal e análise jurídica/comercial. A distribuição de cartelas para entretenimento deve permanecer desacoplada de qualquer carteira financeira.
- O texto histórico usa Quina/Loto e modalidades especiais; as regras tradicionais do produto atual precisam ter versão explícita e testes de simultaneidade. Não inferir percentuais ou acumulados a partir do legado sem evidência.
- Reserva direcionada à rodada seguinte, limites mínimos de jogadores e cancelamento/estorno exigem confirmação de comportamento e política de negócio.
- O documento de referência descreve o fluxo esperado, mas cada regra deve ser classificada como confirmada no legado, observada no código, proposta nova ou pendente de evidência.

### 43.5 Próximos passos

1. Aguardar e analisar CI 347; corrigir falhas antes de adicionar novas permissões ou alterar o script.
2. Se o teste revelar falha, reproduzir no PostgreSQL descartável e corrigir o script com menor privilégio, registrando a causa.
3. Adicionar testes de acesso efetivo conectando como runtime e audit_reader, além de consultas aos catálogos de privilégios.
4. Criar matriz de rastreabilidade entre os requisitos do DOCX, contratos reconstruídos do legado e módulos online.
5. Manter funcionalidades financeiras fora do escopo operacional até autorização específica.
6. Manter branches divergentes sem integração automática e bancos persistentes intocados.

**Estado:** teste de privilégios criado e aguardando CI; conciliação funcional registrada. **PRODUCTION: HOLD.**


## 44. Incidente CI 347 e correção do fluxo de privilégios — 2026-12-20

### 44.1 Evidência da falha

- Run **50626744323** (347), commit `52ab3c0418c1161a260b2b861db96fb2e3ba2190`.
- Compilação da persistência, API e projeto de testes: sucesso.
- Testes PostgreSQL: **52 aprovados, 1 reprovado**.
- Falha: `42501: permission denied for table bolas_sorteadas`, durante a execução do script de papéis com administrador não-superusuário.
- Backup/restauração sintéticos: job concluído com sucesso.

A falha foi real e não foi mascarada. O administrador de teste era membro do papel proprietário com `SET TRUE`, mas `INHERIT FALSE`; as concessões/revogações de privilégios dos objetos foram executadas sem assumir explicitamente o papel que possui as tabelas.

### 44.2 Correção aplicada

Na branch `platform/online-foundation`:

- Commit `77551bdd30bcac98cdd6323cf708e6c6d9bda632`: ajustou o vínculo do administrador com o papel proprietário para habilitar `SET ROLE`.
- Commit `98c138fa293150b5df35a8b7bab2d1d2420019e6`: reescreveu o teste para reproduzir o bootstrap mais fielmente: o administrador CREATEROLE cria o papel owner e recebe a associação automática do PostgreSQL; migrations são executadas como owner em banco descartável; o script é executado como administrador não-superusuário.
- Commit `60b1450421e53832de26ce41834aae9ad193898e`: moveu revogações e concessões de schema/tabelas/funções para um bloco explícito `SET ROLE nea_loto_owner` / `RESET ROLE`. As permissões de conexão no banco permanecem fora desse bloco, executadas pelo proprietário do banco.
- A execução do script passa a ajustar a associação do executor ao papel owner para `SET TRUE`, mantendo `INHERIT FALSE`; isso evita herança permanente de privilégios do owner.

### 44.3 Execução de validação em andamento

- Run **50626838932** (348): disparada para validar a primeira correção do script; no momento do registro, ainda estava em execução e usa uma versão anterior do teste final.
- Run **50626901049** (350): disparada sobre o commit `60b1450421e53832de26ce41834aae9ad193898e`, que contém a correção do script e o teste refeito. Resultado ainda pendente.

Não declarar o script aprovado até a run 350 (ou execução posterior com o mesmo código) concluir sem falhas e demonstrar os privilégios efetivos e os privilégios padrão em objetos criados depois.

### 44.4 Segurança e escopo

O teste usa somente o PostgreSQL 18 descartável do GitHub Actions. O bootstrap superusuário é usado para criar e remover a infraestrutura temporária e executar as migrations como owner; a execução do script de privilégios ocorre com papel CREATEROLE sem SUPERUSER. Nenhuma credencial ou banco Neon é utilizado.

**Estado:** falha 347 registrada; correção funcional submetida; CI 350 pendente. **PRODUCTION: HOLD.**


## 45. Correções adicionais no teste de papéis e execução subsequente — 2026-12-20

### 45.1 Falha da run 348

- Run **50626838932** (348): compilação concluída; backup/restauração sintéticos aprovados.
- Testes PostgreSQL: **51 aprovados, 2 reprovados**.
- Erro: `42601: syntax error at or near "BEGIN"` ao executar o script de privilégios. A inspeção do arquivo mostrou delimitadores dollar-quoted inconsistentes nos blocos `DO` (`$` em vez do delimitador de fechamento completo), introduzidos durante a edição.
- Correção: commit `3627aa0ff2dc52de859703e6f9bd05cb70b4dc76`, que usa delimitadores nomeados `$role_setup$` e `$database_grants$` para eliminar ambiguidade e validar a abertura/fechamento dos blocos.

### 45.2 Falha de compilação da run 350

- Run **50626901049** (350), commit `60b1450421e53832de26ce41834aae9ad193898e`.
- Compilações de persistência e API: sucesso.
- Compilação do projeto de testes: falha por uso de construtor inexistente `NpgsqlConnectionStringBuilder(NpgsqlConnectionStringBuilder)`.
- Correção: commit `9be58ec6d1cc4eac803ed6d2cfb6615a5e2a0fa1`, usando a propriedade `ConnectionString` para clonar as configurações de conexão.

### 45.3 Validações disparadas

- Run **50626986182** (351), commit `9be58ec6d1cc4eac803ed6d2cfb6615a5e2a0fa1`: execução em andamento no momento desta atualização; utiliza a versão anterior dos delimitadores SQL.
- Run **50627020691** (352), commit `3627aa0ff2dc52de859703e6f9bd05cb70b4dc76`: execução enfileirada para validar o script com delimitadores corrigidos e o teste C# com construtor corrigido.

Nenhuma dessas falhas foi ocultada. O script permanece **não homologado** até uma execução final do commit que contém simultaneamente o teste C# corrigido e os delimitadores SQL nomeados concluir com todos os testes aprovados.

**Estado:** correções submetidas; CI 352 é a validação de referência. **PRODUCTION: HOLD.**


## 46. Ajustes finais de isolamento e semântica de associação de papéis — 2026-12-20

### 46.1 Resultado da run 352

- Run **50627020691** (352), commit `3627aa0ff2dc52de859703e6f9bd05cb70b4dc76`.
- Compilações de persistência, API e testes: sucesso.
- Testes PostgreSQL: **51 aprovados, 2 reprovados**.
- Falha do teste dedicado: a consulta de validação esperava uma única linha de associação do administrador ao papel owner. No PostgreSQL, a associação automática criada quando um usuário CREATEROLE cria outro papel é registrada com `ADMIN TRUE`, `SET FALSE`, `INHERIT FALSE`; o grant explícito posterior pode adicionar outra via de associação com `SET TRUE`. A verificação precisava agregar as opções das vias, em vez de ler uma linha arbitrária.
- Falha do teste antigo `PapeisDoBancoAplicamPrivilegiosMinimos`: a fixture geral aplica as migrations como `postgres`, portanto as tabelas ficam pertencentes a `postgres`; o script de privilégios, corretamente executado sob `nea_loto_owner`, não pode conceder privilégios em tabelas que não pertencem ao owner. Esse teste antigo não reproduzia o fluxo de implantação previsto.

### 46.2 Correções aplicadas

Na branch `platform/online-foundation`:

- Commit `93c1eea5dc10bdd5d2c789e370e5d34155c00d0f`: teste dedicado passou a usar `NEA_SECURITY_TEST_DATABASE_URL`.
- Commit `45b16969fcc5e944b5da96df3b3e0ce2367d320d`: workflow criou segundo serviço PostgreSQL 18 descartável, isolado do cluster principal, exclusivamente para os testes de segurança e papéis.
- Commit `23c901d5eb1a4ca281e92f0062f40f0b2c6dfb82`: teste passou a verificar as opções de associação agregadas e os logins reais de runtime, audit_reader e migrator.
- Commit `50f4a6f1ac1b57501a3c35890086bf1be8268be5`: removido o teste duplicado que aplicava o script sobre objetos pertencentes a `postgres`; a validação de papéis fica concentrada no cluster isolado, onde as migrations são executadas como `nea_loto_owner`.

### 46.3 Validações

- Run **50627161735** (354): execução com cluster PostgreSQL de segurança separado; ainda usa a versão anterior das asserções e contém o teste antigo, resultado pendente.
- Run **50627234571** (355): execução de referência após isolamento, agregação de associação e remoção do teste duplicado. Resultado pendente.

O teste dedicado agora pretende demonstrar não apenas privilégios consultados nos catálogos, mas conexões efetivas: runtime lê e insere, atualiza apenas a tabela operacional autorizada e não pode alterar a tabela de validação, excluir ou criar objetos; auditor lê mas não insere; migrator não cria objetos diretamente, mas pode assumir owner e criar objetos nessa função.

**Estado:** correções submetidas; aguardar CI 355 antes de aprovar o script. **PRODUCTION: HOLD.**


## 47. Resultado do CI 354 e escopo ampliado do CI 355 — 2026-12-20

### 47.1 CI 354

- Run **50627161735** (354), commit `45b16969fcc5e944b5da96df3b3e0ce2367d320d`.
- Compilações de persistência, API e testes: sucesso.
- Testes PostgreSQL: **51 aprovados, 2 reprovados**.
- O teste dedicado ainda tinha a asserção antiga que lia uma linha arbitrária de `pg_auth_members`, falhando ao não agregar a associação automática do CREATEROLE e a associação adicional com `SET TRUE`.
- O teste antigo na fixture principal também falhou com `permission denied for table bolas_sorteadas`, pois aquela fixture cria os objetos como `postgres`, não como `nea_loto_owner`. A versão de CI 354 ainda continha esse teste duplicado.

### 47.2 Código submetido para CI 355

- Commit `23c901d5eb1a4ca281e92f0062f40f0b2c6dfb82`: consulta de associação passou a agregar `bool_or(inherit_option)`, `bool_or(set_option)` e `bool_or(admin_option)`. O teste agora abre conexões reais como runtime, audit_reader e migrator, com senhas temporárias definidas apenas no cluster descartável.
- Commit `50f4a6f1ac1b57501a3c35890086bf1be8268be5`: removido o teste duplicado que aplicava o script sobre tabelas criadas por `postgres`; a suíte dedicada é a validação do script e dos papéis.

A validação expandida testa:
1. runtime conecta, lê e insere na tabela futura, atualiza uma rodada operacional autorizada, mas não atualiza a tabela de validação, não exclui e não cria tabela;
2. audit_reader conecta e lê, mas não insere;
3. migrator não cria tabela sem assumir owner; após `SET ROLE nea_loto_owner`, consegue criar e remover uma tabela de teste;
4. tabelas criadas depois da configuração recebem os privilégios mínimos por default privileges.

Run **50627234571** (355), no commit `50f4a6f1ac1b57501a3c35890086bf1be8268be5`, está em execução. Ainda não há resultado final. A aprovação depende do término de todos os testes, não apenas das compilações.

**Estado:** CI 354 reprovado e documentado; CI 355 é a validação de referência. **PRODUCTION: HOLD.**


## 48. Falha do CI 355 e ajuste da consulta de privilégios — 2026-12-20

### 48.1 Evidência do CI 355

- Run **50627234571** (355), commit `50f4a6f1ac1b57501a3c35890086bf1be8268be5`.
- Compilações de persistência, API e testes: sucesso.
- Testes PostgreSQL: **51 aprovados, 2 reprovados**.
- O teste dedicado falhou ao consultar privilégios por nome qualificado (`public.rodadas`) usando uma sessão administrativa que, corretamente, não tinha `USAGE` no schema `public`. O erro foi `42501: permission denied for schema public`.
- O segundo erro veio do teste antigo ainda presente no SHA 355; a remoção desse teste ocorreu no commit posterior `50f4a6f1...`, portanto não estava incorporada à execução 355. A consulta do repositório atual confirma que o método e seu helper foram removidos.

### 48.2 Correção submetida

Commit `16063d29446373a9e77aaf7454d97acc463f0bad`:

- Consultas de `has_table_privilege` agora localizam a relação nos catálogos `pg_class`/`pg_namespace` e passam seu OID, evitando exigir `USAGE` no schema apenas para verificar os direitos de outros papéis.
- Consulta de `has_function_privilege` usa o OID obtido em `pg_proc`/`pg_namespace`.
- A suíte dedicada permanece no cluster PostgreSQL de segurança separado.
- O teste antigo que executava o script sobre tabelas de propriedade de `postgres` foi removido do projeto de persistência.

### 48.3 Próxima validação

A execução acionada pelo commit `16063d29446373a9e77aaf7454d97acc463f0bad` deve ser consultada como CI de referência. Só aprovar o script se:
- todas as compilações passarem;
- a suíte PostgreSQL concluir sem falhas;
- runtime, audit_reader e migrator conectarem e respeitarem os direitos esperados;
- o backup/restauração continuar aprovado.

**Estado:** CI 355 reprovado; correção de consulta submetida; nova execução pendente. **PRODUCTION: HOLD.**


## 49. Resultado final do CI 357 — validação de privilégios PostgreSQL 18 — 2026-12-20

### 49.1 Resultado da execução

<badge>SUCCESS</badge>

- Repositório: `alexoaraujo/nea-loro-bingo`.
- Branch: `platform/online-foundation`.
- Run: **357**, ID `50627398738`.
- Commit exato: `16063d29446373a9e77aaf7454d97acc463f0bad`.
- Resultado global: **SUCCESS**.
- Job de compilação e testes: **SUCCESS**.
- Job de backup/restauração PostgreSQL 18: **SUCCESS**.

### 49.2 Testes executados

| Suíte | Aprovados | Reprovados | Ignorados |
|---|---:|---:|---:|
| Persistência / integração PostgreSQL 18 | 52 | 0 | 0 |
| Domínio | 36 | 0 | 0 |
| API HTTP | 18 | 0 | 0 |
| **Total** | **106** | **0** | **0** |

As compilações da persistência, API e projetos de teste registraram **0 warnings e 0 errors**.

### 49.3 Validação de privilégios — resultado confirmado

O teste dedicado executou em um segundo cluster PostgreSQL 18 descartável, separado do cluster da suíte comum. O teste comprovou:

- administrador de teste com `CREATEROLE` e sem `SUPERUSER`;
- criação do papel proprietário pelo administrador e habilitação explícita de `SET ROLE` sem herança permanente;
- execução das migrations como `nea_loto_owner`;
- execução do script de privilégios como administrador não-superusuário;
- runtime conecta, lê e insere; atualiza a tabela operacional autorizada; não atualiza a tabela de validação, não exclui e não cria objetos;
- audit_reader conecta e consulta, mas não insere;
- migrator não cria objetos diretamente; assume `nea_loto_owner` e consegue criar/remover objeto de teste;
- default privileges aplicados a uma tabela criada depois do script.

As mensagens `permission denied` registradas no log do segundo cluster são resultados esperados das tentativas negativas verificadas por asserções; não representam falhas do teste. A suíte terminou com 52/52 aprovações.

### 49.4 Evidências do GitHub Actions

- Artefato de testes: `testes-servidor-dotnet`, ID `17366028525`, SHA-256 `175dd3622c48047c717d58b997daa7af69b5eeb8db0ec1ae4d8653ccf285e155`.
- Artefato backup/restauração: `evidencia-backup-restauracao-postgresql`, ID `17365994440`, SHA-256 `c4cdd8218c52b83ced23af455a02ea55688987544ef4620e651de4bd10648fd1`.

### 49.5 Limites da aprovação

O CI 357 valida o script e os privilégios no modelo de teste PostgreSQL 18 descartável. Não comprova:
- execução no Neon ou equivalência integral de permissões específicas do provedor;
- aplicação de migrations em banco persistente;
- operação de produção, recuperação de dados reais ou RPO/RTO;
- homologação funcional completa, carga ou segurança externa.

Nenhuma conexão foi aberta ao Neon e nenhum banco persistente foi alterado. O script está **validado no cenário descartável do CI**, mas sua aplicação no Neon continua condicionada a plano, credenciais, backup e autorização próprios.

### 49.6 Próxima sequência

1. Atualizar a documentação operacional do script com a exigência de executar pelo administrador que criou o papel owner ou possui `ADMIN OPTION`, e com o uso explícito de `SET ROLE`.
2. Preparar plano de homologação Neon somente leitura/pré-checagem, sem executar DDL até autorização explícita.
3. Continuar a matriz funcional derivada da referência do Sorteio.exe: aquisição/distribuição de cartelas, elegibilidade, marcação automática, apuração simultânea e separação de prêmio/crédito/pagamento.
4. Preservar divergência entre branches; nenhuma integração automática.

**Conclusão:** CI 357 aprovado: **106/106 testes**, zero falhas e zero ignorados; teste de privilégios com administrador não-superusuário aprovado em PostgreSQL 18 descartável; backup/restauração sintéticos aprovados. **PRODUCTION: HOLD.**


## 50. Resultado do CI 361 — bootstrap, migrations e grants com administrador não-superusuário — 2026-12-20

### 50.1 Resultado final

- Run: **361**, ID `50627713176`.
- Branch: `platform/online-foundation`.
- Commit testado: `186f5b7b33a88c0863043ef665d2ed70c6015b29`.
- Resultado global: **SUCCESS**.
- Job de compilação/testes: **SUCCESS**.
- Job de backup/restauração PostgreSQL 18: **SUCCESS**.

### 50.2 Testes e compilação

| Suíte | Aprovados | Falhas | Ignorados |
|---|---:|---:|---:|
| Persistência / integração PostgreSQL 18 | 52 | 0 | 0 |
| Domínio | 36 | 0 | 0 |
| API HTTP | 18 | 0 | 0 |
| **Total** | **106** | **0** | **0** |

Compilações da persistência, API e projetos de testes: **0 warnings e 0 errors**.

### 50.3 Fluxo completo de bootstrap validado

O teste de segurança, em segundo cluster PostgreSQL 18 descartável, executou a sequência completa:

1. Criou administrador de teste com `CREATEROLE`, sem `SUPERUSER`.
2. Criou banco temporário pertencente ao administrador.
3. Executou `00_bootstrap_proprietario_neon.sql` como administrador.
4. Aplicou as migrations 001–019 na ordem numérica, usando a mesma identidade administrativa com `SET ROLE nea_loto_owner`.
5. Executou `01_papeis_e_grants_neon.sql` como administrador, sem `SUPERUSER`.
6. Conectou-se como runtime, audit_reader e migrator e confirmou os privilégios positivos e negativos, inclusive default privileges para tabela criada depois.
7. Removeu banco e papéis temporários.

O resultado confirma que o fluxo de bootstrap e migração não depende de aplicar as migrations como superusuário. Os testes negativos registraram mensagens esperadas de negação de escrita/criação; todas foram verificadas por asserções e a suíte concluiu aprovada.

### 50.4 Artefatos

- Testes: `testes-servidor-dotnet`, ID `17365989243`, SHA-256 `81140578a61f04ddb2c70bf777fdffb8819858aaaeb37462b32e559b25e0000d`.
- Backup/restauração: `evidencia-backup-restauracao-postgresql`, ID `17366249390`, SHA-256 `fba7921860915451649d21d53fdb2ea486a67ddc5ce228dfc1e844468cf56007`.

### 50.5 Limites

A sequência completa está validada no PostgreSQL 18 descartável do CI, sob o modelo de permissões testado. Ainda não está comprovado que o papel administrativo real do Neon tenha exatamente as mesmas permissões para `CREATEROLE`, associação `ADMIN OPTION`, transferência do schema `public` e grants no banco. Nenhuma consulta de alteração foi executada no Neon e nenhum banco persistente foi modificado.

### 50.6 Próximas ações

1. Fazer pré-checagem somente leitura no Neon para identificar papel administrativo, propriedade do banco/schema e permissões disponíveis.
2. Comparar o resultado com os pré-requisitos do guia `GUIA-BOOTSTRAP-E-PRIVILEGIOS-POSTGRESQL.md`.
3. Preparar backup, restauração e plano de reversão específicos do Neon antes de qualquer DDL; aguardar autorização explícita.
4. Continuar matriz funcional do legado e homologação dos fluxos de jogador/operador/administrador.

**Conclusão:** CI 361 aprovado: **106/106 testes**, zero falhas e zero ignorados; bootstrap, migrations sob owner e grants sob administrador CREATEROLE não-superusuário validados em PostgreSQL 18 descartável; backup/restauração sintéticos aprovados. **PRODUCTION: HOLD.**


## 51. Pré-checagem somente leitura do Neon e separação dos papéis — 2026-12-20

### 51.1 Alvo consultado

- Projeto Neon: `nea-loto-bingo-online`.
- Project ID: `red-violet-87288642`.
- Branch padrão: `main`, ID `br-fragrant-bird-b6uvmxao`.
- Banco: `nea_loto_bingo`.
- Versão: PostgreSQL **18.7**.
- Todas as consultas foram de catálogo/inspeção, sem DDL ou DML.

### 51.2 Estado observado

- Usuário efetivo e de sessão: `nea_loto_owner`.
- `nea_loto_owner` existe como LOGIN e proprietário do banco.
- Atributos observados: `rolsuper=false`, `rolcreaterole=true`, `rolcreatedb=true`, `rolreplication=true`, `rolbypassrls=true`, `rolcanlogin=true`, `rolinherit=true`.
- Associação observada: `nea_loto_owner` é membro de `neon_superuser`, com `ADMIN OPTION=false`, `INHERIT=true`, `SET=true`.
- Schema `public`: proprietário `pg_database_owner`; ACL padrão com `USAGE` público e `USAGE/CREATE` para `pg_database_owner`.
- O usuário atual tem `USAGE` e `CREATE` no schema `public`, `CREATE` no banco e associação efetiva a `pg_database_owner`.
- Tabelas de negócio no schema `public`: **0**.
- Não foram encontrados `nea_loto_schema_owner`, `nea_loto_migrator`, `nea_loto_runtime` ou `nea_loto_audit_reader`.

### 51.3 Conflito encontrado e decisão de arquitetura

O modelo anterior usava `nea_loto_owner` como papel de objeto `NOLOGIN`. Isso conflita com o estado real: o Neon já usa esse nome para o administrador/login proprietário do banco, com privilégios elevados do provedor. Renomear, desativar, alterar seus atributos ou reutilizá-lo como runtime poderia interromper acesso administrativo e credenciais existentes.

**Decisão corretiva:** preservar `nea_loto_owner` como administrador do banco e criar `nea_loto_schema_owner NOLOGIN` como proprietário do schema e dos objetos da aplicação. O migrador assume `nea_loto_schema_owner` por `SET ROLE`; runtime e audit_reader não recebem associação ao administrador.

A pré-checagem confirmou que o usuário atual possui os direitos de catálogo necessários para o bootstrap no estado observado, inclusive autoridade efetiva sobre `public`. Isso não é autorização para executar DDL nem comprovação completa de todas as regras específicas do provedor.

### 51.4 Correção no código e estado de validação

Na branch `platform/online-foundation`:
- `00_bootstrap_proprietario_neon.sql` agora cria `nea_loto_schema_owner` e transfere o schema.
- `01_papeis_e_grants_neon.sql` exige `nea_loto_schema_owner`, cria os papéis de aplicação e aplica grants sob `SET ROLE nea_loto_schema_owner`.
- `PapeisNeonPostgreSQLTests.cs` foi ajustado para reproduzir o nome administrativo real `nea_loto_owner` e o proprietário de objetos separado `nea_loto_schema_owner`.

O CI 361 aprovou a versão anterior do modelo de nomes. A alteração de separação dos papéis foi submetida depois e precisa de novo CI antes de ser considerada validada. Não atribuir a aprovação do CI 361 ao código atual sem executar essa nova revisão.

### 51.5 Segurança e próximos passos

1. Executar CI da revisão `nea_loto_schema_owner`; corrigir falhas antes de prosseguir.
2. Repetir inspeção somente leitura no Neon para confirmar o estado imediatamente antes de eventual mudança.
3. Preparar backup/restore específico do Neon e plano de reversão.
4. Não executar `00`, migrations ou `01` no Neon sem autorização explícita.
5. Não alterar `nea_loto_owner`, suas credenciais, atributos ou associação com `neon_superuser`.

**Conclusão:** Neon está vazio em tabelas de negócio e o administrador existente tem permissões de bootstrap observadas. O conflito de nomenclatura foi corrigido no código para separar administrador e proprietário dos objetos. **Nenhuma alteração foi aplicada ao Neon. PRODUCTION: HOLD.**


## 52. Resultado do CI 368 — separação do administrador Neon e proprietário de objetos — 2026-12-20

### 52.1 Resultado final

- Run: **368**, ID `50628053816`.
- Branch: `platform/online-foundation`.
- Commit testado: `7ae6503f2e8ec18d0c238c4b4e85f9ccdfa5c1b2`.
- Resultado global: **SUCCESS**.
- Job de compilação/testes: **SUCCESS**.
- Job de backup/restauração PostgreSQL 18: **SUCCESS**.

### 52.2 Testes

| Suíte | Aprovados | Falhas | Ignorados |
|---|---:|---:|---:|
| Persistência / integração PostgreSQL 18 | 52 | 0 | 0 |
| Domínio | 36 | 0 | 0 |
| API HTTP | 18 | 0 | 0 |
| **Total** | **106** | **0** | **0** |

Compilações: **0 warnings e 0 errors**.

### 52.3 Modelo de nomes atual validado

O teste de segurança agora reproduz o modelo observado no Neon:
- administrador/login do banco: `nea_loto_owner`;
- proprietário de schema/objetos: `nea_loto_schema_owner NOLOGIN`;
- papéis de aplicação: `nea_loto_migrator`, `nea_loto_runtime` e `nea_loto_audit_reader`.

A suíte executou o fluxo completo em cluster PostgreSQL 18 descartável:
1. administrador `nea_loto_owner` com `CREATEROLE`, sem `SUPERUSER`;
2. bootstrap `00_bootstrap_proprietario_neon.sql`;
3. migrations 001–019 sob `SET ROLE nea_loto_schema_owner`;
4. grants finais por `01_papeis_e_grants_neon.sql`;
5. conexões reais e verificações positivas/negativas para runtime, audit_reader e migrator;
6. limpeza do banco e dos papéis temporários.

A validação confirma que o nome administrativo já existente pode ser preservado e separado do papel NOLOGIN que possui os objetos. Não foi alterado o papel real do Neon.

### 52.4 Artefatos

- Testes: `testes-servidor-dotnet`, ID `17366801923`, SHA-256 `36daf11077c1e7129b75271bcbf4803b80a0f5654e149eba03f928f2bf52516c`.
- Backup/restauração: `evidencia-backup-restauracao-postgresql`, ID `17366627347`, SHA-256 `cacf9efe469ecc50322f07b589e148f86347a35273d6731a655f29fafecc7877`.

### 52.5 Limites e continuidade

O modelo de nomes e o fluxo completo passaram em PostgreSQL 18 descartável. O Neon foi apenas inspecionado em leitura; não houve criação de papéis, alteração de schema, migration ou DML. Antes de qualquer aplicação real, repetir pré-checagem somente leitura, confirmar permissões específicas do provedor, preparar backup/restore e obter autorização explícita.

**Conclusão:** CI 368 aprovado: **106/106 testes**, zero falhas/ignorados, compilações sem avisos/erros, bootstrap com nomes compatíveis com o Neon validado em cluster descartável e backup/restauração sintéticos aprovados. **PRODUCTION: HOLD.**


## 53. Governança da branch Neon — observação da pré-checagem — 2026-12-20

A consulta read-only do CI/Neon também mostrou:
- branch padrão `main`, ID `br-fragrant-bird-b6uvmxao`;
- `protected=false`;
- estado `ready`;
- nenhuma tabela de negócio em `public`.

Não alterei a proteção da branch. Antes de qualquer DDL no banco persistente, definir proteção/controle de mudanças no Neon, confirmar backup/restore e registrar a janela autorizada. A ausência de tabelas reduz o risco de dados de negócio existentes, mas não elimina o risco de indisponibilidade, alteração de papéis, privilégios, metadados ou credenciais.

**Estado:** governança Neon pendente; nenhuma alteração realizada. **PRODUCTION: HOLD.**


## 54. Resultado do CI 371 — preservação explícita do administrador Neon — 2026-12-20

### 54.1 Resultado

- Run: **371**, ID `50628233350`.
- Branch: `platform/online-foundation`.
- Commit: `c138e88864355b5e54309fc4b1eb0cf7018be11a`.
- Resultado global: **SUCCESS**.
- Job de compilação/testes: **SUCCESS**.
- Job de backup/restauração PostgreSQL 18: **SUCCESS**.

### 54.2 Testes

| Suíte | Aprovados | Falhas | Ignorados |
|---|---:|---:|---:|
| Persistência / integração PostgreSQL 18 | 52 | 0 | 0 |
| Domínio | 36 | 0 | 0 |
| API HTTP | 18 | 0 | 0 |
| **Total** | **106** | **0** | **0** |

Todas as compilações registraram **0 warnings e 0 errors**.

### 54.3 Novas garantias testadas

Além do fluxo completo já aprovado no CI 368, o CI 371 confirmou explicitamente:

- `nea_loto_owner` permanece LOGIN e CREATEROLE, sem se tornar SUPERUSER;
- `nea_loto_schema_owner` permanece NOLOGIN e sem SUPERUSER;
- runtime, audit_reader e migrator não recebem associação ao administrador `nea_loto_owner`;
- o administrador mantém associação `SET TRUE` ao proprietário de objetos sem herança permanente;
- os direitos efetivos de runtime, auditoria e migrator continuam válidos após a separação.

### 54.4 Artefatos

- Testes: `testes-servidor-dotnet`, ID `17366193970`, SHA-256 `fb021887bdef8f85842008408a2db0e72e6caa0c33f7f6edeea3956d4ea9d45d`.
- Backup/restauração: `evidencia-backup-restauracao-postgresql`, ID `17367365185`, SHA-256 `8b50829150d7e51cf219c0a6b54ff19c7f07d4f8d99ee24edfdc7893d9dd5b74`.

### 54.5 Limites

O CI 371 valida o código atual em PostgreSQL 18 descartável. O papel real `nea_loto_owner` no Neon foi apenas consultado em modo somente leitura; nenhum script, papel, migration ou dado foi alterado no projeto persistente. A aplicação no Neon continua bloqueada até autorização específica, backup/restore e controle de mudanças.

**Conclusão:** CI 371 aprovado: **106/106 testes**, zero falhas/ignorados, compilações sem avisos/erros, preservação do administrador existente e separação do proprietário NOLOGIN comprovadas em cluster descartável. **PRODUCTION: HOLD.**


## 55. Confirmação pós-CI: Neon permaneceu intacto — 2026-12-20

Após os commits de ajuste de nomenclatura e a aprovação do CI 371, foi repetida uma consulta somente leitura ao banco `nea_loto_bingo` na branch Neon `main`.

Resultado:
- usuário atual: `nea_loto_owner`;
- proprietário do banco: `nea_loto_owner`;
- tabelas de negócio em `public`: **0**;
- papéis `nea_loto_schema_owner`, `nea_loto_migrator`, `nea_loto_runtime` e `nea_loto_audit_reader` criados no Neon: **0**;
- `nea_loto_owner` continua LOGIN e CREATEROLE.

Isso confirma que o trabalho de engenharia e os testes foram feitos no GitHub Actions/cluster PostgreSQL descartável, sem aplicar DDL ou DML ao Neon persistente.

**Estado:** Neon inalterado; próximo passo permitido é apenas planejamento e pré-checagem. Aplicação dos scripts continua bloqueada até autorização explícita. **PRODUCTION: HOLD.**


## 56. Matriz de rastreabilidade da referência funcional criada — 2026-12-20

Foi criado `docs/online/MATRIZ-RASTREABILIDADE-REFERENCIA-SORTEIO-LEGADO.md`, indexado no índice PT-BR. A matriz relaciona 22 requisitos funcionais da referência DOCX com arquivos, migrations e testes da branch online.

Principais lacunas confirmadas por inspeção estática:
- agendamento completo de rodadas por data/hora;
- regra de mínimo de dois jogadores;
- compra/reserva/expiração/estorno de cartelas;
- catálogo histórico de 24.000 cartelas;
- modalidades especiais e acumulados;
- cálculo de valores/rateio de prêmios;
- carteira, créditos, saque e pagamento (fora do escopo atual sem autorização);
- homologação E2E multiplataforma;
- backup/restauração do schema completo e RPO/RTO.

A matriz diferencia o que está implementado/testado do que está parcial, não implementado, fora de escopo ou pendente de confirmação. Não converter automaticamente regras históricas em requisitos online sem evidência do legado ou decisão formal.

**Estado:** matriz criada; lacunas priorizadas para próxima fase. **PRODUCTION: HOLD.**



## 57. Regras funcionais confirmadas pelo responsável — 2026-12-20

As regras abaixo foram definidas expressamente para o NEA Loto Bingo e substituem as hipóteses anteriores. São requisitos aprovados para implementação; ainda não significam que o código esteja pronto ou homologado.

### 57.1 Participação mínima

- Cada rodada exige **no mínimo 2 jogadores distintos e ativos**.
- A validação deve ocorrer no servidor, dentro da transição que abre/inicia a rodada, sob bloqueio transacional da rodada, para impedir corrida entre associação/revogação e início.
- Com zero ou um participante ativo, a rodada não pode passar para o estado de início/sorteio.
- A validação deve contar participantes distintos, não quantidade de cartelas.
- Testar 0, 1, 2 e múltiplas participações; duas cartelas do mesmo usuário continuam contando como um jogador.
- O bloqueio deve ser aplicado no banco e no domínio/API, sem confiar no cliente.

### 57.2 Agendamento

- **Agendamento de rodadas: habilitado.**
- A implementação deverá persistir data/hora programada em UTC, preservar o fuso informado para apresentação, validar conflitos e registrar criação/alteração/cancelamento em eventos auditáveis.
- A execução agendada deverá ser idempotente e não poderá iniciar rodada com menos de dois jogadores ativos.
- Não foi definida recorrência automática; não presumir repetição diária/semanal.
- O agendador não poderá publicar bola antes da transição autorizada e persistida da rodada.

### 57.3 Premiação aprovada

- **Linha:** prêmio para quem completar primeiro uma linha horizontal inteira.
- **Bingo:** prêmio principal para quem preencher toda a cartela.
- **Acumulado:** prêmio extra devido exclusivamente quando o Bingo ocorrer até a 40ª bola, inclusive.
- Se o Bingo ocorrer a partir da 41ª bola, o acumulado não será pago naquela rodada e deverá permanecer registrado como saldo acumulado para a rodada seguinte.
- A apuração do corte deve usar a sequência persistida da bola que completou o padrão, nunca relógio do cliente.
- A regra anterior de duas linhas não foi confirmada como prêmio separado; não apresentá-la como prêmio oficial sem nova decisão.

### 57.4 Empates e rateio

- Se dois ou mais jogadores completarem Linha, Bingo ou a condição de Acumulado na mesma bola, todos serão vencedores daquela categoria.
- O valor correspondente à categoria será dividido em partes iguais pelo número de vencedores elegíveis no mesmo corte.
- O rateio deve ser calculado e persistido de forma atômica, com precisão decimal definida, sem arredondamento silencioso e com registro de eventual resíduo técnico.
- Um empate em uma categoria não altera a apuração independente das demais categorias.
- Impedir duplicidade de pagamento/lançamento por reprocessamento, usando chave idempotente por rodada, categoria e vencedor.

### 57.5 Limites ainda abertos

A regra de premiação está definida quanto à elegibilidade e ao empate, mas ainda não define:
- valores nominais ou pontuação de Linha e Bingo;
- valor inicial do acumulado e forma de incremento entre rodadas;
- política de arredondamento/unidade mínima e destino de eventual resíduo;
- se o prêmio é pontuação simbólica, crédito interno sem conversão ou outro benefício não monetário.

Até decisão específica, implementar contratos e apuração de elegibilidade desacoplados de liquidação. Não criar carteira, saque, cobrança, pagamento ou dinheiro real. Qualquer valor persistido deverá ser claramente tipado e configurável, nunca inferido de dados do legado.

### 57.6 Estado da implementação

Na revisão do código da branch `platform/online-foundation` no commit `c138e88864355b5e54309fc4b1eb0cf7018be11a`, foram identificados estágios `UMA_LINHA`, `DUAS_LINHAS` e `CARTELA_CHEIA`; não foi identificada a aplicação das regras confirmadas de mínimo de dois participantes, agendamento completo ou acumulado até a 40ª bola com rateio. Portanto, estes itens permanecem **aprovados como requisito e pendentes de implementação/teste**.

**Próxima execução:** implementar primeiro a regra de mínimo de participantes com teste concorrente; em seguida, persistência/agendador idempotente; depois, revisão do modelo de premiações para Linha, Bingo e Acumulado. Executar CI após cada conjunto e registrar resultados reais. Não aplicar migrations no Neon persistente sem autorização específica. **PRODUCTION: HOLD.**


## 58. Implementação inicial do mínimo de jogadores — 2026-12-20

Foi implementada na branch `platform/online-foundation` a primeira proteção executável da regra aprovada de dois jogadores:

- commit `8853a72928f417137249931bfda303a08e8fe7b4`: antes de transicionar para `SORTEANDO`, o repositório conta `COUNT(DISTINCT usuario_sub)` com participação não revogada; menos de dois bloqueia a operação;
- commit `d8b4c10190e38c11f4d6528689ae86d81f360447`: `RevogarAsync` passou a bloquear a linha da rodada e executar a revogação em transação, serializando-a com a transição de início;
- commit `0c206e54703f30cc99e1ee2964cd71b4c14c8700`: adicionados testes PostgreSQL para zero, um e dois jogadores e para exclusão de participante revogado da contagem.

A associação de participante já bloqueava a linha da rodada; com a alteração de revogação, as três operações relevantes (associar, revogar e iniciar sorteio) usam o mesmo bloqueio de rodada.

### Validação CI

- Run 375, ID `50631331708`, commit `0c206e54703f30cc99e1ee2964cd71b4c14c8700`.
- Job de backup/restauração PostgreSQL 18: **SUCCESS**.
- Job de compilação/testes: **SUCCESS**.
- Persistência/PostgreSQL: **54 aprovados, 0 falhas, 0 ignorados**.
- Domínio: **36 aprovados, 0 falhas, 0 ignorados**.
- API HTTP: **18 aprovados, 0 falhas, 0 ignorados**.
- Total: **108/108**, zero falhas e zero ignorados.
- Compilação da persistência, API e projetos de teste: concluída com sucesso.

Artefatos:
- Testes: ID `17367998797`, SHA-256 `5de070af0458e38a4151e5f3fce34ae6793abc48f7ecb9930000ba28b7901f96`.
- Backup/restauração: ID `17367619933`, SHA-256 `e68091a4eb8e711c78b3c6a0ffdbcd7944efd84228c9ebf00d03fa46193af43a`.

**Conclusão:** o mínimo de dois participantes distintos e ativos está implementado e passou nos testes do CI 375. Ainda falta um teste de concorrência distribuída específico para corrida simultânea entre associação/revogação/início; manter essa ampliação como pendência. Não aplicar migrations nem executar DDL/DML no Neon persistente. **PRODUCTION: HOLD.**


## 10. Atualização documental — especificação de premiação (20/12/2026)

Foi criada a referência `docs/online/ESPECIFICACAO-FUNCIONAL-TECNICA-PREMIACAO.md`, que consolida a sequência Uma Linha, Duas Linhas e Cartela Cheia, o Acumulado Extra até a 40ª bola, simultaneidade, elegibilidade, arquitetura financeira e critérios PR-001 a PR-020. Os parâmetros comerciais e o rateio definitivo continuam pendentes; esta atualização não autoriza movimentação financeira real nem altera o estado **PRODUCTION: HOLD**.


## 11. Atualização normativa — regulamento de premiações v1.1 (20/12/2026)

Referência: `docs/online/ESPECIFICACAO-FUNCIONAL-TECNICA-PREMIACAO.md`, Adendo Normativo 1.1.

Novas faixas incluídas:
- Quadra (quatro cantos), com mapeamento geométrico 3×5/3×9 ainda bloqueante para homologação.
- Bingo Consolação: primeira cartela cheia posterior ao corte do Bingo principal; cartelas vencedoras do principal são excluídas somente da Consolação.
- Acumulado/Top Bola: exclusivo dos vencedores do Bingo principal, condicionado ao limite configurado (40 por referência); Consolação não habilita Top Bola.
- Empates em todas as faixas: todos os vencedores na mesma bola são reconhecidos e dividem integralmente o valor da faixa.

Unidade de rateio por jogador distinto confirmada pelo regulamento; falta implementar e testar. Permanecem pendentes distribuição de resíduos monetários e destino da Consolação sem vencedor. A especificação não autoriza pagamentos reais. Production permanece HOLD.


### Lacunas de implementação verificadas no código (20/12/2026)

A inspeção READ-ONLY da branch `development` encontrou:
- `AvaliadorPremiacaoTradicional.cs` percorre o enum/catálogo de etapas existentes; não foi observada avaliação de Quadra ou estado especial de Consolação.
- `ApuradorTradicional.cs` identifica ganhadores por etapa no corte, mas depende do catálogo atual.
- `ApuradorTradicionalPostgreSQL.cs` cria somente `UMA_LINHA`, `DUAS_LINHAS` e `CARTELA_CHEIA`; não há fluxo observado para excluir cartões do Bingo principal e continuar apurando Consolação.
- `007_apuracao_tradicional.sql` restringe `etapa_codigo` às três etapas atuais e `ordem` entre 1 e 3. A evolução requer migration aditiva/compatível; não editar migration já aplicada nem apagar dados.
- A regra Top Bola não está implementada como elegibilidade financeira derivada do Bingo principal.
- Não foi comprovado livro financeiro, rateio ou pagamento implementado por esta inspeção.

A implementação deve ser feita em migration nova, preservando registros e identificadores já existentes. Não alterar nem executar migrations contra o banco legado. Antes de aplicar no Neon novo, inspecionar schema real, histórico de migrations e constraints; executar em transação e validar rollback/recuperação em ambiente controlado.

Critérios novos de aceite: PR-021 a PR-034 do Adendo Normativo 1.1. PR-022 permanece bloqueado até decisão explícita sobre os quatro números de canto em 3×9. Rateio financeiro não deve ser ativado até implementar unidade por jogador distinto e política determinística de centavos.


## Atualização de decisão — premiações padrão e especiais por rodada (20/12/2026)

Decisão funcional mais recente, prevalecente sobre hipóteses anteriores:

- **Padrão obrigatório em toda rodada:** Linha, Bingo principal e Acumulado.
- **Especiais opcionais por rodada previamente determinada:** Quadra, Dupla-Linha e Bingo Consolação. Só entram na apuração se forem selecionadas e persistidas antes da primeira bola; configuração imutável depois do início.
- **Quadra aprovada:** quatro números são o primeiro e o último números ocupados da primeira linha e o primeiro e o último números ocupados da terceira linha da cartela lógica. A regra independe da apresentação 3×5/3×9; espaços vazios nunca contam como cantos.
- **Dupla-Linha:** duas linhas horizontais completas; “Duplo Loto” não pode gerar etapa/pagamento duplicado e, se mantido, será apenas alias.
- **Bingo Consolação:** somente se habilitado; ocorre após o Bingo principal, excluindo da Consolação as cartelas que venceram o Bingo principal, sem excluir outras cartelas do mesmo jogador.
- **Acumulado/Top Bola:** permanece padrão e vinculado ao Bingo principal, com limite atual de referência de 40 bolas inclusive; Consolação não habilita acumulado.

### Impacto técnico e pendências

1. Corrigir o catálogo/configuração para distinguir etapas padrão de modalidades especiais opcionais por rodada.
2. Persistir a configuração e versão das etapas na rodada, congelando-a antes do sorteio.
3. Implementar o avaliador de Quadra pelas quatro posições lógicas aprovadas e cobrir formatos 3×5 e 3×9.
4. Implementar Dupla-Linha como etapa especial ativável, sem duplicidade de alias.
5. Implementar o fluxo de Consolação condicional à configuração, com continuidade do sorteio somente quando habilitada.
6. Garantir que o encerramento considere apenas etapas habilitadas; etapa especial desabilitada não pode bloquear a rodada.
7. Criar migration aditiva e compatível; não editar migrations aplicadas, não apagar registros e não tocar no banco legado.
8. Criar e executar os testes de aceite PR-035 a PR-043. Nenhum teste foi executado por esta atualização documental.

**Estado:** decisão funcional confirmada; implementação e testes pendentes. Banco Neon persistente sem alterações. **PRODUCTION: HOLD.**


## Atualização de execução — CI 392 e segunda entrega integrada (20/12/2026)

### Entrega concluída e validada

PR #3 foi integrado à branch `platform/online-foundation`, commit `ce611669ce4c4bceeeeb0132d421a910963fe35d`. O CI 392 validou o commit de cabeça da PR `9cb7b2593d3d23171b909f9ff3fe9ce54498800d`.

| Validação | Resultado |
|---|---:|
| Persistência PostgreSQL | 59/59 |
| Domínio | 41/41 |
| API HTTP | 18/18 |
| **Total** | **118/118** |
| Falhas / ignorados | **0 / 0** |
| Warnings / errors de build | **0 / 0** |
| Backup/restauração PostgreSQL 18 | SUCCESS |

Implementado:
- Migration 020 aditiva, após a sequência histórica 001–019.
- Configuração de modalidades especiais por rodada, persistida e congelada na primeira bola.
- Linha e Bingo principal padrão; Quadra e Dupla-Linha opcionais.
- Quadra com os quatro cantos lógicos aprovados, equivalente em 3×5 e 3×9.
- Bingo Consolação no corte da bola imediatamente posterior ao Bingo principal, excluindo somente as cartelas que venceram o Bingo principal.
- Continuidade da rodada até resolução da Consolação, quando habilitada.
- Endpoint de operador `PUT /api/v1/rodadas/{rodadaId}/premiacao`.
- Testes de integração para configuração, congelamento, Quadra simultânea e Consolação.

### Pendências técnicas atualizadas

1. Implementar histórico de saldo acumulado transportado entre rodadas, sem presumir valor inicial ou contribuição.
2. Definir e implementar rateio financeiro por jogador distinto, mantendo todas as cartelas vencedoras como evidência.
3. Definir regra determinística de centavos/resíduos e reconciliação.
4. Completar testes temporais da Consolação, incluindo recuperação após reinício e idempotência do processamento da bola seguinte.
5. Integrar o painel público ao WebSocket e validar reconexão/cursor de eventos (atualmente a tela consulta periodicamente).
6. Executar homologação integrada com Neon novo, WebSocket, reconexão, segurança e recuperação.
7. Não aplicar as migrations 020 e 021 ao Neon persistente até pré-checagem, backup/restore e autorização explícita.

**Importante:** a migration 020 foi validada apenas em PostgreSQL 18 descartável no CI. Neon persistente e banco legado continuam sem alterações. Não há liquidação financeira habilitada. **PRODUCTION: HOLD.**


## Atualização — PR #4 e PR #5 integrados; CI 398 e 400 aprovados (20/12/2026)

### Acumulado/Top Bola implementado

A migration 021 registra o resultado auditável por rodada:
- `ELEGIVEL`: Bingo principal até a 40ª bola, inclusive.
- `PRESERVADO`: Bingo principal depois da 40ª bola.
- `SEM_BINGO`: rodada esgotou 90 bolas sem Bingo principal.

São persistidos bola/sequência, limite fixo 40, cartelas vencedoras e jogadores distintos. O evento de auditoria e a outbox são gravados na mesma transação. O resultado deriva somente de `CARTELA_CHEIA`; Consolação não concede nem altera Top Bola.

**Ajuste de escopo:** o limite foi temporariamente exposto como configurável durante o desenvolvimento. PR #5 removeu essa possibilidade antes da integração. A regra vigente continua fixa em 40 bolas; operador não pode alterá-la.

### Evidências

- PR #4 integrado: `2a3b73cd0e20b16d976755bd331c608fd232d4d6`; CI 398, run `50640194459`: 124/124 testes, zero falhas/ignorados, builds sem avisos/erros e backup/restauração PostgreSQL 18 aprovados.
- PR #5 integrado: `472dcb392a9b43fb8603b8971e6d7d868d19f95a`; CI 400, run `50640527178`: 123/123 testes, zero falhas/ignorados, builds sem avisos/erros e backup/restauração PostgreSQL 18 aprovados.

### Pendências atuais

1. Livro-razão/histórico de saldo acumulado transportado entre rodadas.
2. Política de contribuição por rodada e saldo inicial, ainda sem valores aprovados.
3. Rateio monetário por jogador distinto, preservando a lista de cartelas vencedoras.
4. Política determinística de arredondamento, resíduos e reconciliação.
5. Exposição dos resultados no painel administrativo e público.
6. Recuperação após reinício e testes de idempotência temporal da Consolação e do acumulado.
7. Homologação integrada no Neon novo, WebSocket, reconexão, segurança, backup/restore e multiplataforma.
8. Pré-checagem, backup/restore e autorização explícita antes de aplicar migrations 020/021 no Neon persistente.

**Não implementado:** saldo monetário, carteira, crédito, pagamento, compra ou saque. Nenhum valor financeiro foi inferido. Banco legado permanece intocado. **PRODUCTION: HOLD.**


## Atualização — PR #6 integrado; painéis exibem Acumulado/Top Bola (20/12/2026)

### Entrega validada

PR #6 integrado à `platform/online-foundation`, merge commit `bf9f8d25dd2d6383b160f0482a156f7682a8b15d`.

- Consulta autenticada de premiações retorna etapas e resultado do Acumulado.
- Painel público apresenta o Acumulado como prêmio padrão antes da apuração e exibe o resultado após sua persistência.
- Estados ELEGIVEL/PRESERVADO/SEM_BINGO, bola, limite fixo 40, quantidade de cartelas e jogadores distintos.
- Nenhum nome, identificador ou dado pessoal é exposto pelo resultado do Acumulado.
- Quadra e Bingo Consolação aparecem com rótulos de apresentação.

### Evidências

- CI servidor run 402, ID `50641057580`: 63/63 persistência, 42/42 domínio, 18/18 API; 123/123; zero falhas/ignorados; builds sem warnings/errors; backup/restauração SUCCESS.
- Web React run 65, ID `50641057602`: testes e build SUCCESS.

### Pendências atualizadas

1. Executar teste de reinício real do processo/contêiner, falha abrupta e recuperação com banco persistido; o teste atual usa nova instância de repositório.
2. Integrar o painel público ao WebSocket; a atualização atual é periódica.
3. Testar sincronização por cursor de eventos, desconexão e reconexão.
4. Implementar livro-razão/histórico de saldo acumulado, somente após definição de saldo inicial e contribuições.
5. Definir rateio financeiro por jogador distinto e política determinística de centavos/resíduos.
6. Homologação integrada no Neon novo, segurança, backup/restore e multiplataforma.
7. Aplicar migrations 020/021 somente após pré-checagem, backup/restore e autorização explícita.

**Estado:** elegibilidade do Acumulado persistida e exibida; nenhuma liquidação financeira. **PRODUCTION: HOLD.**


## Atualização — PR #7 integrado; recuperação lógica e idempotência testadas (20/12/2026)

- PR #7 integrado; merge commit `255fbc45da42cc138802dd56c8016820af7bd5bc`.
- CI 404, run `50641421366`: persistência 64/64, domínio 42/42, HTTP 19/19; total 125/125, zero falhas/ignorados, builds sem warnings/errors e backup/restauração PostgreSQL 18 SUCCESS.
- Nova instância do repositório retomou a Consolação depois do Bingo principal.
- Reprocessamento da bola com a mesma chave não duplicou ganhadores.
- Bingo principal na bola 90 encerrou Consolação como SEM_GANHADOR e preservou o Acumulado.
- Jogador não autorizado recebeu 403 ao tentar configurar modalidades especiais.

O teste de reinício usa nova instância de repositório no mesmo banco descartável. Ainda falta simular encerramento abrupto e reinício real do processo/contêiner, além de validar WebSocket e reconexão.

**Pendências:** WebSocket do painel, cursor de eventos, desconexão/reconexão, livro-razão e política financeira, homologação integrada. **PRODUCTION: HOLD.**


## Atualização — PR #8 integrado; Hub público SignalR (20/12/2026)

PR #8 integrado à `platform/online-foundation`, merge commit `d26ef1fdd14845f253771e16ea42cf06a99fb896`.

Implementado:
- Hub anônimo dedicado `/hubs/painel-publico`.
- Inscrição autorizada pelo servidor somente para rodadas em salas PUBLICA.
- Notificações filtradas por whitelist e sem conteúdo de jogador/PII.
- Painel React com reconexão automática, reinscrição e recarga HTTP do estado.
- Polling HTTP de contingência reduzido para 15 segundos.
- Hub privado continua autenticado.

Evidências:
- CI 406, run `50642048559`: 64 persistência + 42 domínio + 20 HTTP = 126/126; zero falhas/ignorados, builds sem warnings/errors e backup/restauração PostgreSQL 18 SUCCESS.
- Web React run 67, ID `50642048576`: testes e build SUCCESS.

**Ainda não homologado:** entrega SignalR E2E com cliente real, autorização negativa para sala privada, deduplicação de notificações, cursor, desconexão/reconexão e reinício abrupto. O teste de negociação anônima não substitui esses cenários.

**Pendências restantes:** E2E SignalR; livro-razão e política financeira; homologação Neon novo; segurança, backup/restore e multiplataforma. **PRODUCTION: HOLD.**


## Atualização — PR #9 e PR #10 integrados; WebSocket real validado (20/12/2026)

### PR #9 — cliente SignalR e isolamento
- Merge commit `bcaca82a495ce2ebad19beeb0d936c1c13cb4a51`.
- CI 409: 64 persistência + 42 domínio + 22 HTTP = 128/128; zero falhas/ignorados, builds 0 warnings/0 errors e backup/restauração SUCCESS.
- Cliente SignalR Long Polling recebeu notificação de grupo público; inscrição não autorizada foi rejeitada.

### PR #10 — WebSocket real
- Merge commit `3365932b8053b6f284ac935d9dd3c6099b1320bc`.
- CI 412: 64 persistência + 42 domínio + 23 HTTP = 129/129; zero falhas/ignorados, builds 0 warnings/0 errors e backup/restauração SUCCESS.
- Kestrel real, porta efêmera e cliente configurado somente com WebSockets; notificação chegou ao grupo inscrito sem fallback Long Polling.

### Segurança
O CI identificou dependência SignalR Client 10.0.0 vulnerável ao CVE-2026-70159 / GHSA-334f-vvp4-7g6p. O pacote foi atualizado para 10.0.13, versão corrigida, e o alerta desapareceu nos builds subsequentes. A correção está no pacote de testes que contém o cliente SignalR.

### Pendências atuais
1. Testar o fluxo completo da Outbox até o publicador e o grupo SignalR.
2. Provar por teste que eventos de sala privada nunca são enviados ao grupo público.
3. Testar queda abrupta, reconexão automática, reinscrição e cursor de eventos.
4. Livro-razão/histórico do Acumulado, após decisão de saldo inicial e contribuições.
5. Rateio por jogador distinto e regra determinística de centavos/resíduos.
6. Homologação integrada no Neon novo, segurança, backup/restore e multiplataforma.
7. Aplicação de migrations 020/021 somente com pré-checagem, backup/restore e autorização explícita.

**Estado:** Hub público, grupo e transporte WebSocket real testados; ciclo Outbox completo ainda pendente. Nenhuma alteração no Neon persistente. **PRODUCTION: HOLD.**


## Atualização — PR #11 integrado; configuração de premiações especiais no operador (20/12/2026)

PR #11 integrado; merge commit `b0b163f27e70460f0a0fe233778d38dea444bf65`.

- Operador consulta configuração e estado de congelamento.
- Interface possui opções Quadra, Dupla-Linha e Bingo Consolação.
- Linha, Bingo e Acumulado são informados como padrões; limite do Acumulado permanece 40.
- Modalidades especiais começam desabilitadas e só podem ser salvas antes do início.
- UI bloqueia controles após início/congelamento; servidor mantém a validação.
- Jogador não pode consultar nem alterar configuração administrativa.

Evidências:
- CI 415, run `50643660992`: 64 persistência + 42 domínio + 24 HTTP = 130/130, zero falhas/ignorados, builds sem warnings/errors, backup/restauração SUCCESS.
- Web React run 70, ID `50643761863`: testes e build SUCCESS.

**Pendências:** homologação funcional com operador real; ciclo Outbox/SignalR completo e isolamento de sala privada; reconexão/cursor; livro-razão e políticas financeiras; homologação Neon novo; aplicação das migrations 020/021 somente após autorização e backup/restore. **PRODUCTION: HOLD.**


## Atualização — PR #12 integrado; whitelist pública validada (20/12/2026)

PR #12 integrado; merge commit `6706afd4b7c5b5cfdff21241f72a56ae8a866217`.

A whitelist central do painel público permite somente bola sorteada, etapa concluída, resultado do Acumulado, alteração de estado e encerramento. Eventos de marcação manual, autenticação e auditoria administrativa não são enviados ao canal público.

**CI 417**, run `50643994138`: 64 persistência + 42 domínio + 32 HTTP = **138/138**, zero falhas/ignorados, builds sem warnings/errors e backup/restauração PostgreSQL 18 SUCCESS.

**Pendência crítica restante:** teste integrado completo com Outbox real, rodada pública e privada, publicador e cliente SignalR, comprovando que nenhum evento privado chega ao grupo público. Também faltam queda abrupta, reconexão/cursor e homologação operacional/financeira. **PRODUCTION: HOLD.**


## Atualização — PR #13 integrado; fluxo público Outbox → WebSocket comprovado (20/12/2026)

PR #13 integrado; merge commit `7a77f35d2610cf277ecfd72c3587ff9d9f164d61`.

Foi executado teste integrado com PostgreSQL 18 descartável, Kestrel, `PublicadorOutboxSignalR` real e cliente SignalR exclusivamente WebSocket. A bola sorteada gerou Outbox; o publicador reservou e validou a sala pública; o cliente recebeu a notificação mínima; a mensagem foi marcada como publicada.

CI 419, run `50644558591`: 65 persistência + 42 domínio + 32 HTTP = **139/139**, zero falhas/ignorados, builds 0 warnings/0 errors e backup/restauração PostgreSQL 18 SUCCESS.

**Pendência:** cenário negativo integrado de rodada privada com prova de ausência de broadcast, além de queda abrupta, reconexão/cursor. Demais pendências financeiras e homologação Neon permanecem. **PRODUCTION: HOLD.**


## Atualização — PR #14 integrado; isolamento de sala privada comprovado (20/12/2026)

PR #14 integrado; merge commit `431e70d85b5335f20819dc20033d04622b362797`.

O teste integrado criou evento Outbox real para rodada PRIVADA, inseriu artificialmente o cliente no grupo SignalR correspondente e comprovou que o publicador não envia a notificação ao canal público. O evento foi processado na fila sem exposição ao painel público.

CI 423, run `50645284684`: 65 persistência + 42 domínio + 32 HTTP = **139/139**, zero falhas/ignorados, builds 0 warnings/0 errors e backup/restauração PostgreSQL 18 SUCCESS.

**Pendências atuais:** falha abrupta/reconexão/cursor; homologação operacional da configuração especial e agendamento; políticas e livro-razão financeiros; homologação Neon novo; backup/restore e multiplataforma. **PRODUCTION: HOLD.**


## Atualização — PR #15 integrado; reconexão após reinício validada (20/12/2026)

PR #15 integrado; merge commit `4f1a8ad9c7176c02eb91e7ea23d6062eafbb2d87`.

Teste Kestrel real encerra/descarta o primeiro host, inicia outro na mesma porta e comprova que o cliente SignalR WebSocket:
- reconecta automaticamente;
- reinscreve-se no grupo público;
- recebe notificação emitida pelo novo host.

CI 425, run `50645582264`: 65 persistência + 42 domínio + 33 HTTP = **140/140**, zero falhas/ignorados, builds 0 warnings/0 errors e backup/restauração PostgreSQL 18 SUCCESS.

**Pendência reduzida:** kill abrupto de processo/contêiner e recuperação do estado de negócio por endpoint/cursor após mensagens perdidas. **PRODUCTION: HOLD.**


## Atualização — CI 426 e especificação do agendamento (20/12/2026)

- Branch de implementação: `platform/online-foundation`.
- Commit verificado: `4f1a8ad9c7176c02eb91e7ea23d6062eafbb2d87`.
- CI 426, run `50645795936`: persistência 65/65, domínio 42/42, API HTTP 33/33 — **140/140**, zero falhas/ignorados.
- Compilações sem warnings/errors.
- Backup e restauração PostgreSQL 18 descartável: SUCCESS.
- Teste de reconexão SignalR após reinício de host: cliente reconecta, reinscreve no grupo e recebe evento do novo host.
- Teste integrado anterior comprova isolamento do canal público para eventos de rodadas privadas.

### Agendamento

O requisito de agendamento foi confirmado. Foi criada a especificação `ESPECIFICACAO-AGENDAMENTO-DE-RODADAS.md` na branch `development`.

Adotado como padrão seguro inicial: o horário agendado abre a rodada para participação; não inicia automaticamente o sorteio nem publica bola. O operador continua responsável pelo início explícito, e a transição para `SORTEANDO` exige dois jogadores distintos e ativos.

**Implementação ainda pendente:** migration aditiva, repositório transacional com lease/concorrência, trabalhador recuperável, rotas, interface e testes de reinício/duas instâncias. Não declarar agendamento operacional antes desses itens.

**Limites não definidos:** recorrência, calendário, tolerância de atraso, notificações e início automático do sorteio. Não presumir essas funcionalidades.

**Estado do ambiente:** Neon persistente sem alterações; Production HOLD.

 
## Atualização — implementação inicial do agendamento (20/12/2026)

Branch de código: `platform/online-foundation`. Commit atual desta etapa: `8fbc514e9288b393715b3f8e90e81eebb9e6adbb`.

Implementado: migration 022 aditiva; histórico imutável de eventos; repositório PostgreSQL; reserva concorrente `SKIP LOCKED` com lease; trabalhador recuperável; API autenticada criar/consultar/reagendar/cancelar; validação de data/hora com fuso explícito; testes de integração para ciclo de vida, duas instâncias e abertura sem sortear bola.

Resultados reais:
- CI dos commits intermediários da migration/repositório/worker/API: runs `50656231185`, `50656272712`, `50656287325`, `50656308083` e `50656318191` concluídos com sucesso.
- CI `50656362595`: falhou 1 dos 68 testes PostgreSQL. A investigação identificou defeito real de conversão: `ExecuteScalarAsync` entregou `DateTime` para o campo `TIMESTAMPTZ`, enquanto o código tentava cast direto para `DateTimeOffset`. A rodada era aberta, mas o agendamento não finalizava; a tentativa de registrar falha também era impedida pelo mesmo cast. O build compilou sem warnings/errors.
- O trabalhador foi refatorado para expor ciclo finito reutilizável por testes determinísticos.
- O repositório passou a converter explicitamente `DateTime` UTC e `DateTimeOffset`, além de limitar a mensagem de falha a 2.000 caracteres.
- CI da correção do cast `50657153803`, SHA `8fbc514e9288b393715b3f8e90e81eebb9e6adbb`: **aguardando execução/conclusão**. A aprovação final permanece pendente.

Pendências da implementação:
1. Confirmar CI final após correção do teste.
2. Testar lease expirado/reinício entre abertura e confirmação final.
3. Testar reagendamento e cancelamento concorrentes com reserva do trabalhador.
4. Testar execução concorrente em múltiplas instâncias e falha transitória.
5. Criar listagem paginada de agendamentos por intervalo/estado.
6. Concluir a listagem geral de agendamentos por período/estado e paginação; adicionar testes E2E de navegador e homologar os controles já incluídos no PainelOperador.
7. Homologar fusos/horário de verão e UX em navegadores/dispositivos.
8. Rever política de permissões da migration 022 no banco-alvo antes de qualquer aplicação persistente.

Neon persistente sem alterações; migration 022 somente em PostgreSQL descartável do CI. Branches não integradas. **PRODUCTION: HOLD.**


### Atualização da interface do operador — 20/12/2026

- O PainelOperador já permite criar, consultar, reagendar e cancelar agendamentos por rodada.
- Horário digitado localmente é convertido para ISO 8601 UTC; agendamento consultado é exibido e preenchido no fuso local do navegador.
- CI Web `50657035048`, commit `944fd0fe92eeb7e54bda80fb6b880ce568f229f8`: 8/8 testes web aprovados e build Vite aprovado.
- Pendente: E2E de navegador para criar/reagendar/cancelar, validação de fuso/horário de verão e listagem geral paginada.


## Atualização de revisão técnica — 20/12/2026 (commit de código 8fbc514e)

### Requisitos confirmados e implementação verificada
- Mínimo de dois jogadores: a transição para SORTEANDO conta participantes distintos com participação não revogada e rejeita zero ou um. Testes de integração cobrem zero, um, dois e participante revogado.
- Agendamento: a implementação inicial está na branch platform/online-foundation: migration 022, persistência com FOR UPDATE SKIP LOCKED e lease, trabalhador de abertura, rotas de operador e controles no PainelOperador. O agendamento abre a rodada, mas não inicia o sorteio.
- Acumulado: a migration 021 e o código persistem o resultado por rodada como ELEGIVEL (Bingo até a 40ª bola, inclusive), PRESERVADO (Bingo após a 40ª) ou SEM_BINGO (sem Bingo até a bola 90). Há testes de fronteira para 39, 40 e 41 e de empate no Bingo principal.
- Empates: a apuração persiste todas as cartelas/jogadores que completam a mesma etapa no mesmo corte. O teste de empate no Bingo principal também verifica que todos aparecem no resultado do Acumulado.

### Limites e pendências que não devem ser mascarados
- O registro PRESERVADO é uma evidência imutável do resultado da rodada; ainda não é um livro-razão que transporte valor/saldo para a próxima rodada.
- A migration 021 declara expressamente que registra elegibilidade, não valor financeiro nem pagamento. Saldo inicial, contribuição por rodada, unidade de rateio (por jogador ou cartela), precisão, arredondamento e destino de resíduos continuam sem decisão. Não implementar nem simular liquidação financeira antes dessas definições.
- Os ganhadores simultâneos são reconhecidos, mas não há valor monetário configurado para calcular divisão igualitária. O rateio financeiro permanece pendente.
- O mínimo de dois conta participantes ativos; a regra ainda não exige que cada participante tenha ao menos uma cartela ativa. Validar essa política antes de alterar o critério.
- A execução CI 50657153803 tinha backup/restauração PostgreSQL 18 concluídos com sucesso e etapa de testes de integração ainda em execução na última consulta. Não declarar o pipeline completo aprovado enquanto os demais passos não terminarem.
- O CI web 50657035048 concluiu com sucesso (8/8 testes e build TypeScript/Vite); isso não substitui E2E de navegador do agendamento.

Production permanece HOLD. Nenhuma migration foi aplicada ao Neon persistente nesta revisão.


### Complemento da revisão — isolamento dos testes do agendador

- Commit `d5b7e0d3342fa79337bf14d14132b0c28a9692c1`: corrigido teste concorrente que atualizava todos os agendamentos do banco de integração; agora altera somente as duas rodadas criadas pelo próprio teste.
- Adicionado teste de recuperação após queda do trabalhador: reserva em estado PROCESSANDO com lease expirado deve ser retomada por outra instância e incrementar o contador de tentativas.
- Commit `58be1600a071a35f03b633b3dc098a31e177492e`: etapa de integração PostgreSQL passou a usar diagnóstico de travamento do VSTest (`--blame-hang-timeout 5m`), log de console detalhado e limite de 30 minutos.
- O CI `50657153803` continuava sem atualização desde o início do passo de integração PostgreSQL; não foi possível obter logs enquanto o job permanece em execução. O novo teste e a instrumentação ainda precisam de execução confirmada. Não declarar aprovação.



### Correção de defeito SQL na migration 022 — 20/12/2026

- A leitura dos logs da execução CI `50657153803` identificou a causa técnica da falha: a função PL/pgSQL `impedir_alteracao_evento_agendamento_rodada` estava delimitada incorretamente com `AS $ ... $;` em vez de `AS $$ ... $$;`. O PostgreSQL rejeitou a migration 022 com erro de sintaxe próximo a `$`.
- Correção aplicada na branch `platform/online-foundation` pelo commit `ea76cc82aa336ede996f3cb0f2444f3a7d101246`: delimitadores dollar-quote corrigidos para `$$`.
- A alteração é restrita ao arquivo da migration 022; não altera dados existentes nem aplica migration em Neon.
- As execuções `50659969212` e `50659911179` ainda estavam com o passo de integração PostgreSQL em execução na última consulta, ambas anteriores à correção SQL. Não são evidência de validação do commit `ea76cc82`.
- Próximo critério de aceite: executar o workflow sobre o commit corrigido e confirmar migration 022, suíte PostgreSQL, testes de domínio e testes HTTP. Se o push não disparar workflow automaticamente, iniciar uma execução manual autorizada ou criar um commit de instrumentação mínimo no mesmo escopo.

**Estado:** correção de código registrada; CI pós-correção pendente. Production permanece HOLD e Neon persistente permanece intocado.


### Resultado final do CI pós-correção — 20/12/2026

- Execução `50661739337`, commit `ea76cc82aa336ede996f3cb0f2444f3a7d101246`: **SUCCESS**.
- Integração PostgreSQL: 69/69 aprovados; domínio: 42/42 aprovados; HTTP API: 33/33 aprovados. Total: 144/144, zero falhas, zero ignorados.
- Compilações da persistência, API e testes concluídas com 0 warnings e 0 errors.
- Backup/restauração PostgreSQL 18: SUCCESS.
- Artefato de testes `17379539148`, SHA-256 `42e98ae8713d5a768bec1126fa52bc55efa2465b2aa14d92471cf7156595ca25`.
- Artefato backup/restauração `17379429354`, SHA-256 `abecee7ffdb72ca3dbd1b85fabed3f66651263bacf0d90cc2272a8724d812bf7`.
- A migration 022 foi executada com sucesso no PostgreSQL descartável do CI após correção dos delimitadores PL/pgSQL.
- Isso valida o código e migrations no ambiente descartável PostgreSQL 18; não representa homologação integrada, implantação no Neon ou autorização para Produção.

Pendências funcionais e de homologação permanecem: E2E de navegador para agendamento, listagem paginada, validação de fuso/DST, transporte de saldo acumulado e rateio financeiro após definição das regras de valores/unidade/arredondamento, testes de recuperação/concorrência adicionais e homologação multiplataforma. Production HOLD; Neon persistente não alterado.


### Listagem geral de agendamentos — implementação inicial

- Commit `9c447c42f96a5f3f78a1f9210de6ac9156755759`: adicionado `GET /api/v1/agendamentos` com filtros por estado e período, paginação (máximo 100), ordenação determinística e contagem consistente em `REPEATABLE READ`.
- Criado teste de integração para filtros, ordenação e paginação. CI `50662022423` ainda em execução na última verificação; não declarar aprovado até o resultado final.
- Pendente após CI: E2E de navegador para a listagem e os controles de criar/reagendar/cancelar; validação de fusos/horário de verão; testes de concorrência entre cancelamento, reagendamento e reserva do trabalhador.


### Resultado CI da listagem paginada no servidor — 20/12/2026

- Commit `9c447c42f96a5f3f78a1f9210de6ac9156755759`; execução `50662022423`: SUCCESS.
- Integração PostgreSQL 70/70, domínio 42/42, HTTP API 33/33; total 145/145, zero falhas e zero ignorados.
- Backup/restauração PostgreSQL 18 aprovado; build com 0 warnings e 0 errors.
- Artefato de testes `17380059020`, SHA-256 `eeb8f4253cbb6aa9f0b5f45cf8b3c7088dfc8f96a02230fecb0da75257a5b40f`.
- Artefato backup/restauração `17380192550`, SHA-256 `8fe281c4455e84538d49633b673ab60e3750103f90f7314bae5db6e6808c6fdd`.

### Interface da listagem geral — implementação inicial

- Commit `85ed3f98617da6c27907e05186312f2144ff4a35`: PainelOperador passa a consumir `GET /api/v1/agendamentos`, filtrar por estado/período, exibir horários no fuso local, mostrar tentativas/falha e navegar páginas.
- CI Web `50662211974` foi iniciado; aguardar conclusão antes de declarar a interface aprovada.
- Pendente após CI: E2E de navegador, validação de fuso/horário de verão, comportamento em viewport móvel e atualização automática da lista após criar/reagendar/cancelar agendamento.


### Resultado CI Web da listagem e atualização de compatibilidade

- Commit `85ed3f98617da6c27907e05186312f2144ff4a35`; CI Web `50662211974`: SUCCESS, 8/8 testes e build TypeScript/Vite aprovados.
- O log ainda apresentou aviso de depreciação das actions `actions/checkout@v4` e `actions/setup-node@v4`, além de aviso transitivo de `punycode` no Node.
- Actions atualizadas para `actions/checkout@v5` e `actions/setup-node@v5` no commit `db60d3285433c8dbb9881b402db8d61a6a58fab3`. A nova execução de CI ainda precisa ser confirmada.
- O aviso de `punycode` continua sob investigação de dependência transitiva; não foi suprimido nem mascarado.


### CI Web após atualização das actions — 20/12/2026

- Commit `db60d3285433c8dbb9881b402db8d61a6a58fab3`; execução `50662292369`: SUCCESS.
- `actions/checkout@v5` e `actions/setup-node@v5` executaram com sucesso sob Node.js 24.
- Testes web: 8/8 aprovados; TypeScript/Vite build aprovado.
- O aviso de depreciação Node.js 20 das actions v4 deixou de aparecer. Permanece aviso `[DEP0040]` do módulo `punycode`, disparado durante comandos Node/npm; é não bloqueante, não foi suprimido e permanece pendente de identificação da dependência transitiva.


### Revisão de integridade do início do sorteio — 20/12/2026

- A transição de estado `ABERTA -> SORTEANDO` já exigia dois participantes distintos e ativos. A revisão encontrou um segundo caminho: a primeira bola podia ser persistida diretamente enquanto a rodada estava `ABERTA`, sem passar pela transição explícita.
- Corrigido no repositório transacional `RepositorioSorteioPostgreSQL`: antes de persistir a primeira bola a partir de `ABERTA`, a mesma transação conta participantes distintos não revogados e rejeita menos de dois. O bloqueio `FOR UPDATE` da rodada serializa essa verificação com a operação de revogação que também bloqueia a rodada.
- Adicionado teste de integração cobrindo zero participantes (rejeita), um participante (rejeita) e dois participantes (aceita). Fixtures dos testes de sorteio foram adequadas para declarar dois participantes explícitos.
- Commits: correção `552d09b3d68e81422f9cc1370bb338b163bbbfac`; fixtures `0f70b5b0703d916c6f7dd4ad4e4c53dd8fe13b11`; teste `62c0b762c1e18faac998ce611819cc8ec45311ec`.
- CI `50664066582` e execuções sequenciais `50664077236`/`50664094357` estão em andamento ou aguardando recursos na última verificação. Não declarar a correção aprovada até a conclusão da execução do commit final.



### Testes adicionais da listagem e atualização automática — 20/12/2026

- Commit `b6a775b64c99780df2ebff1a53286ab20450ea9d`; CI Web `50663959001`: SUCCESS, 3 arquivos de teste e 11/11 testes aprovados; TypeScript/Vite build aprovado.
- Os testes cobrem filtros, paginação, autorização Bearer e preservação de status/detalhe de erro HTTP.
- Commit `84b5f5e4fc547692a4cacfbf189bac8e56bdd974`; CI Web `50664000131`: SUCCESS, 11/11 testes e build aprovados. O painel consulta a listagem ao abrir e atualiza após criar, reagendar ou cancelar.
- O aviso `[DEP0040] punycode` ainda aparece em comandos Node/npm. Não foi suprimido; permanece pendente identificar a dependência transitiva responsável.


### Resultado final da proteção do mínimo de jogadores — CI 50664358349

- Commit validado: `40acaf1dea47d54c0946fa711d1644cecc362237`.
- CI servidor `50664358349`: SUCCESS. Integração PostgreSQL: 71/71; domínio: 42/42; HTTP API: 33/33. Total: 146/146, zero falhas e zero ignorados.
- Compilações da persistência, API e projetos de teste: 0 warnings e 0 errors.
- Backup/restauração PostgreSQL 18: SUCCESS.
- Artefato de testes `17381941219`, SHA-256 `86b90789e8501eceb9e88bd7b3a266f11d4d5a7bcfe8ad27383f5fad7f4b271a`.
- Artefato de backup/restauração `17380713911`, SHA-256 `b4bd0d5baa9f312667373e49c54f2176674f6db1e6f2b2000bb2276ea1c02f86`.
- A primeira bola direta, iniciada a partir de ABERTA, agora exige dois participantes distintos e ativos na mesma transação. Teste cobre zero/um/dois jogadores. Fixtures corrigidas preservam cenários sem destinatários, revogação e isolamento.
- A regra está validada no PostgreSQL descartável do CI; Neon persistente não recebeu alterações. Homologação integrada e Produção continuam pendentes/HOLD.


### E2E de navegador para agendamentos — implementação criada

- Commit `8a34b0a297cc1506ba5276fcca84b8bc02fe5c59` adiciona harness isolado `apps/web/e2e/operador.html`/`operador.tsx`, configuração Playwright e cenários Chromium.
- Cenários: carregamento automático da lista, paginação e conversão de filtros `datetime-local` no fuso `America/Sao_Paulo` para UTC, com verificação dos parâmetros enviados à API.
- O workflow web foi ampliado para instalar Playwright/Chromium, iniciar Vite e executar os E2E após testes unitários e build.
- CI Web `50664740571` ainda pendente na última consulta. A evidência só será considerada aprovada após execução completa.
- Limite deliberado: os E2E isolam a interface com respostas HTTP controladas; não substituem E2E de OIDC real nem homologação integrada contra PostgreSQL/Neon.


### E2E do agendamento — falha de seletor corrigida e nova execução (20/12/2026)

- Commit inicial do harness Playwright/Chromium: `8a34b0a297cc1506ba5276fcca84b8bc02fe5c59`.
- Execução `50664740571`: testes unitários 11/11 e build TypeScript/Vite passaram; o E2E de paginação passou; o E2E de filtros falhou porque `getByLabel("De")` encontrou múltiplos rótulos parcialmente correspondentes. A falha foi do seletor no teste, não evidência de defeito no filtro de produção.
- Correção do teste registrada no commit `b9e89a5fa5fb81478452a66e8389e3cddb3267ca`: seletores de data/hora agora usam correspondência exata para `De` e `Até`.
- Nova execução `50665713656`: em andamento na última consulta; aprovação E2E permanece pendente até conclusão e leitura dos logs.
- O CI de servidor `50664358349`, commit `40acaf1dea47d54c0946fa711d1644cecc362237`, permanece SUCCESS: 71/71 PostgreSQL + 42/42 domínio + 33/33 HTTP = 146/146; zero falhas/ignorados; builds sem warnings/errors; backup/restauração PostgreSQL 18 descartável SUCCESS.

### Acumulado — distinção entre apuração e transporte do saldo

- Regra confirmada: o acumulado é independente; o saldo deve ser transportado entre rodadas. Bingo até a 40ª bola, inclusive, habilita pagamento; Bingo após a 40ª ou ausência de Bingo preserva o saldo para rodada posterior.
- A fórmula funcional registrada é: `A_final = A_inicial + C_rodada + ajustes - pagamento`; saldo não pode ficar negativo e o pagamento deve ser idempotente.
- O código atual persiste somente o resultado imutável por rodada (`ELEGIVEL`, `PRESERVADO`, `SEM_BINGO`) e a auditoria correspondente. Isso não representa ainda um livro-razão nem transporte efetivo de saldo.
- Permanecem sem definição: preço da cartela, percentuais, valor inicial, contribuição por rodada, regra de rateio por cartela ou jogador, arredondamento, sobras e estornos. Não usar percentuais ilustrativos nem criar valores fictícios. Não presumir carteira ou liquidação em dinheiro real.
- Próxima implementação segura: especificar e testar a cadeia de titularidade/continuidade do acumulado sem inventar valores; ativação de cálculo e pagamento fica bloqueada até aprovação da política comercial e financeira.

**Production: HOLD. Neon persistente sem alterações.**


### Resultado do E2E Playwright/Chromium — 20/12/2026

- Correção de seletor exato: commit `b9e89a5fa5fb81478452a66e8389e3cddb3267ca`.
- CI Web `50665713656`: **SUCCESS**.
- Testes unitários web: 11/11; Playwright/Chromium: 2/2 E2E; build TypeScript/Vite: SUCCESS.
- Cenários aprovados: carregamento automático, paginação, filtro por estado, intervalo local de data/hora e envio dos parâmetros UTC à API.
- Conversão validada no fuso `America/Sao_Paulo`: 20/12/2026 10:00 → 13:00Z; 11:00 → 14:00Z.
- O CI ainda emite aviso Node `DEP0040` de `punycode`; não foi suprimido. Permanece pendente identificar a dependência transitiva responsável.
- A suíte usa harness isolado, mocks HTTP e Chromium. Não representa E2E com OIDC real, banco persistente, homologação de DST ou certificação multiplataforma.

**Production: HOLD. Neon persistente sem alterações.**


### E2E ampliado — ciclo criar/reagendar/cancelar e correção de seletor (20/12/2026)

- Foi adicionado cenário Playwright para criar, reagendar e cancelar o agendamento a partir do cartão da rodada, verificando POST/PUT/DELETE e conversão local para UTC. Commit inicial: `06ce0f80236148fa29d7201abf85ae0cb6f89dc8`.
- CI `50665997812`: testes unitários 11/11 e build passaram; os dois cenários anteriores passaram; o novo cenário falhou somente porque a asserção global `getByText(/AGENDADO/)` correspondia aos registros da listagem geral, tornando o locator ambíguo. Não houve evidência de falha na API ou no fluxo de agendamento.
- Corrigido no commit `c7a20e704b3764cadf837552c8bf16a16bb0e660`: asserções agora são escopadas à região acessível `Agendamento da rodada` e usam texto exato para AGENDADO/CANCELADO.
- CI `50666117688` está QUEUED na última consulta. Não declarar o ciclo completo aprovado até concluir e inspecionar os logs.

**Production: HOLD. Neon persistente sem alterações.**


### Revisão do fluxo inicial de consulta do agendamento — correção preventiva e novo CI (20/12/2026)

- CI `50666117688`: unitários 11/11 e build aprovados; dois E2E existentes passaram; o cenário CRUD falhou porque o estado AGENDADO não apareceu no cartão após a ação de criação dentro do timeout. A causa não foi mascarada nem atribuída ao servidor sem evidência.
- Revisão do componente identificou que as ações de agendar/reagendar podiam ficar disponíveis enquanto a consulta inicial do agendamento ainda estava em andamento. Foi introduzido estado explícito `consultandoAgendamento`, indicação visual de consulta e bloqueio dos botões até a resposta da API, evitando corrida entre leitura inicial e escrita.
- Correção de interface: commit `f7f199dd4b5f2cc402d0d248243199f08895a6f2`.
- O E2E agora aguarda o GET inicial e a habilitação efetiva do botão antes de criar: commit `c5a08177369501a5d6690a26f890bb1a06676044`.
- CI `50666343350` está IN_PROGRESS na última consulta; testes unitários 11/11 e build TypeScript/Vite já passaram, instalação do Chromium em andamento, E2E ainda não iniciado. O cenário CRUD completo continua não aprovado até execução integral e inspeção dos logs.

**Production: HOLD. Neon persistente sem alterações.**


## 11. Atualização de pendências após CI/E2E — 20/12/2026

### PEND-017 — Agendamento de rodadas

A listagem geral, os filtros e a paginação já foram implementados na branch `platform/online-foundation`. O ciclo de criação, reagendamento e cancelamento também foi exercitado no navegador. A concorrência de reagendamento/cancelamento e reserva por múltiplas instâncias foi validada em PostgreSQL descartável.

Evidências finais:
- Web commit `678d681437ccc668f5f4540b42e849ecd8bfd274`, CI `50667413693`: 11/11 testes unitários, 3/3 Playwright E2E e build TypeScript/Vite aprovados.
- Servidor commit `44dab1877090cf7fd9b64eef3f1cccbc45422fed`, CI `50667375658`: PostgreSQL 72/72, domínio 42/42 e API HTTP 33/33; total 147/147, zero falhas/ignorados; backup/restauração PostgreSQL 18 descartável aprovado.
- Testes específicos aprovados: `ReagendamentoECancelamentoConcorrentesSaoSerializados`, `DuasInstanciasNaoReservamMesmoAgendamento`, `ReservaExpiradaPermiteRecuperacaoEImpedeConfirmacaoDoPublicadorAntigo` e `TrabalhadorAbreRodadaAgendadaSemIniciarSorteio`.

Pendências remanescentes: homologação OIDC real; testes de fuso horário de verão/DST e limites de calendário; queda do processo exatamente entre a abertura da rodada e a confirmação do agendamento; execução integrada em ambiente isolado com PostgreSQL/Neon; observabilidade/alertas e homologação multiplataforma. O harness Playwright usa mocks HTTP. O aviso Node DEP0040/punycode permanece não bloqueante e requer identificar/atualizar a dependência transitiva.

Nenhuma alteração foi feita no banco Neon persistente. Nenhum valor financeiro, carteira, compra, crédito ou pagamento foi presumido. **PRODUCTION: HOLD.**


### Evidência adicional — recuperação de agendamento após queda

- Commit `e48217bf7ecb629384a33642019152f1b077e926`, CI servidor `50669213863`: SUCCESS.
- PostgreSQL 73/73, domínio 42/42, API HTTP 33/33 — total 148/148, sem falhas/ignorados.
- Novo teste `AgendadorFinalizaRodadaAbertaQuandoProcessoCaiAntesDeConfirmarAgendamento` simula rodada já aberta e lease expirado; o novo trabalhador finaliza o agendamento sem duplicar a abertura e sem sortear bola.
- Backup/restauração PostgreSQL 18 descartável aprovado; builds sem warnings/errors.

A evidência comprova a recuperação no teste de integração, não um ensaio de kill abrupto em infraestrutura hospedada. Os testes de fuso horário de verão do painel estão em implementação/validação separada. **Production HOLD; Neon persistente sem alterações.**


## 12. Validação de fuso horário e estado final do agendamento — 20/12/2026

- O painel utiliza agora `converterDataHoraLocalParaUtc`, que rejeita horário local inexistente ou ambíguo durante transições DST. A proteção é aplicada tanto aos filtros de listagem quanto à criação/reagendamento.
- Testes cobrem São Paulo, lacuna de primavera, repetição de outono e horário após a transição.
- Web commit `0fd415c370283c219f633b3137badd97d1fc86e6`, CI `50669543681` SUCCESS: 15/15 unitários, 3/3 Playwright E2E e build TypeScript/Vite aprovados.
- Servidor commit `e48217bf7ecb629384a33642019152f1b077e926`, CI `50669213863` SUCCESS: PostgreSQL 73/73, domínio 42/42 e API HTTP 33/33; total 148/148; backup/restauração PostgreSQL 18 descartável aprovado.

**Pendências remanescentes:** validação manual em navegadores/dispositivos com fusos diversos; OIDC real e integração hospedada; teste de kill abrupto em infraestrutura; monitoramento/alertas; política de recorrência e notificações. O aviso Node DEP0040/punycode segue não bloqueante. Nenhuma migration foi aplicada ao Neon persistente; Production HOLD.


### Evidência de validação JWT — CI 50672958070

O commit `04b12aa3ea267a6620d94ae971c885fd789c2184` executou o middleware JwtBearer real com chave HMAC local de teste. Sete cenários negativos/positivos foram adicionados. CI SUCCESS: PostgreSQL 73/73, domínio 42/42 e HTTP 40/40 = **155/155**, sem falhas/ignorados; compilações sem warnings/errors; backup/restauração PostgreSQL 18 descartável aprovado. A evidência não substitui OIDC remoto nem valida JWKS/rotação ou tenant real. Neon persistente sem alterações; Production HOLD.

| PEND-018 | Privilégios PostgreSQL de runtime e auditoria | Grants mínimos e ciclo real do repositório de agendamento testados com credencial `nea_loto_runtime` em PostgreSQL 18 descartável; CI `50673732807` aprovado | Aplicação no Neon, login real com connection strings separadas, homologação integral da API com runtime e consultas com audit reader; não aplicar sem autorização |


### Evidência de privilégios mínimos — CI 50673396095

O teste `ScriptDePapeisFuncionaComAdministradorNaoSuperusuario` executou os scripts de papéis e migrations em PostgreSQL 18 descartável. A auditoria encontrou e corrigiu dois grants UPDATE ausentes: `agendamentos_rodada` (reserva, lease, reagendamento e conclusão) e `configuracoes_premiacao_rodada` (congelamento da configuração pelo apurador). A lista de UPDATE do runtime agora é explícita e limitada a oito tabelas operacionais.

O teste confirmou UPDATE real em `agendamentos_rodada`, permissão de UPDATE em `configuracoes_premiacao_rodada`, ausência de DELETE em agendamentos e ausência de UPDATE/DELETE no histórico `eventos_agendamento_rodada`; o leitor de auditoria mantém SELECT sem INSERT. CI `50673396095`, commit `46fa6de402c3e2cf939d6042c822d84577422984`: SUCCESS, PostgreSQL 73/73, domínio 42/42, HTTP 40/40 — total **155/155**, zero falhas/ignorados, builds sem warnings/errors e backup/restauração PostgreSQL 18 descartável aprovado.

Neon persistente não foi alterado. **Production HOLD.**


### Complemento — execução real do repositório com runtime

O teste de privilégios agora não se limita a consultar ACLs ou executar UPDATE manual: conecta com `nea_loto_runtime` e chama `RepositorioAgendamentoRodadaPostgreSQL` para reagendar, reservar um agendamento vencido, concluir o lease e reler o estado `EXECUTADO`. A operação confirma os grants necessários a UPDATE/INSERT/SELECT no fluxo real do agendador.

CI `50673732807`, commit `7b662f039c71401f9a803cb2a9a610861debb09b`: SUCCESS — PostgreSQL 73/73, domínio 42/42, HTTP 40/40 (**155/155**), zero falhas/ignorados; builds sem warnings/errors; backup/restauração PostgreSQL 18 descartável aprovado. O teste continua isolado; Neon persistente sem alterações.


### Complemento — configuração de premiação sob runtime

A suíte foi ampliada para criar uma rodada e alterar sua configuração de premiação pelo próprio `RepositorioRodadaPostgreSQL`, usando somente `nea_loto_runtime`. O teste lê a configuração depois do upsert e confirma que a opção Quadra ficou habilitada e ainda não congelada. Assim, os dois grants faltantes agora são exercitados pelo fluxo real: configuração de premiação e agendamento.

CI `50674000181`, commit `3416929f7cfaad9cd36efd15b62b82cda83c414a`: SUCCESS — PostgreSQL 73/73, domínio 42/42, HTTP 40/40 (**155/155**), sem falhas/ignorados; builds sem warnings/errors; backup/restauração PostgreSQL 18 descartável aprovado. Nenhum acesso ao Neon persistente.


| PEND-023 | API com credenciais PostgreSQL runtime/auditoria | CI `50687117226` (run 495) aprovado sem warnings: PostgreSQL 73/73, domínio 42/42, API 51/51, total 166/166; `nea_loto_runtime` cria/altera/lista sala, cria rodada e lê painel público; `nea_loto_audit_reader` consulta eventos e não pode executar UPDATE; artefatos `17390428631` e `17390846088` | Ampliar cobertura de rotas de negócio/auditoria e homologar credenciais segregadas em ambiente de homologação; Neon persistente continua sem alterações |

| PEND-024 | Web / Node.js | **Concluída** — `actions/setup-node@v7.2.0` fixado por SHA removeu DEP0040; `jsdom` atualizado para 31.3.0 removeu `whatwg-encoding` deprecated. CI `50686479995` (run 106) aprovado: Vitest 15/15, Playwright 3/3, build; nenhum warning DEP0040 ou npm deprecated | Nenhuma pendência nesta correção; manter versões e Action fixadas e revalidar em atualizações futuras |

| PEND-025 | Painel público / recuperação SignalR | CI web `50686886099` (run 108): Vitest 17/17, Playwright 3/3 e build; CI servidor `50687117226`: teste PostgreSQL integra Outbox→SignalR com banco descartável, publica BOLA_SORTEADA em sala pública, confirma publicação persistida, verifica payload sem dados privados e impede envio para sala PRIVADA mesmo com associação artificial ao grupo; testes separados validam WebSocket real e reconexão entre hosts | E2E com composição completa da API real e provedor de identidade, persistência/consulta do painel após reinício real do servidor e recuperação de mensagens Outbox pendentes após queda do processo |