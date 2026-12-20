# Especificação técnica — agendamento de rodadas

**Projeto:** NEA Loto Bingo Online  
**Estado:** requisito funcional aprovado; implementação inicial concluída; homologação pendente  
**Idioma:** português do Brasil  
**Produção:** HOLD

## 1. Requisito confirmado

O usuário confirmou que o agendamento de rodadas deve estar habilitado. O mínimo de participantes continua sendo dois jogadores distintos e ativos por rodada.

## 2. Comportamento operacional adotado

Para evitar que o relógio inicie um sorteio sem participantes ou sem supervisão operacional, o horário agendado representa a **abertura programada da rodada para entrada/participação**, e não a publicação automática da primeira bola.

Fluxo proposto:

1. Administrador/operador cria a rodada e define data e hora previstas.
2. A data/hora é recebida com fuso explícito e normalizada para UTC.
3. O agendamento fica persistido e auditável, associado à rodada.
4. Ao atingir o horário, um trabalhador de segundo plano processa o agendamento de forma idempotente e abre a rodada, se ela ainda estiver em estado compatível.
5. A abertura não inicia o sorteio nem publica bolas.
6. O operador inicia o sorteio por ação explícita.
7. A transição para `SORTEANDO` continua bloqueada enquanto houver menos de dois jogadores distintos e ativos.
8. Se a rodada tiver sido cancelada ou alterada para estado incompatível antes do horário, o agendamento não a reabre; registra-se o resultado de cancelamento/obsolescência.
9. Atraso ou reinício do servidor não perde o agendamento: o trabalhador busca também agendamentos vencidos ainda não processados.

## 3. Regras de integridade

- Um agendamento ativo por rodada; alterações geram evento auditável.
- A execução deve ser idempotente, inclusive com múltiplas instâncias do servidor.
- A reserva/claim do agendamento deve usar transação e bloqueio PostgreSQL, sem depender apenas de memória.
- A execução deve verificar o estado atual da rodada dentro da mesma transação.
- O agendador nunca deve contornar a máquina de estados.
- O agendador nunca deve contornar o mínimo de dois jogadores na transição para `SORTEANDO`.
- Datas persistidas em `TIMESTAMPTZ`, apresentadas na interface no fuso do usuário.
- O relógio do servidor deve ser UTC; horário local nunca deve ser armazenado sem offset/fuso.
- Cancelamento e reagendamento devem preservar histórico; não apagar registros auditáveis.
- A falha de uma rodada não pode interromper o processamento de outros agendamentos.

## 4. Estados técnicos sugeridos

- `AGENDADO`: aguardando o horário.
- `PROCESSANDO`: reservado por trabalhador com lease.
- `EXECUTADO`: rodada aberta pelo trabalhador.
- `CANCELADO`: cancelamento explícito.
- `OBSOLETO`: rodada já não aceita abertura programada.
- `FALHA_REPROCESSAVEL`: falha transitória; elegível para nova tentativa.

Os estados definitivos, política de lease, backoff e retenção serão materializados na migration e nos testes de integração.

## 5. Contratos de API previstos

- Criar agendamento para uma rodada.
- Consultar agendamento de uma rodada.
- Listar agendamentos por período e estado, com paginação.
- Reagendar antes da execução.
- Cancelar antes da execução.
- Consultar histórico de tentativas e resultado.
- Operações de escrita restritas a administrador/operador; jogador consulta apenas dados públicos permitidos.

## 6. Critérios obrigatórios de aceite

1. Criar agendamento futuro com offset válido.
2. Rejeitar data inválida, identificador inexistente e estado incompatível.
3. Processar agendamento vencido uma única vez.
4. Duas instâncias concorrentes não podem abrir a mesma rodada duas vezes.
5. Reinício do processo recupera agendamentos vencidos.
6. Cancelamento e reagendamento concorrentes com o trabalhador são serializados.
7. Rodada cancelada não pode ser reaberta.
8. Abertura agendada não sorteia bola automaticamente.
9. O início posterior do sorteio exige dois jogadores distintos e ativos.
10. Auditoria registra ator, datas, tentativas e resultado.
11. Testes usam PostgreSQL descartável; nenhum teste escreve no Neon persistente.
12. Falha crítica impede avanço e mantém Production HOLD.

