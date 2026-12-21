# Matriz de rastreabilidade — referência funcional do Sorteio.exe

**Referência de origem:** `Referencia_Tecnica_Completa_Sorteio_Bingo.docx`, versão 1.0, 19/12/2026.  
**Código avaliado:** branch `platform/online-foundation`, commit `b9e89a5fa5fb81478452a66e8389e3cddb3267ca`.  
**Última validação servidor:** CI `50672958070` — 155/155 testes. **Última validação web/E2E:** CI `50669543681` — 15/15 testes unitários + 3/3 E2E + build aprovado.  
**Idioma:** português do Brasil.  
**Estado do produto:** desenvolvimento; Production HOLD.

## 1. Legenda

- **Implementado e testado:** existe código e teste automatizado correspondente no escopo indicado.
- **Implementado parcialmente:** há uma parte do fluxo, mas faltam regras, estados ou validações da referência.
- **Não implementado:** não há fluxo completo no código avaliado.
- **Pendente de confirmação:** a referência histórica menciona a regra, mas ela precisa ser confirmada no legado ou aprovada como nova regra.
- **Fora do escopo atual:** não implementar sem decisão explícita; em especial, não presumir dinheiro real.

A aprovação do CI 371 comprova as suítes executadas, não a homologação integral de todos os requisitos deste documento.

## 2. Matriz funcional

