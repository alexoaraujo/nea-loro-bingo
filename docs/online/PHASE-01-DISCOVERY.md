# NEA Loto Bingo Online — Fase 01: Discovery e Auditoria Inicial

Data: 2026-12-19
Repositório: `alexoaraujo/nea-loro-bingo`
Branch de execução: `platform/online-foundation`
Base imutável desta fase: `main` em `de2675c0f94c1c0ecb40ca1c82f51c7bded2bbeb`
Estado de produção: **HOLD**

## 1. Objetivo e limites

Esta fase estabelece a linha de base verificável do NEA Loto Bingo Online. O escopo é entretenimento. Não se presume apostas, dinheiro real, carteira, depósito ou saque.

A auditoria é documental e de repositório. Não equivale a uma auditoria integral dos binários legados nem a testes de runtime do futuro servidor.

## 2. Estado observado no GitHub

Repositório privado acessível com permissões administrativas.

### Branches observadas em 2026-12-19

| Branch | HEAD observado | Observação |
|---|---|---|
| main | de2675c0f94c1c0ecb40ca1c82f51c7bded2bbeb | Base deste trabalho; não modificar diretamente |
| desktop/alterarconfig-pyside6 | 78d2220641e2add1cbaaf076eb498b1eb28be97e | Linha desktop independente |
| desktop/sorteio-pyside6 | 8cbdb08f96a1d3afc818609b55ff39dce844f9d2 | Linha desktop independente |
| desktop/gerencial-pyside6 | 5523945293ade2b917a2e1b99df8a16f75e9f267 | Linha desktop independente |
| platform/online-foundation | criada nesta execução | Linha isolada para a plataforma online |

PR #1, AlterarConfig, está integrada em main pelo merge commit de2675c0f94c1c0ecb40ca1c82f51c7bded2bbeb. Não foram encontradas outras PRs para este repositório na consulta realizada.

## 3. Inventário técnico existente em main

- Três projetos desktop independentes: `projects/alterarconfig`, `projects/sorteio`, `projects/gerencial`.
- Python + PySide6 + Qt Designer.
- Workflows existentes: `alteraconfig-tests.yml`, `sorteio-tests.yml`, `gerencial-tests.yml` e `desktop-windows-smoke.yml`.
- Documentação de continuidade e evidências do legado em `docs/`.
- A árvore examinada de main não contém solução ASP.NET Core, aplicação web React, API REST, serviço WebSocket/SignalR ou migrations PostgreSQL do Bingo Online.

## 4. Estado dos aplicativos legados reconstruídos

### AlterarConfig
Reconstrução desktop inicial disponível. A equivalência dinâmica do CRIPTO VB6, comportamento de Registro e expansão de StrConexao permanece pendente de comparação byte a byte no Windows isolado. Não habilitar conexão SQL real por inferência.

### Sorteio
Há telas Qt Designer e diálogos recuperados. ActiveX de cartela/painel ainda são placeholders e comandos operacionais estão desabilitados. Não há autorização para executar sorteio real nesta aplicação.

### Gerencial
Há shell MDI e inventário inicial de objetos. Layouts e formulários operacionais ainda aguardam recuperação. Não presumir comportamento de módulos não reconstruídos.

Os três projetos serão preservados; a plataforma online será desenvolvida em módulos próprios. Integração posterior ocorrerá por contratos HTTP/WebSocket, nunca por acesso direto do cliente ao banco.

## 5. Matriz de capacidade da plataforma online

| Capacidade do PROMPT MESTRE | Evidência na árvore main | Estado |
|---|---|---|
| Servidor central | Não localizado | NÃO IMPLEMENTADO |
| API REST | Não localizada | NÃO IMPLEMENTADO |
| WebSocket | Não localizado | NÃO IMPLEMENTADO |
| Motor independente de sorteio online | Não localizado | NÃO IMPLEMENTADO |
| PostgreSQL e migrations | Não localizados | NÃO IMPLEMENTADO |
| Autenticação e papéis | Não localizados | NÃO IMPLEMENTADO |
| Usuários/jogadores | Não localizados | NÃO IMPLEMENTADO |
| Salas e sessões | Não localizadas | NÃO IMPLEMENTADO |
| Rodadas | Apenas reconstrução desktop parcial | NÃO IMPLEMENTADO ONLINE |
| Cartelas e distribuição | Placeholders/contratos legados parciais | NÃO IMPLEMENTADO ONLINE |
| Marcações | Não localizada como serviço online | NÃO IMPLEMENTADO |
| Validação de ganhadores | Não localizada como serviço online | NÃO IMPLEMENTADO |
| Premiações | Regras legadas ainda sob engenharia reversa | NÃO IMPLEMENTADO ONLINE |
| Auditoria append-only | Não localizada | NÃO IMPLEMENTADO |
| Painel público web | Não localizado | NÃO IMPLEMENTADO |
| CI de backend/frontend | Não localizado | NÃO IMPLEMENTADO |

## 6. Decisões de preservação e segurança

1. Não alterar `main` nesta fase.
2. Não mesclar branches desktop entre si nem com a plataforma online.
3. Não alterar ou substituir binários originais do legado.
4. Não conectar o motor a banco legado ou produção.
5. Não tratar pseudocódigo, placeholder ou teste de UI como funcionalidade de negócio pronta.
6. Não versionar credenciais, tokens, cookies ou strings de conexão com segredo.
7. Não publicar resultados de sorteio antes de confirmar persistência transacional.
8. Toda ação operacional deve possuir autorização, idempotência, trilha de auditoria e testes.
9. Production permanece em HOLD até homologação formal.

## 7. Lacunas que bloqueiam implementação funcional

- Regras completas da modalidade de bingo e seus limites numéricos.
- Formato oficial da cartela e distribuição dos números por coluna/posição.
- Catálogo de padrões vencedores e prioridade/convivência entre padrões.
- Semântica de rodada: abertura, venda/distribuição, fechamento, sorteio, pausa, encerramento e cancelamento.
- Regras de empate e validação de reivindicações de vitória.
- Regras de premiação sem pressupor dinheiro real.
- Modelo de identidade e papéis.
- Política de reconexão e recuperação de eventos.
- Política de retenção, auditoria, backup e restauração.
- Contratos de interoperabilidade com as aplicações desktop.

As regras do legado devem ser extraídas e reconciliadas com documentação e evidências antes de serem declaradas como regras oficiais do novo produto.

## 8. Critérios de aceite da Fase 01

- [x] Repositório e permissões verificados.
- [x] Branches e HEADs observados registrados.
- [x] Estado de main e PR #1 identificado.
- [x] Inventário de aplicações desktop registrado.
- [x] Ausência de implementação online na árvore main documentada.
- [x] Branch isolada criada a partir de main.
- [ ] Inventário do repositório legado `alexoaraujo/sorteio` conciliado com os contratos de jogo.
- [ ] Regras formais do bingo aprovadas.
- [ ] ADR de stack e deployment aprovado.
- [ ] Threat model e modelo de dados revisados.

## 9. Resultado

**Fase 01: PARCIALMENTE CONCLUÍDA.**

A linha de base do GitHub e o inventário da árvore main foram verificados. A fase não pode ser declarada concluída enquanto regras de jogo, contratos legados, ADR de stack e threat model não forem reconciliados.

Nenhum teste de backend, banco online, WebSocket ou fluxo de bingo foi executado, pois esses componentes ainda não existem na base auditada.
