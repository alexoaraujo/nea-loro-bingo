# NEA Loto Bingo Online — Fase 01: descoberta e auditoria inicial

Data-base: 19/12/2026  
Repositório: `alexoaraujo/nea-loro-bingo`  
Ramificação de trabalho: `platform/online-foundation`  
Base de `main`: `de2675c0f94c1c0ecb40ca1c82f51c7bded2bbeb`  
Produção: **BLOQUEADA**

## 1. Objetivo e limites

Estabelecer uma linha de base verificável para a plataforma de bingo on-line destinada ao entretenimento. Não presumir apostas, dinheiro real, carteira, depósitos, saques ou pagamentos.

A auditoria desta fase é documental e de repositório. Não equivale à auditoria integral de todos os binários nem a testes de execução do futuro servidor.

## 2. Estado do repositório NEA

Ramificações observadas em 19/12/2026:

| Ramificação | Revisão observada | Observação |
|---|---|---|
| `main` | `de2675c0f94c1c0ecb40ca1c82f51c7bded2bbeb` | Base preservada; não alterar diretamente |
| `desktop/alterarconfig-pyside6` | `78d2220641e2add1cbaaf076eb498b1eb28be97e` | Aplicativo de computador independente |
| `desktop/sorteio-pyside6` | `8cbdb08f96a1d3afc818609b55ff39dce844f9d2` | Aplicativo de computador independente |
| `desktop/gerencial-pyside6` | `5523945293ade2b917a2e1b99df8a16f75e9f267` | Aplicativo de computador independente |
| `platform/online-foundation` | Em evolução | Plataforma on-line isolada |

A solicitação de integração nº 1, AlterarConfig, está incorporada em `main`. Não alterar diretamente `main` nesta fase.

## 3. Inventário técnico existente

- Três projetos independentes: `projects/alterarconfig`, `projects/sorteio` e `projects/gerencial`.
- Python, PySide6 e Qt Designer.
- Rotinas de integração contínua para testes dos três projetos e verificação de execução no Windows.
- A árvore examinada de `main` não contém servidor ASP.NET Core, cliente React, API REST, SignalR/WebSocket ou migrações PostgreSQL da plataforma on-line.

### Estado das reconstruções

**AlterarConfig:** reconstrução inicial disponível. Equivalência dinâmica do CRIPTO VB6, comportamento do Registro e expansão de StrConexao ainda dependem de comparação isolada no Windows. Não habilitar conexão SQL real por inferência.

**Sorteio:** telas e diálogos recuperados. Controles ActiveX de cartela/painel ainda são substitutos provisórios; comandos operacionais permanecem desabilitados. Não executar sorteio real nessa aplicação.

**Gerencial:** estrutura MDI e inventário inicial disponíveis; formulários operacionais ainda dependem de recuperação.

Os três aplicativos serão preservados. A plataforma on-line terá módulos próprios e futura integração por contratos HTTP/SignalR, nunca por acesso direto do cliente ao banco.

## 4. Capacidades on-line ainda não implementadas

Servidor central, API REST, comunicação em tempo real, motor on-line, banco e migrações de domínio, autenticação, usuários, salas, sessões, rodadas, cartelas, marcações, validação de ganhadores, premiações, auditoria, painel público e integração contínua específica ainda não foram implementados.

## 5. Evidências do legado

Na ramificação `decompiler` de `alexoaraujo/sorteio`, revisão `815a708848501c6039d9c84e9c52fc0d6fef65ac`, foram localizados fontes VB6, formulários, desmontagens x86, contratos COM/ActiveX, relatórios SQL e documentação de procedimentos.

Fatos confirmados estaticamente:
1. O vetor legado contém números de 1 a 90 e usa Fisher–Yates descendente com `Randomize/Rnd` do VB6; não é CSPRNG.
2. O cliente chama o vínculo ADO de `sp_SORTEIO`, com parâmetros de entrada e saída. O corpo T-SQL não foi recuperado.
3. O cliente chama `sp_FinalizaRodada`, consulta `GanhadoresRodada` e atualiza `Jogador.Premios`; atomicidade e idempotência não foram comprovadas.
4. `ctrlCartela15.ocx` recebe 15 posições e processa três grupos de cinco.
5. `Sorteado(Long)` aplica realce visual; isso não prova regra vencedora.
6. A página `Jogo_Ganhador.asp` apresenta códigos 10 e 11 como Linha e Bingo naquele fluxo; não revela o catálogo completo nem as máscaras.
7. Foram identificados contratos de interrupção/retomada, mas os corpos SQL e efeitos internos não foram recuperados.
8. O fluxo legado de efetivação de cartelas não autoriza implementar compra ou pagamento no MVP.