| ID | Requisito da referência | Estado no NEA Loto Bingo | Evidência no código atual | Lacuna / decisão necessária |
|---|---|---|---|---|
| RF-01 | Programar sala e rodada, com ciclo de vida controlado | **Implementação e validação automatizada aprovadas; homologação integrada pendente** | Migration 022; `RepositorioAgendamentoRodadaPostgreSQL`; `TrabalhadorAgendamentoRodadas`; `RotasAgendamentoRodadas`; testes PostgreSQL; PainelOperador; Playwright/Chromium; `converterDataHoraLocalParaUtc` | API criar/consultar/reagendar/cancelar, lease com `SKIP LOCKED`, histórico imutável, abertura sem sorteio e listagem paginada implementados. Servidor CI `50669213863`: PostgreSQL 73/73 + domínio 42/42 + HTTP 33/33 = 148/148. Web CI `50669543681`: 15/15 unitários + 3/3 E2E + build. Testes cobrem concorrência, lease expirado, queda simulada após abertura e horários DST inexistentes/ambíguos. Pendentes: OIDC real, Neon/ambiente hospedado, kill abrupto, dispositivos/fusos reais, observabilidade e recorrência. |
| RF-02 | Cadastro, autenticação e identificação do jogador | **Parcial — camada JWT automatizada; OIDC remoto pendente** | `Program.cs` JwtBearer; políticas RBAC; `JwtBearerValidacaoTests`; CI servidor `50672958070` | Sete testes pelo middleware JwtBearer real cobrem token assinado válido, emissor, audiência, expiração, assinatura e papel; HTTP 40/40. Chave HMAC é exclusiva de teste. Ainda faltam descoberta OIDC/JWKS remoto, assinatura assimétrica/rotação, tenant real, MFA e fluxo login/callback/logout. |
| RF-03 | Participação do jogador na rodada | **Implementado e testado — mínimo de 2 em todos os caminhos de início** | `participantes_rodada`; `RepositorioRodadaPostgreSQL`; `RepositorioParticipacaoRodadaPostgreSQL`; `RepositorioSorteioPostgreSQL`; CI servidor `50664358349` | A transição explícita para `SORTEANDO` e a persistência direta da primeira bola a partir de `ABERTA` exigem dois usuários distintos e não revogados. A contagem ocorre na transação com bloqueio da rodada, serializando com revogação. Testes cobrem zero, um e dois participantes; CI 146/146. Falta ensaio concorrente distribuído específico e regra de entrada tardia. |
| RF-04 | Compra, reserva e confirmação de cartelas | **Não implementado** | Existe distribuição operacional de cartelas, sem compra ou reserva | Não há estados completos de reserva/compra/confirmação, cobrança, expiração ou estorno. Não criar fluxo financeiro por inferência. |
| RF-05 | Catálogo histórico de cartelas distintas | **Pendente de confirmação** | `GeradorCartela15` gera cartelas aleatórias por CSPRNG | A referência menciona catálogo histórico de 24.000 cartelas; esse catálogo não foi reconstruído nem validado. Não impor esse limite ao gerador atual. |
| RF-06 | Matriz tradicional 3x9 e visualização compacta 3x5 | **Implementado e testado** | `Cartela90`, `GeradorCartela15`; testes de domínio | Uma cartela 3x9 com 15 números gera a projeção 3x5 das mesmas linhas; não são duas cartelas independentes. |
| RF-07 | Distribuição e propriedade da cartela por jogador/rodada | **Implementado e testado** | `RotasCartelas`; `RepositorioCartelasPostgreSQL`; migration 006 | Distribuição pelo Operador antes da abertura, participante ativo, associação a rodada e consulta restrita ao proprietário. Compra/reserva não fazem parte desse fluxo. |
| RF-08 | Marcação automática das bolas na cartela | **Implementado e testado** | `RepositorioCartelasPostgreSQL.ListarDoUsuarioComMarcacoesAsync`; testes PostgreSQL validam números e posições marcadas a partir das bolas persistidas | A marcação é calculada como leitura derivada, sem linha independente para cada posição. Isso evita duplicar a fonte de verdade; testar reconexão e consistência do read model em homologação. |
| RF-09 | Marcação manual autorizada e auditável | **Implementado e testado** | `RotasMarcacoesManuais`; migration 009 e 012; testes de integridade | O servidor valida cartela, rodada, número sorteado, autorização e idempotência. É uma capacidade adicional; a política de quem pode solicitar marcação manual deve permanecer explícita. |
| RF-10 | Sorteio de 90 bolas sem repetição | **Implementado e testado** | `Loto90`; `ServicoSorteio`; `RepositorioSorteioPostgreSQL`; migrations 013 e 015 | CSPRNG, limites 1–90, concorrência por rodada, idempotência e rejeição após 90 bolas. Ensaio estatístico de larga escala continua pendente. |
| RF-11 | Persistir a bola antes de publicar e preservar sequência | **Implementado e testado** | Transação do repositório de sorteio; Outbox; migrations 016–019 | Bola, evento, apuração e Outbox são persistidos na mesma transação antes da publicação. Testes adicionais de recuperação sob falha real de processo permanecem necessários. |
| RF-12 | Premiações padrão e especiais | **Parcial — Linha/Bingo e especiais confirmados implementados; Top Bola/Duplo-Loto pendentes de definição** | `ConfiguracaoPremiacaoRodada`; `CatalogoPadroesTradicionais`; `ApuradorTradicionalPostgreSQL`; testes Quadra, Dupla-Linha e Bingo Consolação | Linha horizontal e Bingo principal são padrões da rodada; Acumulado é sempre habilitado com corte de 40 bolas. Quadra opcional usa `[0,4,10,14]`; Dupla-Linha opcional aceita qualquer par de linhas completas; Bingo Consolação opcional é apurado na bola imediatamente posterior ao Bingo principal, excluindo cartelas já vencedoras. Empates são persistidos com todos os ganhadores no mesmo corte. TOP BOLA não possui etapa/categoria própria (aparece apenas no rótulo do resultado do Acumulado); Duplo-Loto não existe na implementação atual e depende de reconstrução/validação do legado e aprovação da regra. Rateio financeiro permanece pendente.
| RF-13 | Identificar todos os ganhadores no mesmo corte | **Implementado e testado** | `ApuradorTradicionalPostgreSQL`; testes de ganhadores simultâneos | O motor avalia todas as cartelas elegíveis no corte da bola e registra múltiplos ganhadores; manter regressão de empate e simultaneidade. |
| RF-14 | Acumulado progressivo entre rodadas, elegibilidade até a 40ª bola e rateio | **Parcial — elegibilidade por rodada implementada; livro-razão e transporte de saldo não implementados** | Migration 021 `resultados_acumulado_rodada`; `ApuradorTradicionalPostgreSQL`; testes 39/40/41 e sem Bingo; especificação `ESPECIFICACAO-LIVRO-RAZAO-ACUMULADO.md` | O código persiste `ELEGIVEL`, `PRESERVADO` ou `SEM_BINGO` com bola/limite/ganhadores. Regra confirmada: elegível até a 40ª inclusive; a partir da 41ª ou sem Bingo, preserva para próxima rodada. Saldo progressivo e fórmula conceitual confirmados: `A_final = A_inicial + C_rodada + R_ajustes - P_acumulado`; unidade de valor indicada = R$. Ainda não há livro-razão, saldo transportado nem cálculo/pagamento. Escopo do fundo, saldo inicial, contribuição, percentuais, aprovação de ajustes, unidade de rateio (cartela/jogador), precisão, arredondamento, sobras, estornos e evidência de pagamento permanecem pendentes. Não implementar wallet, compras, saques ou integração externa por inferência. |
| RF-15 | Reivindicar e validar ganhador | **Implementado parcialmente** | Rotas de apuração e reivindicação; repositório de apuração | Existe reivindicação/validação de identidade e resultado; não equivale a autorização de pagamento nem liquidação de prêmio. |
| RF-16 | Encerrar rodada e registrar motivo | **Implementado e testado** | `RepositorioSorteioPostgreSQL` | Encerramento automático por cartela cheia ou limite de 90 bolas sem ganhador. Regras de encerramento manual, cancelamento e reabertura precisam de matriz própria. |
| RF-17 | Painel público e atualização em tempo real | **Implementado parcialmente** | Rotas do Painel Público; `HubBingo`; publicador Outbox | API, SignalR e publicação existem; faltam E2E de navegador, reconexão em dispositivos reais, latência e homologação multiplataforma. |
| RF-18 | Histórico, auditoria e recuperação após desconexão | **Implementado parcialmente** | Eventos de rodada, auditoria, Outbox e cursor de recuperação; migrations 016–019 | Recuperação paginada e reprocessamento auditável existem; ensaios de interrupção de processo, retenção e restauração completa ainda pendentes. |
| RF-19 | Relatórios gerenciais e auditoria administrativa | **Parcial** | Rotas de auditoria e visibilidade operacional da Outbox | Não existe ainda catálogo completo de relatórios financeiros/operacionais da referência. Relatórios devem respeitar escopo de acesso e LGPD. |
| RF-20 | Backup e restauração | **Parcial** | Workflow CI com `pg_dump -Fc`, checksum e restore | CI valida massa sintética pequena; falta ensaio do schema completo, volume real, RPO/RTO e recuperação do ambiente. |
| RF-21 | Segurança e privilégios mínimos no banco | **Implementado e testado em PostgreSQL descartável** | Scripts 00/01; CI 371; conexões reais dos papéis | Neon real foi apenas inspecionado em leitura. Aplicação dos scripts no Neon permanece bloqueada até autorização e backup. |
| RF-22 | Operação multiplataforma | **Parcial** | React/PWA responsivo e painel público | Não há evidência de homologação integral em Windows, Linux, macOS, Android, iOS, tablets e Smart TVs. |

