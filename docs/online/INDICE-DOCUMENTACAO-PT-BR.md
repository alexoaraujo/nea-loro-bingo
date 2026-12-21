# Documentação do NEA Loto Bingo Online

**Idioma oficial do projeto: português do Brasil (pt-BR).**

Todos os documentos, telas, mensagens, manuais, requisitos, decisões e artefatos novos devem ser redigidos em português do Brasil. Identificadores de código, nomes de APIs, bibliotecas, protocolos, tabelas e artefatos históricos são preservados quando necessários à compatibilidade e à rastreabilidade.

## Documentos oficiais da Fase 01

- [Relatório de revisão e correções](RELATORIO-REVISAO-E-CORRECOES.md)

1. [Fase 01 — Descoberta e auditoria inicial](FASE-01-DESCOBERTA.md)
2. [Catálogo de requisitos](CATALOGO-DE-REQUISITOS.md)
3. [Processos e estados da rodada](PROCESSOS-E-ESTADOS-DA-RODADA.md)
4. [Arquitetura do sistema](ARQUITETURA-DO-SISTEMA.md)
5. [Modelo de ameaças e segurança](MODELO-DE-AMEACAS-E-SEGURANCA.md)
6. [Registro de decisões e rastreabilidade](REGISTRO-DECISOES-E-RASTREABILIDADE.md)
7. [Roteiro de aceitação](ROTEIRO-DE-ACEITACAO.md)
8. [Linha de base arquitetural e decisões técnicas](LINHA-DE-BASE-ARQUITETURAL-E-ADRS.md)
9. [Linha de base do banco Neon e isolamento do legado](BASE-NEON-ISOLAMENTO-LEGADO.md)
10. [Comparação dos dados e novo modelo](COMPARACAO-DADOS-E-NOVO-MODELO.md)
11. [Catálogo de interfaces e componentes do MVP](CATALOGO-INTERFACES-E-COMPONENTES-MVP.md)
12. [Evidências legadas do controle de cartela](EVIDENCIAS-LEGADAS-CONTROLE-CARTELA.md)
13. [Evidências legadas de cartela, sorteio e apuração](EVIDENCIAS-LEGADAS-CARTELA-SORTEIO-APURACAO.md)
14. [Fluxo legado da rodada](FLUXO-LEGADO-DA-RODADA.md)
15. [Auditoria da estrutura dbBingo](AUDITORIA-ESTRUTURA-DBBINGO.md)
16. [Reconciliação do catálogo de jogadas e da finalização](RECONCILIACAO-CATALOGO-JOGADAS-E-APURACAO.md)
17. [Pendências técnicas e políticas provisórias](PENDENCIAS-TECNICAS-E-POLITICAS-PROVISORIAS.md)
18. [Identidade, autorização e comunicação em tempo real](IDENTIDADE-E-AUTORIZACAO-OIDC.md)
19. [Relatório de continuidade técnica — 19/12/2026](RELATORIO-CONTINUIDADE-2026-12-19.md)
20. [Guia de bootstrap e privilégios PostgreSQL](GUIA-BOOTSTRAP-E-PRIVILEGIOS-POSTGRESQL.md)
21. [Matriz de rastreabilidade da referência Sorteio.exe](MATRIZ-RASTREABILIDADE-REFERENCIA-SORTEIO-LEGADO.md)
22. [Especificação técnica — agendamento de rodadas](ESPECIFICACAO-AGENDAMENTO-DE-RODADAS.md)
23. [Especificação do livro-razão do prêmio acumulado](ESPECIFICACAO-LIVRO-RAZAO-ACUMULADO.md)
24. [Auditoria de segurança, OIDC e privilégios Neon](AUDITORIA-SEGURANCA-OIDC-E-PRIVILEGIOS-NEON.md)
25. [Auditoria de papéis e privilégios mínimos PostgreSQL](AUDITORIA-PAPEIS-E-PRIVILEGIOS-POSTGRESQL.md)

## Regras de idioma e nomenclatura

