import os
import xml.etree.ElementTree as ET
from pathlib import Path

os.environ.setdefault("QT_QPA_PLATFORM", "offscreen")

from PySide6.QtCore import QFile
from PySide6.QtWidgets import QApplication, QDateEdit, QDialog, QPushButton, QTimeEdit
from PySide6.QtUiTools import QUiLoader

UI_PATH = Path(__file__).parents[1] / "src" / "sorteio_desktop" / "ui" / "start_schedule_dialog.ui"


def test_start_schedule_dialog_loads():
    root = ET.parse(UI_PATH).getroot()
    assert root.find("./widget[@name='frmDtIniSorteio']") is not None

    app = QApplication.instance() or QApplication([])
    ui_file = QFile(str(UI_PATH))
    assert ui_file.open(QFile.OpenModeFlag.ReadOnly)
    try:
        dialog = QUiLoader().load(ui_file)
    finally:
        ui_file.close()

    assert isinstance(dialog, QDialog)
    assert isinstance(dialog.findChild(QDateEdit, "txtDt_IniSorteio"), QDateEdit)
    assert isinstance(dialog.findChild(QTimeEdit, "txtHr_IniSorteio"), QTimeEdit)
    assert isinstance(dialog.findChild(QPushButton, "cmdOk"), QPushButton)
    assert isinstance(dialog.findChild(QPushButton, "cmdCancelar"), QPushButton)
    dialog.close()
    app.processEvents()
