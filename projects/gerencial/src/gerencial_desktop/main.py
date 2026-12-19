from __future__ import annotations
import sys
from pathlib import Path
from PySide6.QtCore import QFile
from PySide6.QtWidgets import QApplication
from PySide6.QtUiTools import QUiLoader

UI_PATH = Path(__file__).parent / "ui" / "main_window.ui"

def load_window():
    ui = QFile(str(UI_PATH))
    if not ui.open(QFile.OpenModeFlag.ReadOnly):
        raise RuntimeError(f"Não foi possível abrir {UI_PATH}")
    try:
        window = QUiLoader().load(ui)
    finally:
        ui.close()
    if window is None:
        raise RuntimeError("Falha ao carregar main_window.ui")
    return window

def main() -> int:
    app = QApplication(sys.argv)
    app.setApplicationName("Gerencial")
    window = load_window()
    window.show()
    return app.exec()

if __name__ == "__main__":
    raise SystemExit(main())