- Interface e experiência do usuário: textos em português do Brasil.
- Documentação técnica, requisitos, relatórios, manuais e procedimentos: português do Brasil.
- Comentários, mensagens de validação e registros operacionais escritos pela equipe: português do Brasil.
- Nomes de classes, métodos, variáveis, tabelas e campos novos: preferencialmente em português do Brasil, sem acentos, quando não houver exigência técnica de convenção externa.
- Identificadores públicos de API e contratos já aprovados podem manter convenções técnicas, com descrição em português.
- Nomes históricos como `Sorteio.exe`, `ctrlCartela15.ocx`, `sp_SORTEIO` e `sp_FinalizaRodada` não devem ser traduzidos.
- Termos técnicos inevitáveis podem aparecer em inglês acompanhados de explicação em português na primeira ocorrência.

## Situação atual

A descoberta da Fase 01 permanece **PARCIAL** quanto às decisões funcionais e operacionais. A implementação mais avançada está na branch `platform/online-foundation` e inclui servidor .NET 10, API REST, persistência PostgreSQL, SignalR, React/PWA, salas, rodadas, cartelas, apuração tradicional, auditoria e Outbox. A branch `development` divergiu dessa linha e não contém todos os arquivos e correções posteriores; não tratar os dois branches como equivalentes nem mesclá-los sem reconciliação. A comparação confirma que os branches permanecem divergentes; a contagem de commits exclusivos muda a cada atualização e deve ser consultada novamente antes de qualquer integração. A base comum identificada é `f8961982494d8fa077809dd4d68ffa81595c2cf2`. Na branch `development`, a execução 50573018781 (run 338) aprovou 33 testes PostgreSQL, 25 de domínio e 7 HTTP: **65/65**. Na branch `platform/online-foundation`, o CI 371 (run ID `50628233350`, SHA `c138e88864355b5e54309fc4b1eb0cf7018be11a`) aprovou 52 testes PostgreSQL, 36 de domínio e 18 HTTP: **106/106**, com zero falhas/ignorados e compilações sem avisos/erros. O CI 371 validou o bootstrap e os grants com `nea_loto_owner` como administrador CREATEROLE não-superusuário e `nea_loto_schema_owner` como proprietário NOLOGIN dos objetos; também comprovou que os papéis de aplicação não recebem associação ao administrador. O backup/restauração sintéticos também passou. A pré-checagem do Neon foi somente leitura; nenhum papel ou migration foi criado no banco persistente. São execuções de commits/branches distintos; não somar contagens nem inferir equivalência de cobertura. Os testes cobrem falha de conexão e ausência de configuração PostgreSQL, preservando saúde e identidade e retornando 503 para prontidão e rotas de negócio.

O Neon novo `nea-loto-bingo-online` (PostgreSQL 18) foi inspecionado em leitura e permanece com somente o schema `public`, sem tabelas de negócio; migrations 001–019 e papéis ainda não foram aplicados. OIDC real, transporte SignalR/reconexão em rede, E2E de navegador, observabilidade operacional, RPO/RTO e homologação multiplataforma continuam pendentes. Não conectar ao SQL Server legado, ao projeto Neon `sorteio` ou ao clone `dbbingo`. Produção permanece **HOLD**.

## Documentação dos aplicativos para computador

- [Visão geral do repositório](../../README.md)
- [AlterarConfig — instruções e limites](../../projects/alterarconfig/README.md)
- [AlterarConfig — notas de compatibilidade](../../projects/alterarconfig/docs/notas-de-compatibilidade.md)
- [AlterarConfig — matriz de evidências](../../projects/alterarconfig/docs/matriz-de-evidencias.md)
- [AlterarConfig — validação dinâmica no Windows](../../projects/alterarconfig/docs/validacao-dinamica-windows.md)
- [Sorteio — instruções e limites](../../projects/sorteio/README.md)
- [Sorteio — inventário de formulários](../../projects/sorteio/docs/inventario-de-formularios.md)
- [Gerencial — instruções e limites](../../projects/gerencial/README.md)
- [Gerencial — inventário de evidências](../../projects/gerencial/docs/inventario-de-evidencias.md)

