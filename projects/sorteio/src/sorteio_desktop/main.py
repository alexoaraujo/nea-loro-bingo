"""Inicializador da interface reconstruída de Sorteio.

Os comandos de operação permanecem desabilitados até que seus contratos
VB6/COM/SQL sejam reconstruídos e testados. Esta versão não sorteia bolas,
não conecta ao banco e não aciona os ActiveX originais.
"""

from __future__ import annotations

import sys
from pathlib import Path

from PySide6.QtCore import QFile
from PySide6.QtWidgets import QApplication, QMainWindow, QLabel
from PySide6.QtUiTools import QUiLoader

UI_PATH = Path(__file__).parent / "ui" / "main_window.ui"

PENDING_CONTROLS = (
    "cmdPlay",
    "cmdPause",
    "cmdVerVenda",
    "cmdConfRodada",
    "cmdCancelar",
    "cmdProgramaDia",
    "cmdProgramacao",
    "chkEnviarEmail",
    "cboProgramacao",
    "cmdDt",
)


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

    for name in PENDING_CONTROLS:
        widget = window.findChild(object, name)
        if widget is not None:
            widget.setEnabled(False)

    status = window.findChild(QLabel, "lblStatusReconstrucao")
    if status is not None:
        status.setText(
            "Interface reconstruída. Operações aguardam validação dos contratos legados."
        )
    return window


def main() -> int:
    app = QApplication(sys.argv)
    app.setApplicationName("Sorteio")
    app.setOrganizationName("NEA Loro Bingo")
    window = load_window()
    window.show()
    return app.exec()


if __name__ == "__main__":
    raise SystemExit(main())