O repositório `alexoaraujo/loto` contém diferentes subsistemas e modalidades. Não presumir que os contratos sejam intercambiáveis. A concatenação de parâmetros da consulta em SQL na página ASP de ganhadores foi registrada como risco; o novo sistema usará consultas parametrizadas.

## 6. Banco legado — evidência limitada

O clone PostgreSQL `dbbingo`, no projeto Neon `sorteio`, foi descrito em relatório anterior como contendo 177 tabelas e 788 restrições, sem chaves primárias, estrangeiras, unicidade, índices ou rotinas no catálogo consultado. As tabelas críticas examinadas estavam vazias.

Isso descreve somente o clone auditado, não o SQL Server original. Nenhuma conexão ao clone ou ao SQL Server será aberta pela nova plataforma.

## 7. Decisões aprovadas pelo responsável do produto

- Modalidade do MVP: **LOTO de 90 bolas**, universo de 1 a 90, sem repetição na rodada.
- Estrutura da cartela: **15 posições numéricas em três grupos de cinco**.
- O agrupamento não define, por si só, padrão vencedor.
- Distribuição numérica, geometria final e padrões de vitória ainda não foram aprovados.

## 8. Banco novo Neon e isolamento

Foi provisionado o projeto exclusivo `nea-loto-bingo-online`, identificador `red-violet-87288642`, região `aws-sa-east-1`, PostgreSQL 18.7, ramificação `main`, banco `nea_loto_bingo`. A inspeção somente de leitura confirmou esquema `public` sem tabelas ou visões de negócio. Nenhuma instrução de definição ou manipulação de dados foi executada.

É proibido conectar a aplicação, migrações, testes ou clientes ao SQL Server legado, ao projeto Neon `sorteio` ou ao clone `dbbingo`. Comparações somente documentais. A proteção da ramificação não está disponível no plano Neon atual.

## 9. Critérios de aceite da Fase 01

- [x] Repositório, ramificações e inventário inicial verificados.
- [x] Aplicativos desktop e separação da plataforma on-line documentados.
- [x] Evidências iniciais de SORTEIO e LOTO/Lotogames registradas.
- [x] Modalidade LOTO 90 aprovada.
- [x] Cartela com 15 posições em três grupos de cinco aprovada.
- [x] Banco Neon exclusivo provisionado e inspecionado.
- [x] Política de isolamento do legado documentada.
- [x] Modelo de dados conceitual e catálogo inicial de interface publicados.
- [ ] Distribuição numérica e geometria da cartela aprovadas.
- [ ] Máscaras e padrões vencedores aprovados.
- [ ] Empates, reivindicações e encerramento aprovados.
- [ ] Matriz de papéis e permissões aprovada.
- [ ] Arquitetura, identidade, hospedagem e metas operacionais aprovadas.
- [ ] Modelo de ameaças revisado.
- [ ] Matriz de rastreabilidade aprovada.

## 10. Resultado

**Fase 01: PARCIALMENTE CONCLUÍDA.** A descoberta documental e os modelos iniciais estão publicados. A fase permanece aberta por decisões funcionais e operacionais ainda não aprovadas.

Nenhum teste do backend, banco de aplicação, comunicação em tempo real ou fluxo de bingo foi executado. Nenhuma migração foi aplicada. Produção permanece bloqueada.

Documentos complementares:
- [Evidências de cartela, sorteio e apuração](EVIDENCIAS-LEGADAS-CARTELA-SORTEIO-APURACAO.md)
- [Comparação dos dados e novo modelo](COMPARACAO-DADOS-E-NOVO-MODELO.md)
- [Linha de base do banco Neon](BASE-NEON-ISOLAMENTO-LEGADO.md)


## 11. Padronização obrigatória de idioma — 19/12/2026

