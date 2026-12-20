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
14. [AUD-01 — Auditoria da geração e estrutura das cartelas](AUDITORIA-GERACAO-E-ESTRUTURA-CARTELAS.md)
15. [AUD-02 — Auditoria das interfaces, responsividade e acessibilidade](AUDITORIA-INTERFACES-RESPONSIVIDADE-ACESSIBILIDADE.md)
16. [AUD-03 — Auditoria da apuração tradicional e encerramento](AUDITORIA-APURACAO-TRADICIONAL-E-ENCERRAMENTO.md)
17. [AUD-04 — Auditoria de empates, reivindicações e ganhadores](AUDITORIA-EMPATES-REIVINDICACOES-E-GANHADORES.md)
18. [AUD-05 — Auditoria do ciclo de vida da rodada](AUDITORIA-CICLO-DE-VIDA-DA-RODADA.md)
19. [AUD-06 — Auditoria de segurança, OIDC e privilégios do Neon](AUDITORIA-SEGURANCA-OIDC-E-PRIVILEGIOS-NEON.md)
20. [AUD-07 — Auditoria da marcação manual e integridade referencial](AUDITORIA-MARCACAO-MANUAL-E-INTEGRIDADE-REFERENCIAL.md)
21. [AUD-08 — Auditoria da integridade estrutural do PostgreSQL](AUDITORIA-INTEGRIDADE-ESTRUTURAL-POSTGRESQL.md)
22. [AUD-09 — Auditoria da imutabilidade das trilhas auditáveis](AUDITORIA-IMUTABILIDADE-TRILHAS-AUDITAVEIS.md)
23. [AUD-10 — Auditoria dos papéis e privilégios PostgreSQL](AUDITORIA-PAPEIS-E-PRIVILEGIOS-POSTGRESQL.md)
24. [AUD-11 — Auditoria de índices e consultas PostgreSQL](AUDITORIA-INDICES-E-CONSULTAS-POSTGRESQL.md)
25. [AUD-12 — Auditoria de desempenho PostgreSQL](AUDITORIA-DESEMPENHO-POSTGRESQL.md)
26. [AUD-13 — Auditoria de concorrência da Outbox](AUDITORIA-CONCORRENCIA-OUTBOX.md)
27. [AUD-14 — Auditoria de backup e restauração PostgreSQL](AUDITORIA-BACKUP-E-RESTAURACAO-POSTGRESQL.md)
28. [AUD-15 — Auditoria de recuperação da Outbox após interrupção](AUDITORIA-RECUPERACAO-OUTBOX-APOS-INTERRUPCAO.md)
29. [AUD-16 — Carga concorrente de apuração, marcações e reivindicações](AUDITORIA-CARGA-CONCORRENTE-APURACAO-MARCACOES-REIVINDICACOES.md)
30. [AUD-17 — Retentativa exponencial e falha permanente da Outbox](AUDITORIA-RETENTATIVA-OUTBOX-E-FALHA-PERMANENTE.md)
31. [AUD-18 — Visibilidade operacional e consulta de falhas permanentes da Outbox](AUDITORIA-VISIBILIDADE-OPERACIONAL-OUTBOX.md)
32. [AUD-19 — Reativação administrativa auditável da Outbox](AUDITORIA-REATIVACAO-ADMINISTRATIVA-OUTBOX.md)
33. [AUD-20 — Recuperação da trilha de eventos e autenticação SignalR](AUDITORIA-RECUPERACAO-EVENTOS-SIGNALR.md)
34. [AUD-21 — Outbox sem destinatários não consome tentativas](AUDITORIA-OUTBOX-SEM-DESTINATARIOS.md)
35. [Fluxo legado da rodada](FLUXO-LEGADO-DA-RODADA.md)
36. [Auditoria da estrutura dbBingo](AUDITORIA-ESTRUTURA-DBBINGO.md)
37. [Reconciliação do catálogo de jogadas e da finalização](RECONCILIACAO-CATALOGO-JOGADAS-E-APURACAO.md)
38. [Pendências técnicas e políticas provisórias](PENDENCIAS-TECNICAS-E-POLITICAS-PROVISORIAS.md)
39. [Identidade, autorização e comunicação em tempo real](IDENTIDADE-E-AUTORIZACAO-OIDC.md)

## Regras de idioma e nomenclatura

- Interface e experiência do usuário: textos em português do Brasil.
- Documentação técnica, requisitos, relatórios, manuais e procedimentos: português do Brasil.
- Comentários, mensagens de validação e registros operacionais escritos pela equipe: português do Brasil.
- Nomes de classes, métodos, variáveis, tabelas e campos novos: preferencialmente em português do Brasil, sem acentos, quando não houver exigência técnica de convenção externa.
- Identificadores públicos de API e contratos já aprovados podem manter convenções técnicas, com descrição em português.
- Nomes históricos como `Sorteio.exe`, `ctrlCartela15.ocx`, `sp_SORTEIO` e `sp_FinalizaRodada` não devem ser traduzidos.
- Termos técnicos inevitáveis podem aparecer em inglês acompanhados de explicação em português na primeira ocorrência.

## Situação atual

A descoberta da Fase 01 permanece **PARCIAL** quanto às decisões funcionais e operacionais. A implementação posterior na branch `platform/online-foundation` já inclui servidor .NET 10, API REST, persistência PostgreSQL, SignalR, aplicação React/PWA, salas, rodadas, cartelas, apuração, auditoria inicial e testes automatizados. A execução 50564224188 do CI do servidor aprovou 101/101 testes (persistência 52/52, domínio 36/36 e API 13/13), incluindo plano EXPLAIN com 50.000 eventos, reserva concorrente de 1.000 mensagens da Outbox e recuperação após expiração de reserva e carga concorrente de 20 jogadores em apuração, marcações e reivindicações, além de backoff exponencial, falha permanente e endpoints administrativos de consulta e reativação auditável da Outbox protegidos por papel e recuperação paginada da trilha/negociação SignalR autenticada e adiamento da Outbox sem destinatários sem consumir tentativas; sem avisos ou erros de compilação. O job AUD-14 de backup/restauração PostgreSQL 18 também passou e publicou artefato de evidência. Migrations 013–019 e o modelo de privilégios, incluindo a revogação de acessos implícitos de PUBLIC, foram validados no PostgreSQL 18 efêmero; nada foi aplicado ao Neon.

O Neon novo permanece isolado e sem migrations aplicadas. O OIDC real, testes de transporte SignalR, E2E de navegador, backup/restauração e homologação multiplataforma continuam pendentes. Não conectar ao banco SQL Server legado, ao projeto Neon `sorteio` ou ao clone `dbbingo`. Produção permanece **BLOQUEADA**.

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
