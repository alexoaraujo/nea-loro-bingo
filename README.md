# NEA Loro Bingo — aplicações desktop

Repositório de três aplicações independentes em Python + PySide6, com interfaces editáveis no Qt Designer.

## Ordem de desenvolvimento

1. **AlterarConfig** — primeira aplicação. Interface reconstruída a partir do formulário VB6 e dos relatórios estáticos da branch `decompiler` de `alexoaraujo/sorteio`.
2. **Sorteio** — projeto separado; a reconstrução da interface começa após inventário dos formulários e dos eventos confirmados.
3. **Gerencial** — projeto separado; a reconstrução começa após inventário específico de seus formulários e fluxos.

## Estrutura

- `projects/alterarconfig/`: aplicação inicial implementada.
- `projects/sorteio/`: estrutura independente, aguardando especificação de interface baseada nas evidências do legado.
- `projects/gerencial/`: estrutura independente, aguardando inventário de formulários e fluxos.
- Cada pasta possui seu próprio `pyproject.toml`, dependências, código, UI e testes.

## Fontes de referência

- Legado: https://github.com/alexoaraujo/sorteio/tree/decompiler
- Este repositório: https://github.com/alexoaraujo/nea-loro-bingo

Os executáveis e fontes originais não são copiados nem modificados por estes projetos.

## Estado inicial

AlterarConfig possui uma primeira interface PySide6/Qt Designer e camada de persistência Windows Registry compatível com a raiz VB6 documentada. O salvamento de `StrConexao` e a equivalência completa do algoritmo ANSI permanecem explicitamente pendentes de validação dinâmica. Nenhuma conexão SQL é aberta nesta versão.
