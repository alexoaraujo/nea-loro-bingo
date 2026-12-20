# Matriz de rastreabilidade — referência funcional do Sorteio.exe

**Referência de origem:** `Referencia_Tecnica_Completa_Sorteio_Bingo.docx`, versão 1.0, 19/12/2026.  
**Código avaliado:** branch `platform/online-foundation`, commit `c138e88864355b5e54309fc4b1eb0cf7018be11a`.  
**Última validação CI:** run 371 — 106/106 testes.  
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
| RF-01 | Programar sala e rodada, com ciclo de vida controlado | **Parcial** | Rotas de salas; `RepositorioRodadaPostgreSQL`; máquina de estados | Há criação/transição de rodadas, mas não foi identificado agendamento completo por data/hora, recorrência ou calendário. |
| RF-02 | Cadastro, autenticação e identificação do jogador | **Parcial** | Rotas de jogadores; JWT/OIDC; políticas Jogador/Operador/Administrador | A API usa identidade autenticada e `sub`; falta homologação completa com provedor OIDC real e fluxo de perfil ponta a ponta. |
| RF-03 | Participação do jogador na rodada | **Implementado parcialmente** | `participantes_rodada`; rotas de associação/revogação; migrations 005, 013 e 014 | Associação e revogação existem; regra de mínimo de jogadores e política de entrada tardia ainda não estão configuradas. |
| RF-04 | Compra, reserva e confirmação de cartelas | **Não implementado** | Existe distribuição operacional de cartelas, sem compra ou reserva | Não há estados completos de reserva/compra/confirmação, cobrança, expiração ou estorno. Não criar fluxo financeiro por inferência. |
| RF-05 | Catálogo histórico de cartelas distintas | **Pendente de confirmação** | `GeradorCartela15` gera cartelas aleatórias por CSPRNG | A referência menciona catálogo histórico de 24.000 cartelas; esse catálogo não foi reconstruído nem validado. Não impor esse limite ao gerador atual. |
| RF-06 | Matriz tradicional 3x9 e visualização compacta 3x5 | **Implementado e testado** | `Cartela90`, `GeradorCartela15`; testes de domínio | Uma cartela 3x9 com 15 números gera a projeção 3x5 das mesmas linhas; não são duas cartelas independentes. |
| RF-07 | Distribuição e propriedade da cartela por jogador/rodada | **Implementado e testado** | `RotasCartelas`; `RepositorioCartelasPostgreSQL`; migration 006 | Distribuição pelo Operador antes da abertura, participante ativo, associação a rodada e consulta restrita ao proprietário. Compra/reserva não fazem parte desse fluxo. |
| RF-08 | Marcação automática das bolas na cartela | **Implementado e testado** | `RepositorioCartelasPostgreSQL.ListarDoUsuarioComMarcacoesAsync`; testes PostgreSQL validam números e posições marcadas a partir das bolas persistidas | A marcação é calculada como leitura derivada, sem linha independente para cada posição. Isso evita duplicar a fonte de verdade; testar reconexão e consistência do read model em homologação. |
| RF-09 | Marcação manual autorizada e auditável | **Implementado e testado** | `RotasMarcacoesManuais`; migration 009 e 012; testes de integridade | O servidor valida cartela, rodada, número sorteado, autorização e idempotência. É uma capacidade adicional; a política de quem pode solicitar marcação manual deve permanecer explícita. |
| RF-10 | Sorteio de 90 bolas sem repetição | **Implementado e testado** | `Loto90`; `ServicoSorteio`; `RepositorioSorteioPostgreSQL`; migrations 013 e 015 | CSPRNG, limites 1–90, concorrência por rodada, idempotência e rejeição após 90 bolas. Ensaio estatístico de larga escala continua pendente. |
| RF-11 | Persistir a bola antes de publicar e preservar sequência | **Implementado e testado** | Transação do repositório de sorteio; Outbox; migrations 016–019 | Bola, evento, apuração e Outbox são persistidos na mesma transação antes da publicação. Testes adicionais de recuperação sob falha real de processo permanecem necessários. |
| RF-12 | Premiações tradicionais: uma linha, duas linhas e cartela cheia | **Implementado e testado** | `AvaliadorPremiacaoTradicional`; `ApuradorTradicional`; `ApuradorTradicionalPostgreSQL` | Os estágios do código são UmaLinha, DuasLinhas e CartelaCheia. A equivalência terminológica exata com Quina/Loto do legado precisa ser confirmada. |
| RF-13 | Identificar todos os ganhadores no mesmo corte | **Implementado e testado** | `ApuradorTradicionalPostgreSQL`; testes de ganhadores simultâneos | O motor avalia todas as cartelas elegíveis no corte da bola e registra múltiplos ganhadores; manter regressão de empate e simultaneidade. |
| RF-14 | Calcular valor do prêmio, rateio, acumulado e modalidades especiais | **Não implementado** | O código registra etapa e ganhadores; não há cálculo financeiro completo associado | Não foram identificados valores, percentuais, acumulados, TOP BOLA ou Duplo-Loto implementados. Exige regra versionada e decisão formal. |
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