Os nomes originais de bibliotecas, controles, classes VB6, procedures, protocolos e APIs permanecem literais quando necessários à rastreabilidade técnica. Os textos explicativos são apresentados em português do Brasil.

- [Plano de homologação do banco Neon](PLANO-HOMOLOGACAO-NEON.md)

- [Aplicação Web React/PWA](../../apps/web/README.md)
- [Servidor .NET 10](../../apps/servidor/README.md)


## Atualização de continuidade — 20/12/2026

A branch `platform/online-foundation` está no commit `4f1a8ad9c7176c02eb91e7ea23d6062eafbb2d87`. CI 426 (run `50645795936`) aprovou 65 testes de persistência, 42 de domínio e 33 HTTP: **140/140**, sem falhas/ignorados, builds sem warnings/errors e backup/restauração PostgreSQL 18 descartável aprovados. O teste integrado também validou reconexão SignalR após reinício do host.

O agendamento de rodadas foi confirmado como requisito e possui especificação própria. Sua implementação ainda não existe no servidor; não confundir a decisão aprovada com funcionalidade entregue. A documentação de agendamento e rastreabilidade está atualizada nesta branch.

As branches `development` e `platform/online-foundation` continuam separadas. Não houve integração automática. Neon persistente não foi alterado. **PRODUCTION: HOLD.**


## Atualização — implementação inicial do agendador

A branch `platform/online-foundation` contém migration 022, repositório PostgreSQL, trabalhador de segundo plano, API autenticada e testes de integração para o agendamento pontual. A implementação abre a rodada, mas não inicia o sorteio. A especificação e a lista de pendências registram as limitações e os resultados dos pipelines.

Commit de código em avaliação: `8fbc514e9288b393715b3f8e90e81eebb9e6adbb`. CI de correção `50656525919` ainda aguardava conclusão no momento desta atualização. Não considerar homologado antes do resultado final e dos testes adicionais.


A interface do operador recebeu controles de agendamento e reagendamento com horário local convertido para UTC. CI Web `50657035048` aprovou testes (8/8) e build Vite. O commit seguinte `944fd0fe92eeb7e54bda80fb6b880ce568f229f8` corrige o preenchimento do horário local ao consultar agendamento e seu CI `50657035048` já passou antes desse último ajuste; CI para o ajuste final estava pendente no momento desta atualização.

A revisão do CI do servidor identificou e corrigiu um cast inválido de timestamp na finalização do agendamento. A correção está no commit `8fbc514e9288b393715b3f8e90e81eebb9e6adbb`; run `50657153803` pendente. Não declarar homologação antes do resultado.


### Revisão de 20/12/2026
- Agendamento: implementação inicial no servidor e painel da branch `platform/online-foundation`; CI PostgreSQL ainda em execução e homologação pendente.
- Mínimo de dois jogadores: validação no início do sorteio e testes de zero, um, dois e revogação.
- Acumulado: elegibilidade até a bola 40 e preservação após a 40 registradas por rodada; livro-razão de saldo entre rodadas e rateio financeiro continuam pendentes.
- CI web do painel de agendamento: 8/8 testes e build aprovados. E2E de navegador ainda pendente.


## Atualização de continuidade — 20/12/2026 (validação de agendamento e acumulado)

A branch `platform/online-foundation` está no commit `0fd415c370283c219f633b3137badd97d1fc86e6`. O servidor foi validado no commit `e48217bf7ecb629384a33642019152f1b077e926`, CI `50669213863`: PostgreSQL 73/73, domínio 42/42 e HTTP API 33/33 — **148/148**, zero falhas/ignorados, builds sem warnings/errors e backup/restauração PostgreSQL 18 descartável aprovados. O painel web foi validado no commit `0fd415c370283c219f633b3137badd97d1fc86e6`, CI `50669543681`: **15/15 testes unitários, 3/3 Playwright E2E e build TypeScript/Vite aprovados**. O painel rejeita horários locais inexistentes/ambíguos em transições DST; o aviso Node DEP0040/punycode permanece não bloqueante.