Por determinação do responsável pelo produto, o idioma oficial de todo o projeto é **português do Brasil (pt-BR)**. Os documentos técnicos da plataforma on-line foram publicados em versões pt-BR, com nomes de arquivos em português, e os documentos dos três aplicativos de computador também foram traduzidos e tiveram seus nomes de arquivo padronizados.

A regra abrange documentação, requisitos, decisões, relatórios, manuais, telas, mensagens, validações, comentários e instruções operacionais. Novos nomes de classes, métodos, variáveis, tabelas e campos devem preferir português do Brasil sem acentos, salvo exigência de biblioteca, protocolo ou contrato externo. Identificadores históricos, nomes de bibliotecas, protocolos, APIs e artefatos legados são preservados literalmente quando necessários à compatibilidade.

O índice oficial é [INDICE-DOCUMENTACAO-PT-BR.md](INDICE-DOCUMENTACAO-PT-BR.md). A tradução documental não altera código executável, contratos históricos nem resultados de testes; a revisão de textos de interface e mensagens será critério de aceite nas fases de implementação.

## 12. Atualização de descoberta — catálogo de jogadas e finalização (19/12/2026)

A leitura adicional dos artefatos recuperados de `alexoaraujo/sorteio@decompiler` identificou a função VB6 reconstruída `DescJogadaRecuperada`, com os códigos 10 e 11 descritos como **Quina** e **Loto**. Isso diverge dos rótulos **Linha** e **Bingo** encontrados na página ASP `Jogo_Ganhador.asp`. A divergência está registrada como ambiguidade entre subsistemas; nenhum desses códigos será adotado como padrão vencedor do NEA.

Também foram detalhados os parâmetros de entrada e saída do binder `sp_SORTEIO` e o fluxo parcial de `FinalizarRodada`. O corpo T-SQL das procedures não foi recuperado, e não há comprovação de atomicidade ou idempotência do fluxo legado de atualização de prêmios.

A documentação complementar está em [Reconciliação do catálogo de jogadas e da finalização](RECONCILIACAO-CATALOGO-JOGADAS-E-APURACAO.md).

**Efeito sobre o aceite:** os itens de distribuição de cartelas, máscaras vencedoras, empates, reivindicações e encerramento continuam pendentes. Esta descoberta amplia a rastreabilidade, mas não libera a implementação da apuração. Nenhum teste de aplicação ou operação de banco foi executado nesta atualização.


## 13. Revisão de situação após a descoberta — 19/12/2026

A seção 4 e o resultado da seção 10 registram corretamente o estado observado na data da descoberta. Eles não devem ser interpretados como descrição do estado atual da plataforma. Após a linha de base inicial, a branch `platform/online-foundation` recebeu implementação substancial do servidor .NET 10, persistência PostgreSQL, API REST, SignalR, aplicação React/PWA e testes automatizados.

### Implementações posteriores verificadas no repositório

- Domínio de sorteio LOTO 90 com CSPRNG, cartelas 3x9 e visão compacta 3x5.
- Persistência transacional de bolas, eventos da rodada e Outbox.
- Salas, participantes, jogadores, cartelas, marcações manuais auditáveis e apuração tradicional.
- Encerramento automático por cartela cheia ou por 90 bolas sem cartela cheia.
- API autenticada com políticas de papéis e Hub SignalR autenticado.
- Recuperação de eventos por cursor e painéis web de jogador, operador, auditor e público.
- Migrations 001–011 criadas e exercitadas no PostgreSQL descartável do CI.

### Evidência de testes posterior à descoberta

Na execução GitHub Actions do servidor **run 227** (ID `50544075269`), o CI terminou com sucesso: 33 testes de integração PostgreSQL, 25 testes de domínio e 6 testes HTTP, totalizando **64/64**. A execução web **run 59** (ID `50543313435`) terminou com sucesso, com 3/3 testes e build Vite.

Esses resultados comprovam somente os testes executados no ambiente efêmero do CI. Não comprovam OIDC com tenant real, implantação, aplicação de migrations no Neon, SignalR em rede real, recuperação após falha de infraestrutura ou homologação multiplataforma.

### Estado atual do Neon e limites

