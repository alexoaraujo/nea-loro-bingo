"""Inicialização do aplicativo AlterarConfig."""

from __future__ import annotations

import sys
from pathlib import Path

from PySide6.QtCore import QFile
from PySide6.QtUiTools import QUiLoader
from PySide6.QtWidgets import QApplication, QLabel, QMessageBox, QPushButton

from alterarconfig.controller import AlterarConfigController
from alterarconfig.persistence.windows_registry import (
    MemorySettingsStore,
    WindowsRegistryStore,
)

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
    app.setApplicationName("AlterarConfig")
    app.setOrganizationName("NEA Loro Bingo")
    window = load_window()

    try:
        store = WindowsRegistryStore()
        AlterarConfigController(window, store)
    except OSError:
        store = MemorySettingsStore()
        AlterarConfigController(window, store)
        status = window.findChild(QLabel, "lblStatus")
        if status is not None:
            status.setText(
                "Demonstração: alterações não são persistidas fora do Windows."
            )
        button = window.findChild(QPushButton, "cmdOk")
        if button is not None:
            button.setEnabled(False)
        QMessageBox.information(
            window,
            "Modo de demonstração",
            "A persistência compatível com VB6 exige Windows. "
            "O botão OK foi desativado para evitar gravação simulada.",
        )

    window.show()
    return app.exec()


if __name__ == "__main__":
    raise SystemExit(main())
