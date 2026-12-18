import os
import xml.etree.ElementTree as ET
from pathlib import Path

os.environ.setdefault("QT_QPA_PLATFORM", "offscreen")

from PySide6.QtCore import QFile
from PySide6.QtWidgets import QApplication, QMainWindow, QMdiArea, QPushButton, QTreeWidget
from PySide6.QtUiTools import QUiLoader

from gerencial_desktop.main import load_window

UI_PATH = Path(__file__).parents[1] / "src" / "gerencial_desktop" / "ui" / "main_window.ui"


def test_qt_designer_mdi_shell_loads_with_recovered_navigation():
    root = ET.parse(UI_PATH).getroot()
    assert root.find("./widget[@name='mdiLOTOGer']") is not None

    app = QApplication.instance() or QApplication([])
    ui_file = QFile(str(UI_PATH))
    assert ui_file.open(QFile.OpenModeFlag.ReadOnly)
    try:
        raw_window = QUiLoader().load(ui_file)
    finally:
        ui_file.close()

    assert isinstance(raw_window, QMainWindow)
    tree = raw_window.findChild(QTreeWidget, "lstbar")
    assert tree is not None
    assert tree.topLevelItemCount() == 8
    assert raw_window.findChild(QPushButton, "cmdSair") is not None
    raw_window.close()

    window = load_window()
    assert not window.findChild(QTreeWidget, "lstbar").isEnabled()
    assert window.findChild(QPushButton, "cmdSair").isEnabled()
    for name in ("cmdRefresh", "cmdSenha", "cmdSOBRESIS", "cmdImprimir"):
        assert not window.findChild(QPushButton, name).isEnabled()
    window.close()
    app.processEvents()
