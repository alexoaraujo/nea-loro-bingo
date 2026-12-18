"""Shell inicial do Gerencial com navegação MDI recuperada.

Os grupos/itens do menu são exibidos como inventário visual. Nenhum módulo
de cadastro, consulta, financeiro ou relatório é aberto nesta versão.
"""

from __future__ import annotations

import sys
from pathlib import Path

from PySide6.QtCore import QFile
from PySide6.QtWidgets import QApplication, QPushButton, QTreeWidget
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

    navigation = window.findChild(QTreeWidget, "lstbar")
    if navigation is not None:
        navigation.setEnabled(False)

    exit_button = window.findChild(QPushButton, "cmdSair")
    if exit_button is not None:
        exit_button.clicked.connect(window.close)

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