O agendamento tem validação automatizada de CRUD, filtros, paginação, concorrência e recuperação lógica, mas ainda requer OIDC real, ambiente hospedado, ensaio de queda abrupta e homologação multiplataforma. A documentação de negócio do Acumulado foi consolidada em `ESPECIFICACAO-LIVRO-RAZAO-ACUMULADO.md`: saldo progressivo e fórmula conceitual estão confirmados, porém escopo do fundo, saldo inicial, contribuições, percentuais, rateio e arredondamento continuam sem definição. Não foi criada migration de livro-razão nem integração de pagamentos.

As branches `development` e `platform/online-foundation` permanecem separadas; Neon persistente não foi alterado. **PRODUCTION: HOLD.**


## Atualização de continuidade — 20/12/2026 (validação JWT)

A branch `platform/online-foundation` está no commit `04b12aa3ea267a6620d94ae971c885fd789c2184`. CI servidor `50672958070` SUCCESS: PostgreSQL 73/73, domínio 42/42 e HTTP 40/40 — **155/155**, sem falhas/ignorados; builds sem warnings/errors; backup/restauração PostgreSQL 18 descartável aprovado. Foram adicionados sete testes que exercitam o middleware JwtBearer real com tokens assinados por chave exclusiva de teste, verificando validade, emissor, audiência, expiração, assinatura e autorização por papel.

A camada JWT está automatizada, mas OIDC remoto, descoberta/JWKS, rotação de chaves, MFA e tenant efetivo permanecem pendentes. A branch `development` recebeu a documentação da evidência; branches continuam separadas, sem merge. Neon persistente sem alterações. **PRODUCTION: HOLD.**


## Atualização de continuidade — 20/12/2026 (privilégios de runtime)

A auditoria estática dos comandos SQL da persistência identificou que o papel runtime precisava de UPDATE em `agendamentos_rodada` e `configuracoes_premiacao_rodada`, ausentes no grant original. O script `01_papeis_e_grants_neon.sql` foi corrigido e o teste `ScriptDePapeisFuncionaComAdministradorNaoSuperusuario` ampliado para verificar o uso do agendador e a imutabilidade do histórico.

CI servidor `50673396095`, commit `46fa6de402c3e2cf939d6042c822d84577422984`: SUCCESS — PostgreSQL 73/73, domínio 42/42, HTTP 40/40 (**155/155**), sem falhas/ignorados, builds sem warnings/errors e backup/restauração PostgreSQL 18 descartável aprovado. Nenhum grant foi aplicado ao Neon persistente. Branches continuam separadas. **PRODUCTION: HOLD.**


## Atualização de continuidade — 20/12/2026 (ciclo do agendador sob runtime)

A suíte de privilégios foi ampliada para usar a credencial `nea_loto_runtime` no repositório real `RepositorioAgendamentoRodadaPostgreSQL`: reagendamento, reserva de agendamento vencido por lease, conclusão e consulta do estado final. Isso valida a operação efetiva, não apenas a existência do grant. O runtime continua sem DELETE e sem UPDATE/DELETE no histórico de agendamento; o audit reader permanece somente leitura.

CI servidor `50673732807`, commit `7b662f039c71401f9a803cb2a9a610861debb09b`: SUCCESS — PostgreSQL 73/73, domínio 42/42 e HTTP 40/40 (**155/155**), sem falhas/ignorados, builds sem warnings/errors e backup/restauração PostgreSQL 18 descartável aprovado. Neon persistente sem alterações; Production HOLD.


## Atualização de continuidade — 20/12/2026 (configuração de premiação sob runtime)

Além do ciclo real do agendador, o teste de privilégios agora cria uma rodada e executa `ConfigurarPremiacaoAsync` por `RepositorioRodadaPostgreSQL` conectado exclusivamente como `nea_loto_runtime`. A configuração é relida e conferida. Isso comprova a permissão UPDATE necessária para congelamento/alteração da configuração no fluxo real, sem ampliar privilégios de exclusão.

