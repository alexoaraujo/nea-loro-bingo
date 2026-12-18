"""Shell inicial do Gerencial.

Não existem layouts VB6 .frm do Gerencial no conjunto de referências
decompiler examinado. O shell não simula menus, consultas ou operações.
"""

from __future__ import annotations

import sys
from pathlib import Path

from PySide6.QtCore import QFile
from PySide6.QtWidgets import QApplication
from PySide6.QtUiTools import QUiLoader

UI_PATH = Path(__file__).parent / "ui" / "main_window.ui"


def load_window():
    loader = QUiLoader()
    ui_file = QFile(str(UI_PATH))
    if not ui_file.open(QFile.OpenModeFlag.ReadOnly):
        raise RuntimeError(f"Não foi possível abrir a interface: {UI_PATH}")
    try:
        window = loader.load(ui_file)
    finally:
        ui_file.close()
    if window is None:
        raise RuntimeError("Qt Designer não conseguiu carregar main_window.ui")
    return window


def main() -> int:
    app = QApplication(sys.argv)
    app.setApplicationName("Gerencial")
    app.setOrganizationName("NEA Loro Bingo")
    window = load_window()
    window.show()
    return app.exec()


if __name__ == "__main__":
    raise SystemExit(main())