## 7. Limites

O agendamento não define recorrência, calendário semanal, tolerância de atraso, aviso/notificação ao jogador ou início automático do sorteio. Esses itens não devem ser presumidos nem implementados sem decisão específica. O primeiro escopo será agendamento pontual, com reagendamento e cancelamento auditáveis.

## 8. Sequência de implementação

1. Migration aditiva para agendamentos e histórico/lease.
2. Repositório PostgreSQL com transações, bloqueios e idempotência.
3. Serviço de aplicação e trabalhador hospedado.
4. Rotas REST e autorização.
5. Interface de operador e consulta pública limitada.
6. Testes de concorrência, reinício, recuperação e estados.
7. Atualização da matriz de rastreabilidade e homologação isolada.

**Nenhuma migration foi aplicada ao Neon persistente.**
 

## 9. Estado da implementação — 20/12/2026

A implementação inicial foi publicada em `platform/online-foundation` até o commit `c5889169a66add0fffb36bbb037c51f39ca2fc31`.

Arquivos implementados:
- Migration `022_agendamento_rodadas.sql`: tabelas de agendamento e eventos, índices, restrições e trigger que impede UPDATE/DELETE no histórico.
- `RepositorioAgendamentoRodadaPostgreSQL.cs`: criação, consulta, reagendamento, cancelamento, reserva com `FOR UPDATE SKIP LOCKED`, lease, tentativas e registro de eventos.
- `TrabalhadorAgendamentoRodadas.cs`: processamento em segundo plano; prepara e abre a rodada, sem iniciar sorteio; recuperação de lease expirado.
- `RotasAgendamentoRodadas.cs`: API autenticada para criar, consultar, reagendar e cancelar; exige data/hora ISO 8601 com fuso explícito.
- `Program.cs`: registro do repositório, trabalhador e rotas.
- Testes de integração PostgreSQL: ciclo criar/reagendar/cancelar com histórico, reserva por duas instâncias e abertura sem sorteio.

### Evidência de validação

- Commits intermediários da migration, repositório, trabalhador e rotas tiveram CI verde nos runs `50656231185`, `50656272712`, `50656287325`, `50656308083` e `50656318191` (compilação, testes existentes e backup/restore descartável).
- Primeiro CI com os três novos testes: run `50656362595` — 67/68 testes PostgreSQL. A falha revelou defeito real na finalização: `ExecuteScalarAsync` retornou `DateTime` para `TIMESTAMPTZ`, mas o repositório fazia cast direto para `DateTimeOffset`. A rodada chegava a ABERTA, mas o agendamento permanecia PROCESSANDO; a rotina de registro de falha também encontrava o mesmo cast.
- O teste foi tornado determinístico por meio de um ciclo finito reutilizado pelo trabalhador e pelo teste. O repositório passou a converter explicitamente `DateTime` UTC e `DateTimeOffset`, e a limitar mensagens de falha ao tamanho da coluna.
- CI da correção do cast: run `50657153803`, commit `8fbc514e9288b393715b3f8e90e81eebb9e6adbb`, aguardava execução na última consulta. **Não declarar a suíte completa aprovada até o resultado final.**

### Limitações conhecidas da primeira versão

- A abertura da rodada e a marcação final do agendamento ocorrem em transações separadas; lease + recuperação tornam a operação repetível, mas requerem testes adicionais de queda exatamente entre essas operações.
- Ainda falta teste de recuperação de lease expirado, reagendamento/cancelamento concorrente com reserva, falha transitória e corrida em duas instâncias com a mesma rodada.
- O painel do operador já permite criar, consultar, reagendar e cancelar o agendamento; o CI Web 50657035048 aprovou 8/8 testes e build Vite.
- A lista geral de agendamentos por período/estado e paginação ainda não foi criada; faltam testes E2E de navegador para os controles.
- O agendamento pontual é por rodada existente; não há recorrência/calendário.
- A abertura programada não inicia o sorteio automaticamente.

**Neon persistente não foi modificado. A migration 022 foi executada somente nos bancos PostgreSQL descartáveis do CI.**