A referência histórica menciona mínimo de dois jogadores, mas o código atual não impõe esse mínimo na transição de rodada. A regra deve ser confirmada e classificada como global, por sala ou configurável antes de ser implementada.

### 3.2 Catálogo de 24.000 cartelas

O gerador atual produz cartelas 3x9 aleatórias com CSPRNG e uma visão 3x5 derivada. Não há catálogo de 24.000 identificadores históricos. É necessário obter a fonte do catálogo e provar unicidade, distribuição por coluna e compatibilidade com o legado antes de importá-lo.

### 3.3 Quina, Loto e modalidades especiais

O motor atual tem três etapas tradicionais: uma linha, duas linhas e cartela cheia. Não renomear automaticamente essas etapas para Quina/Loto sem validar a semântica histórica. TOP BOLA, Duplo-Loto, acumulados e outras modalidades não estão implementados.

### 3.4 Compra, créditos e pagamentos

O escopo mestre do NEA Loto Bingo trata o sistema como entretenimento e não presume apostas ou dinheiro real. Portanto:
- compra/reserva financeira, saldo, crédito, saque e pagamento não são implementados por inferência;
- distribuição gratuita/operacional de cartelas deve permanecer separada de qualquer carteira;
- qualquer futura funcionalidade financeira exige decisão explícita, análise jurídica, controles de segurança, auditoria e homologação própria.

## 4. Critérios de aceite para fechar as lacunas

1. Confirmar com evidência do legado o mínimo de jogadores, regras de entrada tardia, agendamento e catálogo de cartelas.
2. Definir estados de cartela não financeiros: criada, distribuída, elegível, cancelada e não elegível, com transições e trilha auditável.
3. Criar testes de marcação automática após cada bola, reconexão e reconstrução integral da cartela usando apenas a sequência persistida.
4. Versionar padrões vencedores e validar empate/simultaneidade em todas as modalidades aprovadas.
5. Definir se haverá prêmio simbólico/pontuação sem dinheiro real; não criar rateio monetário sem autorização.
6. Ampliar E2E de painel, SignalR, reconexão, autorização e acessibilidade.
7. Executar backup/restauração do schema completo e ensaios de concorrência/carga.
8. Homologar perfis Administrador, Operador, Jogador e Auditor em ambiente isolado.

## 5. Evidências e escopo de validação

- CI 371: 52 testes de persistência/PostgreSQL, 36 de domínio e 18 HTTP — **106/106**, zero falhas/ignorados.
- CI 371 executou migrations e papéis em PostgreSQL 18 descartável; não foi executado no Neon persistente.
- A pré-checagem do Neon identificou zero tabelas de negócio no schema `public`; nenhum papel ou migration foi criado no Neon.
- A referência DOCX é especificação funcional histórica e não substitui confirmação por código legado, binários, banco ou execução observada.

**Estado final:** a base online está validada no escopo dos testes executados; os requisitos parciais/não implementados permanecem pendentes. **PRODUCTION: HOLD.**