A inspeção de leitura do projeto exclusivo `nea-loto-bingo-online`, branch `main`, banco `nea_loto_bingo`, continua mostrando somente o schema `public`, sem tabelas de aplicação e sem dados gravados. As migrations 001–011 **não foram aplicadas**. O SQL Server legado, o projeto Neon `sorteio` e o clone `dbbingo` permanecem fora do caminho de conexão da nova aplicação.

**Resultado atualizado:** a descoberta documental permanece parcialmente concluída quanto às decisões funcionais e operacionais; a implementação posterior avançou substancialmente, mas homologação integrada e produção continuam bloqueadas. Consultar [Pendências técnicas e políticas provisórias](PENDENCIAS-TECNICAS-E-POLITICAS-PROVISORIAS.md) para o estado vivo.


## 14. Atualização de continuidade — evidências de 19/12/2026

Esta seção atualiza o estado da implementação após as evidências históricas registradas na seção 13. Os números e resultados da seção 13 permanecem como registro da execução antiga, não como a contagem atual.

### Implementação e migrations

A branch `platform/online-foundation` evoluiu até a revisão funcional `226404d023933f1a70d58c4c427fd48a1f1cc1d1`, com servidor .NET 10, API REST, SignalR, React/PWA, salas, rodadas, cartelas, marcação automática, apuração tradicional, auditoria e Outbox transacional. As migrations de persistência agora vão de **001 a 019**, incluindo proteção de registros auditáveis, política de retentativa e reativação administrativa auditável da Outbox.

A cartela implementada possui 15 números em matriz 3x9, cinco por linha, com uma visão compacta 3x5 derivada das mesmas posições. O gerador usa `RandomNumberGenerator`. A regra de premiação tradicional implementada reconhece uma linha, duas linhas e cartela cheia. A equivalência visual e estatística com o controle ActiveX legado ainda não está certificada.

### CI mais recente consultado

- Run **50572009578** (run number 336): SUCCESS.
- PostgreSQL: 52/52; domínio: 36/36; API HTTP: 18/18.
- Total: **106/106 testes aprovados**.
- Compilações sem avisos ou erros.
- Job de backup/restauração PostgreSQL 18 descartável: SUCCESS.
- Testes de falha de conexão e ausência de configuração PostgreSQL: rota de negócio 503; identidade 200; saúde 200; prontidão 503.
- A primeira execução do cenário sem configuração (50571809337) falhou em 4/18 HTTP por inferência de parâmetros de serviço. A causa foi corrigida com `[FromServices]` explícito nas rotas e a suíte integral foi reexecutada com sucesso. Os runs intermediários 327–335 também falharam porque os atributos foram aplicados por arquivo em commits sucessivos; o run 336 validou o conjunto completo de dez áreas de rotas e 20 parâmetros anotados.

### Neon exclusivo

A inspeção somente de leitura confirmou o projeto `nea-loto-bingo-online`, ID `red-violet-87288642`, PostgreSQL 18, branch `main` (`br-fragrant-bird-b6uvmxao`) e banco `nea_loto_bingo`. O banco contém somente o schema `public`, sem tabelas de negócio. As migrations 001–019 e o script de papéis mínimos **não foram aplicados**. Nenhum dado foi gravado nesta inspeção.

### Pendências que mantêm a fase e produção bloqueadas

- Tenant OIDC real, tokens válidos e testes de emissor, audiência, assinatura, expiração e rotação de chaves.
- Testes reais de transporte SignalR, reconexão, perda de rede e deduplicação no navegador.
- E2E de navegador, acessibilidade e homologação em dispositivos físicos.
- Revisão e aplicação controlada das migrations e papéis no Neon, somente no plano autorizado de homologação.
- Métricas, alertas, observabilidade, cadeia de hashes, exportação de auditoria e procedimentos operacionais.
- Aprovação funcional final da cartela, padrões tradicionais, empates, rateio e encerramento.

**Resultado:** a implementação e o CI avançaram substancialmente, mas a Fase 01 permanece parcial quanto às aprovações funcionais/operacionais e a homologação integrada não foi concluída. **PRODUCTION: HOLD.** Não conectar ao SQL Server legado, ao projeto Neon `sorteio` ou ao clone `dbbingo`.
