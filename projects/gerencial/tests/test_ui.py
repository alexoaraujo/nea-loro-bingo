import os
import xml.etree.ElementTree as ET
from pathlib import Path

os.environ.setdefault("QT_QPA_PLATFORM", "offscreen")

from PySide6.QtCore import QFile
from PySide6.QtWidgets import QApplication, QMainWindow, QWidget
from PySide6.QtUiTools import QUiLoader

UI_PATH = Path(__file__).parents[1] / "src" / "gerencial_desktop" / "ui" / "main_window.ui"


def test_qt_designer_shell_loads():
    root = ET.parse(UI_PATH).getroot()
    assert root.find("./widget[@name='mdiLOTOGer']") is not None

    app = QApplication.instance() or QApplication([])
    ui_file = QFile(str(UI_PATH))
    assert ui_file.open(QFile.OpenModeFlag.ReadOnly)
    try:
        window = QUiLoader().load(ui_file)
    finally:
        ui_file.close()

    assert isinstance(window, QMainWindow)
    assert window.findChild(QWidget, "lblTitle") is not None
    assert window.findChild(object, "lblReconstructionStatus") is not None
    window.close()
    app.processEvents()
