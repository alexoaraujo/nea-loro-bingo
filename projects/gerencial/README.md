# Gerencial — Python + PySide6 + Qt Designer

Projeto independente para computador. A primeira entrega é a janela MDI `mdiLOTOGer`, em `src/gerencial_desktop/ui/main_window.ui`, com grupos/itens do ListBar, comandos identificados e área QMdiArea.

O posicionamento visual é uma proposta Qt, não uma cópia certificada da geometria VB6. Navegação e comandos ainda não implementados permanecem desabilitados.

## Fontes examinadas

- `alexoaraujo/loto`, ramificação `loto`: `Gerencial/Gerencial.exe` e `Gerencial/Gerencial.bas`.
- `alexoaraujo/sorteio`, ramificação `decompiler`: leitura complementar de conexão do Gerencial.

O VB Decompiler listou 96 objetos em `Gerencial.bas`, incluindo `mdiLOTOGer`, formulários de cadastro, financeiro, programação e relatórios. Inventário em `docs/inventario-de-evidencias.md`.

## Por que a interface ainda é uma estrutura básica

A árvore examinada não contém arquivos individuais `.frm/.frx` do Gerencial. O pseudocódigo de eventos fornece nomes de objetos e referências a controles, mas não basta para reconstruir geometria, menus, propriedades e recursos visuais. A estrutura atual não inventa essas telas.

## Instalação no Windows

```powershell
py -3.11 -m venv .venv
.\.venv\Scripts\Activate.ps1
python -m pip install --upgrade pip
pip install -e ".[dev]"
python -m gerencial_desktop
```

Editar a janela no Qt Designer: `src/gerencial_desktop/ui/main_window.ui`.

## Testes

```powershell
pytest -q
```

Ações administrativas, financeiras e de banco não estão implementadas nem habilitadas nesta entrega.