CI servidor `50674000181`, commit `3416929f7cfaad9cd36efd15b62b82cda83c414a`: SUCCESS — PostgreSQL 73/73, domínio 42/42, HTTP 40/40 (**155/155**), zero falhas/ignorados; builds sem warnings/errors e backup/restauração PostgreSQL 18 descartável aprovado. Neon persistente sem alterações; Production HOLD.



## Atualização de continuidade — 20/12/2026 (discovery OIDC/JWKS e RS256)

Na branch `platform/online-foundation`, o CI servidor **50675838762** (run 471), commit `9cbc328ec8b240a99fb9be7510388d06cb233783`, concluiu com **SUCCESS**: PostgreSQL 73/73, domínio 42/42 e API HTTP 46/46 (**161/161**), sem falhas/ignorados. Build concluído e backup/restauração PostgreSQL 18 descartável aprovado. A API HTTP passou a exercitar discovery OIDC local, JWKS RSA/RS256, emissor, audiência, expiração, assinatura e `kid` não publicado. Isso não equivale a tenant Auth0/IdP real.

Em seguida, foi adicionado teste de sobreposição JWKS com duas chaves RSA (atual e seguinte) no commit `3367d3b72540e91ea9b1b6418e057c0eb61a3ed3`; CI **50676078336** (run 472) estava aguardando execução no momento desta atualização. A homologação de tenant externo, rotação/refresh real, MFA e login/callback/logout continuam pendentes.

A documentação de auditoria OIDC e a matriz de pendências foram atualizadas nesta branch `development`. As branches permanecem separadas, sem merge automático; Neon persistente sem alterações. **PRODUCTION: HOLD.**


## Atualização de continuidade — 20/12/2026 (sobreposição JWKS)

A branch platform/online-foundation recebeu teste para duas chaves RSA simultâneas no JWKS (chave atual e chave seguinte), validando um token RS256 assinado pela chave seguinte durante a janela de sobreposição. CI 50676208536 (run 473), commit a4630652d42044efa64eee9addad007914564a23: SUCCESS — PostgreSQL 73/73, domínio 42/42, API HTTP 47/47 (**162/162**), zero falhas/ignorados; builds aprovados e backup/restauração PostgreSQL 18 descartável aprovado.

A evidência demonstra aceitação de chave seguinte já publicada, não o refresh automático do JWKS, remoção da chave anterior ou integração com tenant externo. A auditoria OIDC e a lista de pendências foram atualizadas na branch development. Neon persistente sem alterações; branches separadas; **PRODUCTION: HOLD**.


## Atualização de continuidade — 20/12/2026 (refresh dinâmico JWKS)

No commit `9dd7cbbd3ffa646e3d29562d6320727a555abfb9`, foi implementado provedor OIDC local com resposta JWKS dinâmica: primeiro publica somente a chave RSA atual; depois troca para somente a chave seguinte. CI **50682540489** (run 475) aprovou PostgreSQL 73/73, domínio 42/42 e API HTTP 48/48 (**163/163**), sem falhas/ignorados, além de backup/restauração PostgreSQL 18 descartável. O teste confirma que o middleware atualiza a configuração/JWKS e aceita token RS256 assinado pela chave seguinte.

Depois, adicionou-se a verificação de rejeição de token assinado pela chave retirada, no commit `ddd3d5f486705b43b6f9d1208bc11ebefe040e09`; CI **50682740580** está em execução. A conclusão dessa segunda verificação não deve ser presumida.

A documentação de auditoria e a lista de pendências foram atualizadas em `development`. Nenhum tenant externo foi configurado, o Neon persistente permanece sem alterações e **PRODUCTION: HOLD**.


## Atualização de continuidade — política LKG no OIDC

A validação da rotação mostrou que, mesmo após uma nova leitura do JWKS, um token assinado pela chave antiga continuou aceito. A causa identificada é o fallback Last Known Good (LKG) do IdentityModel, habilitado por padrão e com validade padrão de uma hora. Esse mecanismo preserva a última configuração que validou um token e favorece disponibilidade durante falhas transitórias do provedor.