## 3. Regras da referência que não podem ser presumidas

### 3.1 Mínimo de jogadores

A regra foi confirmada e implementada: mínimo de **dois jogadores distintos e ativos por rodada**. O repositório valida antes da transição para `SORTEANDO`; associação, revogação e início usam bloqueio da linha da rodada. O CI 375 aprovou os testes para zero, um, dois e participante revogado. Falta teste de corrida concorrente distribuída e homologação.

### 3.2 Catálogo de 24.000 cartelas

O gerador atual produz cartelas 3x9 aleatórias com CSPRNG e uma visão 3x5 derivada. Não há catálogo de 24.000 identificadores históricos. É necessário obter a fonte do catálogo e provar unicidade, distribuição por coluna e compatibilidade com o legado antes de importá-lo.

### 3.3 Quina, Loto e modalidades especiais

O regulamento confirmado define Linha horizontal, Bingo principal e Acumulado extra elegível quando o Bingo ocorre até a 40ª bola inclusive. Quadra, Dupla-Linha e Bingo Consolação são especiais opcionais configuráveis antes da rodada; o código e os testes atuais cobrem os três padrões, incluindo a Quadra nos cantos `[0,4,10,14]` e a Consolação na bola seguinte ao Bingo principal. Todos os ganhadores no mesmo corte são persistidos; o rateio monetário ainda não foi implementado. TOP BOLA não tem uma etapa própria na implementação atual; Duplo-Loto ainda requer confirmação no legado e definição formal.

