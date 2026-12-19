import os
import xml.etree.ElementTree as ET
from pathlib import Path
os.environ.setdefault("QT_QPA_PLATFORM", "offscreen")
from PySide6.QtCore import QFile
from PySide6.QtWidgets import QApplication, QMainWindow, QLabel
from PySide6.QtUiTools import QUiLoader

UI_PATH = Path(__file__).parents[1] / "src" / "gerencial_desktop" / "ui" / "main_window.ui"

def test_ui_is_valid_xml():
    root = ET.parse(UI_PATH).getroot()
    assert root.tag == "ui"
    assert root.find("./widget[@name='GerencialMainWindow']") is not None

def test_window_loads_with_read_only_notice():
    app = QApplication.instance() or QApplication([])
    ui = QFile(str(UI_PATH))
    assert ui.open(QFile.OpenModeFlag.ReadOnly)
    try:
        window = QUiLoader().load(ui)
    finally:
        ui.close()
    assert isinstance(window, QMainWindow)
    notice = window.findChild(QLabel, "disabledNotice")
    assert notice is not None
    assert "SEM CONEXÃO" in notice.text()
    window.close()
    app.processEvents()