O teste de revogação estrita agora desabilita LKG explicitamente, sem alterar ainda a configuração de produção. Commit `1a250a3cadd8bdba31185b8231fef5bb86f33841`; CI `50683379436` em execução. A decisão de produção permanece pendente: manter LKG para resiliência ou desabilitar para revogação imediata. Fontes técnicas e impactos registrados em `AUDITORIA-SEGURANCA-OIDC-E-PRIVILEGIOS-NEON.md`.


## Atualização de continuidade — configuração operacional de LKG

Implementada na API a variável `NEA_OIDC_USE_LAST_KNOWN_GOOD_CONFIGURATION`:
- não definida: `true` (compatível com o padrão IdentityModel);
- `true`: mantém fallback LKG;
- `false`: desabilita LKG para revogação estrita;
- valor inválido: inicialização falha explicitamente.

A aplicação aplica a opção no `PostConfigure<JwtBearerOptions>`. Commit `8b96592236ca06dc22e965f9bfcc753fd9df39ba`; testes para default e override no commit `7a48ee16399ebdb6b268266e0024b1ef0cdddab1`. CI `50683609672` está em execução. A variável não foi aplicada a ambientes persistentes. Valor final deve ser decidido para cada ambiente antes da homologação. **PRODUCTION: HOLD**.


### CI 484 — configuração LKG e rotação JWKS

CI `50684234752`, commit `9bc138d51fd90b9d1ca94db179ec672e688bfe41`: SUCCESS — PostgreSQL 73/73, domínio 42/42, API HTTP 49/49; **164/164** sem falhas/ignorados. Backup/restauração PostgreSQL 18 descartável aprovado. Compilações sem warnings de compilador/MSBuild/NuGet. Artefatos: testes `17389691470`; backup/restauração `17389153486`.

A validação cobre LKG habilitado por padrão, override por variável de ambiente antes do startup, refresh JWKS com chave nova e rejeição da chave antiga quando LKG está desabilitado. A variável `NEA_OIDC_USE_LAST_KNOWN_GOOD_CONFIGURATION` mantém default `true`; `false` aplica política estrita. O valor não foi aplicado a ambientes persistentes. Tenant Auth0/IdP real e E2E externo continuam pendentes. **PRODUCTION: HOLD**.


### CI 487 — API com credencial PostgreSQL runtime

CI `50684722062`, commit `3a77e1faf0c63244041b4248797bc7531ee2def6`: SUCCESS — PostgreSQL 73/73, domínio 42/42, API HTTP 50/50; **165/165** sem falhas/ignorados. Teste novo cria banco e papel runtime descartáveis, inicia a API com `NEA_DATABASE_URL` sob esse papel, valida HTTP 200 em `/api/v1/prontidao`, e confirma negação de DDL e ausência de SUPERUSER/CREATEDB/CREATEROLE. Backup/restauração PostgreSQL 18 descartável aprovado. Artefatos: testes `17389697171`; backup/restore `17389583526`.

Escopo ainda limitado à rota de prontidão e aos privilégios básicos do papel. Rotas de negócio com schema migrado, credenciais de auditoria e homologação integrada permanecem pendentes. Neon persistente sem alterações. **PRODUCTION: HOLD**.


### CI 490 — rotas de negócio sob papel runtime restrito

CI `50685285219`, commit `95db63bd4837630399a0da9d56eb28af2ed91082`: SUCCESS — PostgreSQL 73/73, domínio 42/42, API HTTP 51/51 (**166/166**), zero falhas/ignorados e zero warnings. O teste aplica migrations sob `nea_loto_schema_owner`, configura grants, inicia API com `nea_loto_runtime`, cria sala via POST autenticado de operador, lista via GET autenticado de jogador e confirma que DELETE é negado. Backup/restauração PostgreSQL 18 descartável aprovado. Artefatos: testes `17390087417`; backup/restore `17390395055`.

O escopo comprovado cobre prontidão e duas rotas de salas. Outras rotas e o papel `nea_loto_audit_reader` permanecem pendentes; Neon persistente sem alterações. **PRODUCTION: HOLD**.