### 3.4 Compra, créditos e pagamentos

O escopo mestre do NEA Loto Bingo trata o sistema como entretenimento e não presume apostas ou dinheiro real. Portanto:
- compra/reserva financeira, saldo, crédito, saque e pagamento não são implementados por inferência;
- distribuição gratuita/operacional de cartelas deve permanecer separada de qualquer carteira;
- qualquer futura funcionalidade financeira exige decisão explícita, análise jurídica, controles de segurança, auditoria e homologação própria.

## 4. Critérios de aceite para fechar as lacunas

1. Implementar o mínimo aprovado de dois jogadores ativos e agendamento; manter entrada tardia e catálogo histórico como itens separados pendentes.
2. Definir estados de cartela não financeiros: criada, distribuída, elegível, cancelada e não elegível, com transições e trilha auditável.
3. Criar testes de marcação automática após cada bola, reconexão e reconstrução integral da cartela usando apenas a sequência persistida.
4. Versionar padrões vencedores e validar empate/simultaneidade em todas as modalidades aprovadas.
5. Implementar a elegibilidade do acumulado e rateio igualitário; definir valores/unidade de prêmio antes de qualquer liquidação. Não criar dinheiro real, carteira ou saque.
6. Ampliar E2E de painel, SignalR, reconexão, autorização e acessibilidade.
7. Executar backup/restauração do schema completo e ensaios de concorrência/carga.
8. Homologar perfis Administrador, Operador, Jogador e Auditor em ambiente isolado.

## 5. Evidências e escopo de validação

- CI 375: 54 testes de persistência/PostgreSQL, 36 de domínio e 18 HTTP — **108/108**, zero falhas/ignorados. Inclui validação do mínimo de dois jogadores.
- CI 371 executou migrations e papéis em PostgreSQL 18 descartável; não foi executado no Neon persistente.
- A pré-checagem do Neon identificou zero tabelas de negócio no schema `public`; nenhum papel ou migration foi criado no Neon.
- A referência DOCX é especificação funcional histórica e não substitui confirmação por código legado, binários, banco ou execução observada.

**Estado final:** a base online está validada no escopo dos testes executados; os requisitos parciais/não implementados permanecem pendentes. **PRODUCTION: HOLD.**


## 6. Decisões funcionais confirmadas em 20/12/2026

- Mínimo de **2 jogadores distintos e ativos** por rodada.
- Agendamento de rodadas habilitado; recorrência não especificada.
- **Linha:** primeiro jogador a completar uma linha horizontal inteira.
- **Bingo:** primeiro jogador a preencher toda a cartela.
- **Acumulado:** prêmio extra somente se o Bingo ocorrer até a 40ª bola, inclusive. A partir da 41ª bola, permanece acumulado para a próxima rodada.
- **Empate:** quando dois ou mais jogadores completarem a mesma categoria na mesma bola, o valor correspondente é dividido igualmente.
- Categorias independentes; apurar vencedores usando a bola e sequência persistidas.
- Dupla-Linha foi confirmada como modalidade especial opcional configurada antes da rodada. Ela não deve ser confundida com um prêmio padrão obrigatório.
- Valores nominais, incremento do acumulado e unidade mínima permanecem pendentes; não inferir dinheiro real.