## 10. Interface do operador

A tela `PainelOperador` recebeu os controles de agendamento no cartão de cada rodada. O campo `datetime-local` usa o fuso local do navegador e converte o instante para ISO 8601 UTC antes de chamar a API. Ao consultar um agendamento existente, o instante UTC é convertido novamente para o horário local para preencher o campo.

A interface permite criar e reagendar enquanto o estado está `AGENDADO), cancelar com confirmação e visualizar horário/estado. O sorteio permanece uma ação explícita do operador. A validação automatizada web (run `50657035048`, commit `944fd0fe92eeb7e54bda80fb6b880ce568f229f8`) aprovou 8/8 testes existentes e o build de produção Vite. Ainda faltam testes E2E de navegador específicos para agendamento e homologação de fusos/horário de verão.


## 11. Listagem geral de agendamentos — implementação inicial

Foi adicionada à branch de implementação uma consulta geral para operadores:

- `GET /api/v1/agendamentos`.
- Filtros opcionais: `estado`, `de` e `ate`.
- Os filtros temporais exigem ISO 8601 com fuso explícito e são normalizados para UTC.
- Paginação: `pagina` (padrão 1) e `tamanho` (padrão 20, máximo 100).
- Ordenação determinística por horário programado, criação e identificador.
- A contagem total e a página de itens são lidas na mesma transação `REPEATABLE READ`.
- A rota exige papel Operador (administrador ou operador).
- Estados aceitos: AGENDADO, PROCESSANDO, EXECUTADO, CANCELADO, OBSOLETO e FALHA_REPROCESSAVEL.

Teste de integração criado para filtro por estado/período, ordenação, paginação e total consistente. Commit de implementação/teste: `9c447c42f96a5f3f78a1f9210de6ac9156755759`. CI `50662022423` pendente de conclusão na última verificação. Não considerar homologado antes do resultado do CI e E2E de navegador.


## 12. Interface da listagem geral

A interface do PainelOperador foi ampliada para consumir a listagem geral de agendamentos:

- Filtros por estado e intervalo de data/hora local.
- Conversão dos filtros locais para ISO 8601 UTC antes da chamada à API.
- Exibição de rodada, horário programado no fuso local, estado e tentativas.
- Exibição de detalhe de falha quando fornecido pela API.
- Navegação anterior/próxima página e total de registros.
- Ação para abrir a rodada correspondente no painel operacional.

Commit da interface: `85ed3f98617da6c27907e05186312f2144ff4a35`. CI Web `50662211974` pendente na última verificação. Homologação visual e E2E de navegador continuam pendentes.


## 13. E2E de navegador — implementação em validação

Foi criado um harness de navegador isolado com Playwright/Chromium para o painel do operador. O harness usa respostas HTTP controladas, não credenciais reais nem banco persistente.

Cenários automatizados:

- carregamento automático da listagem ao abrir o painel;
- navegação entre páginas e total de registros;
- filtro por estado;
- conversão de data/hora local de `America/Sao_Paulo` para UTC;
- validação dos parâmetros transmitidos à API.

O workflow instala Chromium e executa esses cenários depois dos testes unitários e do build. Commit inicial do workflow/harness: `8a34b0a297cc1506ba5276fcca84b8bc02fe5c59`. A primeira execução `50664740571` falhou em um seletor Playwright ambíguo (`getByLabel("De")`), enquanto o cenário de carregamento/paginação passou; os testes unitários 11/11 e o build passaram. A correção de teste foi registrada em `b9e89a5fa5fb81478452a66e8389e3cddb3267ca`, usando correspondência exata nos campos `De` e `Até`. Nova execução `50665713656`, commit `b9e89a5fa5fb81478452a66e8389e3cddb3267ca`: SUCCESS. Playwright/Chromium 2/2 E2E aprovados; testes unitários web 11/11; build TypeScript/Vite aprovado. O cenário validou os filtros e a conversão 10:00/11:00 de `America/Sao_Paulo` para 13:00/14:00 UTC. Permanece pendente a homologação com OIDC real, PostgreSQL/Neon, recuperação e multiplataforma. A aprovação desses testes não substitui E2E com OIDC real, PostgreSQL/Neon, testes de recuperação ou homologação multiplataforma.


## 14. Validação E2E CRUD e concorrência — 20/12/2026

A validação do fluxo de agendamento foi ampliada para cobrir o ciclo CRUD no navegador e concorrência no servidor.

- Branch de implementação: `platform/online-foundation`.
- Web: commit `678d681437ccc668f5f4540b42e849ecd8bfd274`, workflow `50667413693` SUCCESS. Testes unitários: 11/11; Playwright/Chromium: 3/3; TypeScript/Vite build: SUCCESS.
- E2E de navegador: carregamento automático, paginação, filtros por estado e intervalo de data/hora, conversão de `America/Sao_Paulo` para UTC, criação (POST), reagendamento (PUT) e cancelamento (DELETE). O cenário CRUD verificou a ordem GET/POST/PUT/DELETE e a conversão de 10:00 local para 13:00Z e 11:00 local para 14:00Z.
- Servidor: commit `44dab1877090cf7fd9b64eef3f1cccbc45422fed`, workflow `50667375658` SUCCESS. PostgreSQL: 72/72; domínio: 42/42; API HTTP: 33/33; total 147/147, sem falhas/ignorados.
- O teste `ReagendamentoECancelamentoConcorrentesSaoSerializados` foi aprovado. Também passaram `DuasInstanciasNaoReservamMesmoAgendamento`, `ReservaExpiradaPermiteRecuperacaoEImpedeConfirmacaoDoPublicadorAntigo` e `TrabalhadorAbreRodadaAgendadaSemIniciarSorteio`.
- Backup/restauração PostgreSQL 18 descartável: SUCCESS.

**Limites:** E2E usa harness e respostas HTTP controladas; não é homologação com OIDC real, Neon persistente, fuso/DST completo, dispositivos reais ou operação de produção. O aviso Node `DEP0040`/punycode e avisos não bloqueantes de dependências/build permanecem registrados. Production HOLD; migration 022 não aplicada ao Neon persistente.


### Recuperação após queda entre abertura e confirmação — evidência adicional

Foi criado o teste `AgendadorFinalizaRodadaAbertaQuandoProcessoCaiAntesDeConfirmarAgendamento`, que prepara a rodada em `ABERTA`, simula lease de trabalhador anterior expirado e executa um novo trabalhador. O teste verifica que o agendamento termina em `EXECUTADO`, a rodada permanece `ABERTA`, nenhuma bola é sorteada e a tentativa é contabilizada.

- Commit servidor: `e48217bf7ecb629384a33642019152f1b077e926`.
- CI `50669213863`: SUCCESS — PostgreSQL 73/73, domínio 42/42, API HTTP 33/33; total 148/148; zero falhas/ignorados; builds sem warnings/errors; backup/restauração PostgreSQL 18 descartável SUCCESS.

Esse teste cobre a recuperação lógica da janela de falha descrita; não substitui um ensaio de encerramento abrupto de processo em ambiente hospedado.


## 15. Validação de transições de fuso horário — 20/12/2026

O painel passou a converter `datetime-local` usando validação explícita do fuso local do navegador. A conversão rejeita horários inexistentes (salto do relógio) e horários ambíguos (hora repetida), em vez de permitir que o runtime escolha silenciosamente um instante. A mesma função é usada nos filtros da listagem e na criação/reagendamento.

- Testes unitários adicionados para São Paulo, horário inexistente, horário ambíguo e horário válido após transição.
- Web commit validado: `0fd415c370283c219f633b3137badd97d1fc86e6`.
- CI Web `50669543681`: SUCCESS — 15/15 testes unitários, 3/3 Playwright E2E, build TypeScript/Vite e instalação/execução Chromium aprovados.

A cobertura de DST é unitária, com fuso controlado no ambiente de teste. Ainda falta homologar dispositivos e navegadores reais em diferentes fusos e verificar experiência de usuário para a mensagem de horário ambíguo/inexistente. O aviso Node `DEP0040`/punycode continua não bloqueante e pendente de atualização da dependência transitiva.