### CI 491 — API com runtime e audit_reader

CI `50685520791`, commit `fd819532fba75a85bf3605a3dfe1418ecbc75b4d`: SUCCESS — PostgreSQL 73/73, domínio 42/42, API HTTP 51/51 (**166/166**), zero falhas/ignorados e zero warnings. Além das rotas de sala com `nea_loto_runtime`, a API consultou eventos pela rota `/api/v1/auditoria/salas/{id}/eventos` usando `nea_loto_audit_reader`; UPDATE foi negado. Backup/restauração PostgreSQL 18 descartável aprovado. Artefatos: testes `17389004978`; backup/restore `17390480348`.

O escopo permanece restrito a essas rotas e a banco PostgreSQL descartável. Outras rotas, tenant externo e homologação integrada continuam pendentes. Neon persistente sem alterações; **PRODUCTION: HOLD**.


### CI web 104 — warning DEP0040 rastreado e corrigido

A instrumentação `NODE_OPTIONS=--trace-deprecation` identificou a origem do warning Node `DEP0040`: o próprio `actions/setup-node@v5`, tanto no `dist/setup/index.js` quanto no `dist/cache-save/index.js`, não as dependências do app. O workflow foi atualizado para `actions/setup-node@v7.2.0`, fixado pelo SHA `8fccf151e3ba8038c300f83b40c8fd1e94f9c5ce`.

CI `50686095695` (run 104) aprovado: Vitest 15/15, Playwright 3/3, compilação TypeScript/Vite; nenhum warning DEP0040. O único aviso restante foi npm `whatwg-encoding@3.1.1` deprecated, dependência transitiva de teste, não bloqueante. Instrumentação temporária removida; CI limpo pendente.


### CI web 106 — dependências e depreciações resolvidas

CI `50686479995` (run 106), commit `6c0d8cd5d5c24eb17d6f8c494c1acb8286b659e3`: SUCCESS — Vitest 15/15, Playwright 3/3, TypeScript/Vite build. Nenhum warning DEP0040 nem npm deprecated. A origem de DEP0040 era `actions/setup-node@v5`, substituída por v7.2.0 fixada por SHA; `jsdom` atualizado de 26.1.0 para 31.3.0, removendo a dependência transitiva `whatwg-encoding@3.1.1`. Instrumentação temporária foi removida do workflow.


### Painel público — recuperação após reconexão SignalR

A função de recuperação do painel foi extraída para `recuperarPainelPublicoAposReconexao`: reinscreve a rodada no grupo SignalR e, em seguida, chama o carregamento HTTP do estado público atual. Foram adicionados testes para garantir a ordem e para não marcar o painel como recuperado quando a reinscrição falha. Commit `85e06a7f5c82402c855f884aa94bffa238b9550a`; CI web `50686886099` (run 108) pendente. O E2E com servidor/API real ainda não foi implementado.


### CI web 108 — recuperação do painel público

CI `50686886099` (run 108), commit `85e06a7f5c82402c855f884aa94bffa238b9550a`: SUCCESS — Vitest 17/17, Playwright 3/3 e build. O helper `recuperarPainelPublicoAposReconexao` reinscreve a rodada no SignalR e só então consulta novamente o endpoint HTTP de estado; teste adicional confirma que falha de reinscrição não marca o painel como recuperado. Sem avisos de depreciação.

Ainda pendente: E2E dedicado de reconexão com API/servidor real, reinício do servidor com estado persistido e recuperação de eventos Outbox pendentes.


## Atualização de continuidade — CI servidor 495 e CI web 108

**Servidor — CI 50687117226**, commit `6590b196ada8b530a3a94175ed9028e451c49300`: SUCCESS; PostgreSQL 73/73, domínio 42/42, API HTTP 51/51, total **166/166**, sem falhas/ignorados e sem warnings de compilador/MSBuild/NuGet. Backup/restauração PostgreSQL 18 descartável aprovados. Artefatos: testes `17390428631`; backup/restore `17390846088`.

