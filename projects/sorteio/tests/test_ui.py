import os
import xml.etree.ElementTree as ET
from pathlib import Path

os.environ.setdefault("QT_QPA_PLATFORM", "offscreen")

from PySide6.QtCore import QFile
from PySide6.QtWidgets import QApplication, QMainWindow, QWidget
from PySide6.QtUiTools import QUiLoader

UI_PATH = Path(__file__).parents[1] / "src" / "sorteio_desktop" / "ui" / "main_window.ui"


def test_qt_designer_ui_is_valid_xml():
    root = ET.parse(UI_PATH).getroot()
    assert root.tag == "ui"
    assert root.find("./widget[@name='frmSorteioRandomico']") is not None


def test_sorteio_form_loads_and_contains_recovered_controls():
    app = QApplication.instance() or QApplication([])
    ui_file = QFile(str(UI_PATH))
    assert ui_file.open(QFile.OpenModeFlag.ReadOnly)
    try:
        window = QUiLoader().load(ui_file)
    finally:
        ui_file.close()

    assert isinstance(window, QMainWindow)
    names = (
        "lblTipoRodada", "lblRodada", "txtDt_Atual", "lblProxSorteio",
        "lblOrdemBola", "imgBolaSorteada", "lblBolasRecentes_1",
        "lblStatus", "lblVl_Cartela", "lblVl_Linha", "lblVl_Bingo",
        "lblVl_Acumulado", "lblVl_SuperBingo", "lblQt_BolaMaxima",
        "lblQtCartelas", "lblCartelaIni", "lblCartelaFim", "lblQtJogador",
        "Bilhete", "Painel", "cmdPlay", "cmdPause", "cmdVerVenda",
        "cmdConfRodada", "cmdCancelar", "cmdProgramaDia", "cmdProgramacao",
        "chkEnviarEmail", "cboProgramacao", "cmdDt",
    )
    for name in names:
        assert window.findChild(QWidget, name) is not None, name

    window.close()
    app.processEvents()


def test_unverified_operations_are_disabled():
    from sorteio_desktop.main import load_window

    app = QApplication.instance() or QApplication([])
    window = load_window()
    for name in (
        "cmdPlay", "cmdPause", "cmdVerVenda", "cmdConfRodada",
        "cmdCancelar", "cmdProgramaDia", "cmdProgramacao",
        "chkEnviarEmail", "cboProgramacao", "cmdDt",
    ):
        widget = window.findChild(QWidget, name)
        assert widget is not None
        assert not widget.isEnabled(), name
    window.close()
    app.processEvents()