Essas regras são requisitos aprovados, mas a implementação e homologação correspondentes continuam pendentes. **PRODUCTION: HOLD.**


## 7. Evidência de implementação do mínimo de jogadores — CI 375

- Commit testado: `0c206e54703f30cc99e1ee2964cd71b4c14c8700`.
- Workflow run: `50631331708`, resultado global **SUCCESS**.
- Persistência/PostgreSQL: 54/54.
- Domínio: 36/36.
- API HTTP: 18/18.
- Total: **108/108**, zero falhas, zero ignorados.
- Backup/restauração PostgreSQL 18 descartável: **SUCCESS**.
- Artefato de testes: ID `17367998797`, SHA-256 `5de070af0458e38a4151e5f3fce34ae6793abc48f7ecb9930000ba28b7901f96`.

A aprovação cobre a implementação do mínimo de dois participantes ativos e o conjunto completo de testes do workflow. Não equivale a homologação do produto, teste de carga/concorrência distribuída nem validação no Neon persistente. **PRODUCTION: HOLD.**


## 8. Atualização de evidências — CI 426

- Commit: `4f1a8ad9c7176c02eb91e7ea23d6062eafbb2d87`.
- Workflow run `50645795936`, CI 426: persistência 65/65, domínio 42/42 e API HTTP 33/33 — **140/140**.
- Zero falhas e zero testes ignorados; builds sem warnings/errors.
- Backup/restauração PostgreSQL 18 descartável: SUCCESS.
- Reconexão SignalR após reinício de host validada em teste integrado.
- Esses resultados não homologam o agendamento, que permanece pendente de implementação, nem a operação em Neon persistente ou produção.

**PRODUCTION: HOLD.**


## 9. Implementação inicial do agendamento — evidências e atualização final

- Commit da implementação em avaliação: `8fbc514e9288b393715b3f8e90e81eebb9e6adbb`.
- Migration 022 cria agendamentos e eventos; histórico bloqueia UPDATE/DELETE.
- O repositório reserva agendamentos vencidos com `FOR UPDATE SKIP LOCKED` e lease; o trabalhador recupera lease expirado.
- API autenticada permite criar, consultar, reagendar e cancelar; data/hora exige fuso explícito.
- Testes adicionados: ciclo criar/reagendar/cancelar e histórico; reserva por duas instâncias; abertura da rodada sem iniciar sorteio.
- Runs intermediários de compilação e testes existentes passaram: `50656231185`, `50656272712`, `50656287325`, `50656308083`, `50656318191`.
- Run `50656362595`: 67/68 testes PostgreSQL. A falha expôs cast inválido de `DateTime` para `DateTimeOffset` na finalização do agendamento; corrigido com conversão explícita e ciclo finito de processamento para testes.
- Run `50657153803`: correção do cast em execução/aguardando conclusão no momento do registro.

**Não considerar RF-01 homologado até CI final e testes adicionais. Production HOLD.**


- Interface web: CI `50657035048`, commit `944fd0fe92eeb7e54bda80fb6b880ce568f229f8` — 8/8 testes web e build Vite aprovados.
- O painel local permite criar, reagendar e cancelar; falta E2E específico e listagem geral paginada.
- Correção de conversão de timestamp no backend: commit `8fbc514e9288b393715b3f8e90e81eebb9e6adbb`; CI `50657153803` em execução na última verificação.


## Revisão de aderência — 20/12/2026