A integração HTTP em banco descartável executa migrations e scripts de privilégios, inicia a API como `nea_loto_runtime`, cria/atualiza/lista sala, cria rodada e consulta o painel público; troca para `nea_loto_audit_reader`, consulta eventos e confirma negação de UPDATE.

**Web — CI 50686886099**, commit `85e06a7f5c82402c855f884aa94bffa238b9550a`: SUCCESS; Vitest **17/17**, Playwright **3/3**, build TypeScript/Vite aprovado. A recuperação do painel reinscreve a rodada no SignalR antes de consultar novamente o estado via HTTP. Ainda não há E2E com servidor/API real, nem teste de reinício do servidor e recuperação de Outbox.

Os testes OIDC/JWKS RSA/RS256 e refresh de chave também estão presentes no commit do CI servidor 495, mas usam provedor local efêmero. Neon persistente sem alterações; branches separadas; **PRODUCTION: HOLD**.


### Complemento — Outbox, SignalR e isolamento de salas

Na suíte PostgreSQL do CI servidor 495 há integração do publicador Outbox real com SignalR e Kestrel: bola sorteada em sala pública é entregue ao grupo correto; o banco confirma a mensagem como publicada; o payload público não inclui dados privados. O teste também associa artificialmente a conexão a um grupo de sala privada e confirma que o publicador não envia o evento privado ao painel público. O Hub possui testes adicionais com WebSocket real e reconexão após substituição de host.

A cobertura de lease/expiração e recuperação de reserva da Outbox existe em testes de persistência. Continua pendente um E2E que reinicie o processo completo da API e observe, via SignalR, a recuperação de mensagens Outbox pendentes; também falta homologação integrada com provedor de identidade externo.


### CI servidor 493 — recuperação Outbox após lease abandonado

Commit `98c727d66f7b9a38bbac5c6fee7fec9f5c54afb5`, CI `50765046070`: SUCCESS — PostgreSQL 73/73, domínio 42/42, API HTTP 51/51 (**166/166**), sem falhas/ignorados e sem warnings de compilador/MSBuild/NuGet. Backup/restauração PostgreSQL 18 descartável aprovados. Artefatos: testes `17422830238`; backup/restore `17422371213`.

O teste integrado Outbox→SignalR agora simula publicador interrompido após reserva, expira o lease e inicia o publicador seguinte. A mensagem é recuperada, enviada ao grupo público e marcada como publicada; o publicador antigo não consegue confirmar a reserva perdida. Isolamento de sala privada e payload sem dados privados continuam validados.

A simulação usa banco descartável e lease expirado; ainda não mata/reinicia o processo completo da API. Neon persistente sem alterações; **PRODUCTION: HOLD**.


### Revisão do estado real das modalidades de premiação

A matriz de rastreabilidade e a lista de pendências foram corrigidas após inspeção do código da branch `platform/online-foundation`:
- Linha e Bingo principal são padrões padrão da rodada; Acumulado é sempre habilitado e sua elegibilidade por bola está implementada.
- Quadra e Dupla-Linha são opcionais, configuráveis antes da primeira bola; Quadra usa as posições compactas `[0,4,10,14]`.
- Bingo Consolação é opcional e é avaliado na bola imediatamente posterior ao Bingo principal, excluindo as cartelas que já venceram o Bingo principal.
- Todos os ganhadores no mesmo corte são persistidos; o rateio financeiro não está implementado.
- TOP BOLA não possui etapa própria na implementação atual: o código o menciona apenas junto ao resultado do Acumulado. Duplo-Loto não existe no código atual; ambos exigem confirmação de regras no legado antes de implementação.
- Percentuais, valores, unidade de rateio, arredondamento e transporte de saldo continuam pendentes; não foram inventados.

Testes PostgreSQL existentes cobrem Quadra simultânea nos quatro cantos, Dupla-Linha, Consolação, Bingo na bola 90 e elegibilidade do Acumulado na faixa de 40 bolas. A implementação de saldo entre rodadas permanece pendente.
