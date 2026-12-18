# Gerencial — Python + PySide6 + Qt Designer

Projeto desktop independente. A primeira entrega é a janela MDI `mdiLOTOGer` em `src/gerencial_desktop/ui/main_window.ui`, com grupos/itens do ListBar, comandos identificados e área `QMdiArea`. O posicionamento visual é uma proposta Qt; não é uma cópia certificada da geometria VB6. A navegação e os comandos ainda não implementados permanecem desabilitados.

## Fontes examinadas

- `alexoaraujo/loto`, branch `loto`: `Gerencial/Gerencial.exe` e `Gerencial/Gerencial.bas`.
- `alexoaraujo/sorteio`, branch `decompiler`: `decompiler/17_BASE_CONHECIMENTO/GERENCIAL_CONNECTION_READBACK_2026-12-18.md`.

O VB Decompiler listou 96 objetos no `Gerencial.bas`, incluindo `mdiLOTOGer`, formulários de cadastros, financeiro, programação e relatórios. O inventário está em `docs/inventory.md`.

## Por que a interface ainda é um shell

A árvore examinada não contém arquivos individuais `.frm/.frx` do Gerencial. O pseudocódigo de eventos fornece nomes de objetos e referências a controles, mas não basta para reconstruir fielmente a geometria, menus, propriedades e recursos visuais. O shell atual não inventa essas telas.

## Instalação (Windows)

```powershell
py -3.11 -m venv .venv
.\.venv\Scripts\Activate.ps1
python -m pip install --upgrade pip
pip install -e ".[dev]"
python -m gerencial_desktop
```

Editar o shell no Qt Designer: `src/gerencial_desktop/ui/main_window.ui`.

## Testes

```powershell
pytest -q
```

Ações administrativas, financeiras e de banco não estão implementadas nem habilitadas nesta entrega.
