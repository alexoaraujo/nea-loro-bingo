import os
import xml.etree.ElementTree as ET
from pathlib import Path

os.environ.setdefault("QT_QPA_PLATFORM", "offscreen")

from PySide6.QtCore import QFile
from PySide6.QtWidgets import QApplication, QDialog, QWidget
from PySide6.QtUiTools import QUiLoader

UI_DIR = Path(__file__).parents[1] / "src" / "sorteio_desktop" / "ui"


def load_ui(filename):
    app = QApplication.instance() or QApplication([])
    ui_file = QFile(str(UI_DIR / filename))
    assert ui_file.open(QFile.OpenModeFlag.ReadOnly)
    try:
        widget = QUiLoader().load(ui_file)
    finally:
        ui_file.close()
    return app, widget


def test_round_configuration_dialog_has_recovered_fields():
    path = UI_DIR / "config_round_dialog.ui"
    root = ET.parse(path).getroot()
    assert root.find("./widget[@name='frmConfigGeralRodada']") is not None

    app, dialog = load_ui(path.name)
    assert isinstance(dialog, QDialog)
    for name in (
        "txtVl_Cartela", "txtVl_Serie", "txtVl_Linha", "txtVl_Bingo",
        "txtVl_Acumulado", "txtVl_SuperBingo", "txtQt_BolaMaxima",
        "cboTipoSerie", "cboTipoRodada", "txtQt_CartJogador",
        "chkHabilitarPreVenda", "txtDt_ProxTurno", "txtHr_ProxTurno",
        "cmdAtualizar", "cmdFechar",
    ):
        assert dialog.findChild(QWidget, name) is not None, name
    assert not dialog.findChild(QWidget, "cmdAtualizar").isEnabled()
    dialog.close()
    app.processEvents()


def test_daily_programming_dialog_has_grid_and_schedule_fields():
    path = UI_DIR / "programming_dialog.ui"
    root = ET.parse(path).getroot()
    assert root.find("./widget[@name='frmProgramacao']") is not None

    app, dialog = load_ui(path.name)
    assert isinstance(dialog, QDialog)
    for name in (
        "txtDataInicio", "txtDataFim", "txtVl_Cartela", "txtQt_BolaMaxima",
        "txtVl_Serie", "cboTipoRodada", "txtVl_Linha", "cboTipoSerie",
        "txtVl_Bingo", "txtQt_CartJogador", "txtDt_Inicio", "txtHr_Inicio",
        "txtDt_Fim", "txtHr_Fim", "txtIntervalo", "grd",
        "cmdVisualizar", "cmdProcessar", "cmdAtualizar", "cmdFechar",
        "cmdApagar", "cmdChecaInconsistencia",
    ):
        assert dialog.findChild(QWidget, name) is not None, name
    assert not dialog.findChild(QWidget, "cmdProcessar").isEnabled()
    dialog.close()
    app.processEvents()