- **RF-01 Agendamento:** implementação inicial na branch `platform/online-foundation` (migration 022, repositório com lease, trabalhador, API e painel). CI PostgreSQL do commit `8fbc514e9288b393715b3f8e90e81eebb9e6adbb` permanece em execução; homologação pendente.
- **RF-03 Mínimo de jogadores:** requisito confirmado = dois jogadores distintos e ativos. A transição para `SORTEANDO` valida participantes não revogados; testes cobrem zero, um, dois e revogação. Política de exigir cartela ativa por participante ainda não foi definida.
- **RF-14 Acumulado:** resultado de elegibilidade é persistido por rodada. Bingo até a 40ª bola inclusive = `ELEGIVEL`; após a 40ª = `PRESERVADO`; sem Bingo até a 90ª = `SEM_BINGO`. A migração 021 não cria saldo monetário nem transporta valor entre rodadas.
- **RF-13 Empates:** todas as cartelas vencedoras no mesmo corte são registradas; teste de empate no Bingo principal também verifica o registro conjunto no resultado do Acumulado. O rateio em valor permanece bloqueado por ausência de valor/faixa, unidade de rateio e política de arredondamento.
- **Agendamento UI:** CI web `50657035048` passou com 8/8 testes e build TypeScript/Vite. E2E real de navegador e validação de fuso/DST continuam pendentes.

**Ressalva de homologação:** não confundir elegibilidade auditável com liquidação financeira. Não inferir saldo inicial, contribuição, percentual ou pagamento. Production HOLD; Neon persistente não alterado.


## Complemento de revisão de premiações e migration 022 — 20/12/2026

- O catálogo de padrões implementa Linha como qualquer uma das três linhas horizontais completas da projeção 3x5; a CartelaCheia exige os 15 números. O catálogo de Quadra usa as posições compactas `[0, 4, 10, 14]`, correspondentes ao primeiro e último números ocupados da primeira e da terceira linhas, conforme regra confirmada.
- Dupla-Linha é opcional por configuração de rodada e avalia qualquer par de linhas horizontais completas. Bingo Consolação é opcional e só é apurado na bola imediatamente posterior ao corte do Bingo principal; cartelas já vencedoras no Bingo principal são excluídas.
- Empates: o motor retorna todos os cartões que atingem o mesmo padrão no mesmo corte; a persistência grava todos os ganhadores desse corte.
- A revisão dos logs do CI `50657153803` identificou a falha de sintaxe na função PL/pgSQL da migration 022 (`AS $ ... $;`); corrigida para `AS $$ ... $$;` no commit `ea76cc82aa336ede996f3cb0f2444f3a7d101246`.
- CI pós-correção `50661739337`: backup/restauração PostgreSQL 18 aprovado; compilações da persistência, API e projeto de testes concluídas; execução da suíte de integração PostgreSQL em andamento na última consulta. Domínio e HTTP ainda não executados nessa execução.

**Aceite pendente:** CI completo pós-correção, E2E de navegador, transporte do acumulado entre rodadas e rateio financeiro (sem regra de valores/unidade/arredondamento definida). Production HOLD; sem aplicação no Neon persistente.


### Resultado final de validação da migration 022 e CI servidor

- Commit validado: `ea76cc82aa336ede996f3cb0f2444f3a7d101246`.
- CI `50661739337`: SUCCESS; integração PostgreSQL 69/69, domínio 42/42 e HTTP API 33/33; total 144/144, zero falhas e zero ignorados.
- Backup/restauração PostgreSQL 18 aprovado; build sem warnings/errors.
- A correção do delimitador PL/pgSQL foi exercitada pela suíte PostgreSQL descartável. RF-01 ainda não é homologado integralmente: permanecem E2E de navegador, listagem paginada, fuso/DST, concorrência e recuperação adicional.
- A apuração de Linha, Bingo, Quadra, Dupla-Linha e Bingo Consolação foi revisada no código. O rateio monetário e o transporte de saldo do Acumulado continuam pendentes de regras financeiras explícitas.



### Validação da listagem geral de agendamentos — 20/12/2026

