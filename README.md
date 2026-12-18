# NEA Loro Bingo — aplicações desktop

Três aplicações independentes em Python + PySide6, com interfaces editáveis no Qt Designer.

## Ordem e estado de desenvolvimento

1. **AlterarConfig** — primeira reconstrução visual e funcional do formulário VB6 `frmConfigura`. Implementa perfis LOTO/LOTOMANIA, parâmetros de conexão/e-mail, persistência VB6 no Registro, transformação XOR candidata e expansão da string de conexão. Testes CI aprovados. Equivalência dinâmica em Windows ainda pendente.
2. **Sorteio** — primeira reconstrução visual de `frmSorteioRandomico` e do diálogo `frmDtIniSorteio`. Controles e indicadores recuperados mapeados para Qt; áreas ActiveX são placeholders. Operações permanecem desabilitadas. CI da UI aprovada após correção do XML Qt Designer.
3. **Gerencial** — projeto independente e shell Qt Designer `mdiLOTOGer`. Inventário inicial identificou 96 objetos no `Gerencial.bas`; layouts `.frm/.frx` não estão disponíveis na árvore examinada, portanto menus e formulários operacionais ainda aguardam recuperação.

## Estrutura

- `projects/alterarconfig/`: pacote, UI, persistência, testes e documentação próprios.
- `projects/sorteio/`: pacote, UI, testes, inventário de formulários e documentação próprios.
- `projects/gerencial/`: pacote, shell UI, inventário e documentação próprios.
- Cada projeto possui seu próprio `pyproject.toml`, dependências e testes.
- Workflows separados: `alteraconfig-tests.yml`, `sorteio-tests.yml`, `gerencial-tests.yml` e `desktop-windows-smoke.yml` (matriz Windows para os três projetos).

## Instalação (Windows)

Entre na pasta do aplicativo desejado e execute:

```powershell
py -3.11 -m venv .venv
.\.venv\Scripts\Activate.ps1
python -m pip install --upgrade pip
pip install -e ".[dev]"
pytest -q
```

Inicializadores:
- AlterarConfig: `python -m alterarconfig`
- Sorteio: `python -m sorteio_desktop`
- Gerencial: `python -m gerencial_desktop`

Os arquivos `.ui` em `src/*/ui/` podem ser abertos e editados no Qt Designer.

## Referências

- Legado: https://github.com/alexoaraujo/sorteio/tree/decompiler
- Repositório de origem adicional do Gerencial: https://github.com/alexoaraujo/loto/tree/loto/Gerencial
- Este repositório: https://github.com/alexoaraujo/nea-loro-bingo/tree/desktop/alterarconfig-pyside6

## Fidelidade e segurança

- Executáveis, DLLs e OCXs originais são preservados.
- Nenhuma operação de sorteio, movimentação financeira ou conexão de produção é executada pelas interfaces ainda não certificadas.
- Não versionar credenciais ou strings de conexão com senha.
- Nomes de objetos e pseudocódigo não substituem layout original nem provam equivalência.
- `main` permanece intacta; desenvolvimento em `desktop/alterarconfig-pyside6`.
