# NEA Loro Bingo — aplicações desktop

Três aplicações independentes em Python + PySide6, com interfaces editáveis no Qt Designer.

## Ordem de desenvolvimento e estado

1. **AlterarConfig** — interface reconstruída a partir de `frmConfigura.frm`, camada de persistência VB6 Registry, transformação XOR candidata, expansão de `StrConexao` e testes automatizados. CI aprovada. Equivalência dinâmica em Windows ainda pendente.
2. **Sorteio** — primeira reconstrução visual de `frmSorteioRandomico.frm`; painéis, indicadores e controles foram mapeados para Qt. Áreas ActiveX são placeholders. Operações ainda desabilitadas; CI própria adicionada.
3. **Gerencial** — estrutura independente criada. Interface e operações aguardam inventário dos formulários, eventos e contratos específicos do legado.

## Estrutura

- `projects/alterarconfig/`: aplicação e dependências próprias.
- `projects/sorteio/`: aplicação e dependências próprias.
- `projects/gerencial/`: aplicação e dependências próprias.
- Cada projeto tem `pyproject.toml`, pacote Python, UI Qt Designer e testes/documentação próprios.

## Fontes de referência

- Legado: https://github.com/alexoaraujo/sorteio/tree/decompiler
- Este repositório: https://github.com/alexoaraujo/nea-loro-bingo

Os executáveis, OCX, DLLs e fontes originais não são alterados por estas reconstruções.

## Regras de fidelidade e segurança

- Não executar operações reais do legado sem validação independente.
- Não conectar aos bancos de produção.
- Não versionar credenciais ou strings de conexão com senhas.
- Não declarar equivalência funcional com base apenas em testes unitários ou pseudocódigo.
- Os controles ActiveX serão substituídos por widgets Qt somente após recuperar seus contratos e comportamento.
- `main` permanece intacta; o desenvolvimento ocorre em `desktop/alterarconfig-pyside6`.