- Servidor: commit `9c447c42f96a5f3f78a1f9210de6ac9156755759`, CI `50662022423` SUCCESS; PostgreSQL 70/70, domínio 42/42, HTTP API 33/33; total 145/145, zero falhas/ignorados, build sem warnings/errors.
- Interface: commit `85ed3f98617da6c27907e05186312f2144ff4a35`, CI `50662211974` SUCCESS; 8/8 testes e TypeScript/Vite build aprovados.
- Compatibilidade do workflow: commit `db60d3285433c8dbb9881b402db8d61a6a58fab3`, CI `50662292369` SUCCESS; actions v5 em Node.js 24. O aviso Node 20 das actions foi eliminado; aviso depreciação `punycode` continua não bloqueante e não foi suprimido.
- A listagem já está no PainelOperador com filtros, estado, período, paginação, total, tentativas, falhas e abertura da rodada. E2E de navegador e homologação visual/móvel continuam pendentes.



### Regra de mínimo de jogadores — proteção em todos os caminhos

- A transição explícita para `SORTEANDO` já exige dois participantes distintos e ativos e possui teste para zero, um, dois e revogação.
- A revisão de dezembro identificou que a primeira bola podia ser persistida diretamente a partir de `ABERTA`, contornando a transição explícita.
- A persistência da primeira bola foi reforçada para repetir a contagem dos participantes ativos dentro da transação que bloqueia a rodada; zero e um são rejeitados, dois são aceitos. Teste de integração dedicado adicionado.
- CI do commit de teste `62c0b762c1e18faac998ce611819cc8ec45311ec` está pendente. A regra só será considerada validada depois do CI integral.


### Aceite do mínimo de jogadores — CI final

- Commit `40acaf1dea47d54c0946fa711d1644cecc362237`; CI `50664358349`: SUCCESS.
- Integração PostgreSQL 71/71, domínio 42/42, HTTP API 33/33; total 146/146, sem falhas ou ignorados.
- Build sem warnings/errors; backup/restauração PostgreSQL 18 aprovado.
- A regra de dois participantes ativos está aplicada tanto na transição explícita para SORTEANDO quanto no caminho direto da primeira bola a partir de ABERTA. Teste dedicado de zero, um e dois participantes aprovado.
- A proteção está validada em ambiente descartável; homologação integrada continua pendente.


## 10. Resultado final da validação do painel e E2E — 20/12/2026

- Correção dos seletores de data/hora Playwright registrada no commit `b9e89a5fa5fb81478452a66e8389e3cddb3267ca`.
- CI Web `50665713656`: SUCCESS; testes unitários 11/11; Playwright/Chromium 2/2; build TypeScript/Vite aprovado.
- Cenários E2E: carregamento automático da listagem, paginação, filtro de estado, intervalo local e conversão de `America/Sao_Paulo` para UTC (10:00 → 13:00Z; 11:00 → 14:00Z).
- O CI servidor `50664358349`, commit `40acaf1dea47d54c0946fa711d1644cecc362237`, validou 71/71 PostgreSQL + 42/42 domínio + 33/33 HTTP = 146/146, zero falhas/ignorados, builds sem warnings/errors e backup/restauração PostgreSQL 18 descartável SUCCESS.
- E2E usa mocks HTTP e harness isolado; não substitui OIDC real, integração persistente, DST, recuperação de processo ou homologação multiplataforma.
- Aviso Node `DEP0040` de `punycode` permanece visível e pendente de identificação da dependência transitiva.

**Production: HOLD. Neon persistente sem alterações.**


## 11. Atualização de rastreabilidade — agendamento validado em CI e E2E (20/12/2026)

### RF-01 — Agendamento de rodadas

**Implementação inicial validada em CI; homologação de produto ainda pendente.**

