import os
import xml.etree.ElementTree as ET
from pathlib import Path

os.environ.setdefault("QT_QPA_PLATFORM", "offscreen")

from PySide6.QtCore import QFile
from PySide6.QtWidgets import QApplication, QDialog, QLineEdit, QPushButton, QRadioButton
from PySide6.QtUiTools import QUiLoader

UI_PATH = Path(__file__).parents[1] / "src" / "alterarconfig" / "ui" / "main_window.ui"


def test_qt_designer_ui_is_valid_xml():
    root = ET.parse(UI_PATH).getroot()
    assert root.tag == "ui"
    assert root.find("./widget[@name='frmConfigura']") is not None


def test_original_form_controls_load_with_expected_types():
    app = QApplication.instance() or QApplication([])
    ui_file = QFile(str(UI_PATH))
    assert ui_file.open(QFile.OpenModeFlag.ReadOnly)
    try:
        window = QUiLoader().load(ui_file)
    finally:
        ui_file.close()

    assert isinstance(window, QDialog)
    assert isinstance(window.findChild(QRadioButton, "optLoto"), QRadioButton)
    assert isinstance(window.findChild(QRadioButton, "optLotoMania"), QRadioButton)
    for name in (
        "txtNm_Server", "txtNm_Database", "txtUsuario", "txtSenha",
        "txtEMailFromName", "txtEMailFromAddress", "txtEMailRemoteHost",
        "txtHTM", "txtTXT",
    ):
        assert isinstance(window.findChild(QLineEdit, name), QLineEdit)
    assert isinstance(window.findChild(QPushButton, "cmdOk"), QPushButton)
    window.close()
    app.processEvents()