- Servidor: commit `44dab1877090cf7fd9b64eef3f1cccbc45422fed`, CI `50667375658` SUCCESS — PostgreSQL 72/72, domínio 42/42, API HTTP 33/33; total 147/147, sem falhas/ignorados; build sem warnings/errors; backup/restauração PostgreSQL 18 descartável SUCCESS.
- Web: commit `678d681437ccc668f5f4540b42e849ecd8bfd274`, CI `50667413693` SUCCESS — 11/11 testes unitários, 3/3 Playwright E2E e build TypeScript/Vite.
- E2E cobre listagem automática, paginação, filtros, conversão de horário local de São Paulo para UTC e ciclo de criar/reagendar/cancelar (POST/PUT/DELETE).
- Integração PostgreSQL cobre duas instâncias reservando agendamentos, lease expirado, abertura sem iniciar sorteio e serialização de reagendamento/cancelamento concorrentes.

A validação usa PostgreSQL descartável e harness web com mocks HTTP. Ainda não comprova login OIDC real, integração com Neon persistente, recuperação após queda exatamente entre transações, DST, carga prolongada ou compatibilidade de todos os dispositivos. O agendamento abre a rodada, mas não inicia automaticamente o sorteio. **Production HOLD; Neon persistente sem alterações.**


### Complemento RF-01 — recuperação da janela entre abertura e confirmação

- Commit `e48217bf7ecb629384a33642019152f1b077e926`, CI `50669213863` SUCCESS.
- PostgreSQL 73/73, domínio 42/42 e HTTP API 33/33 — total 148/148.
- O novo teste `AgendadorFinalizaRodadaAbertaQuandoProcessoCaiAntesDeConfirmarAgendamento` valida a recuperação após lease expirado quando a rodada já está `ABERTA` e o agendamento ainda não foi confirmado: o trabalhador finaliza em `EXECUTADO`, não duplica transições e não produz bolas.
- Backup/restauração PostgreSQL 18 descartável SUCCESS; builds sem warnings/errors.

A validação é de integração com banco descartável; não representa teste de queda abrupta em produção. A nova proteção de horários inexistentes/ambíguos em transições DST do painel permanece sob CI web. **Production HOLD; Neon persistente sem alterações.**


## 12. Complemento RF-01 — validação DST no painel

- Implementada função compartilhada `converterDataHoraLocalParaUtc` para filtros, criação e reagendamento.
- Horário inexistente em transição de primavera e horário ambíguo em transição de outono são rejeitados explicitamente; o painel não normaliza silenciosamente o valor.
- Web commit `0fd415c370283c219f633b3137badd97d1fc86e6`, CI `50669543681` SUCCESS: 15/15 testes unitários, 3/3 Playwright E2E, build TypeScript/Vite aprovado.
- Cobertura automatizada de DST executada com fuso controlado em testes unitários; falta homologação manual de browsers/dispositivos reais em fusos distintos.

RF-01 possui validação automatizada do servidor, concorrência, recuperação lógica, ciclo CRUD do painel, filtros e conversão DST. Ainda não está homologado integralmente com OIDC real, ambiente hospedado/Neon, queda abrupta real ou matriz multiplataforma. **Production HOLD; Neon persistente sem alterações.**


## 13. Complemento RF-02 — validação do middleware JWT

- Commit servidor `04b12aa3ea267a6620d94ae971c885fd789c2184`, CI `50672958070` SUCCESS.
- PostgreSQL 73/73, domínio 42/42, HTTP 40/40 — total **155/155**; zero falhas/ignorados.
- Os sete novos cenários executam o middleware JwtBearer real com tokens HMAC assinados por chave local de teste. Cobrem validade, issuer, audience, expiração, assinatura inválida, autorização por papel e ausência de Bearer.
- Builds sem warnings/errors; backup/restauração PostgreSQL 18 descartável SUCCESS.

A validação comprova a camada de validação JWT configurada no middleware. Não comprova descoberta OIDC, JWKS remoto/assimétrico, rotação de chaves, MFA ou tenant real. **RF-02 permanece parcial; Production HOLD.**
