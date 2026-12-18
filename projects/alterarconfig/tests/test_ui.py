from pathlib import Path
import xml.etree.ElementTree as ET


def test_qt_designer_ui_is_valid_xml():
    ui = Path(__file__).parents[1] / "src" / "alterarconfig" / "ui" / "main_window.ui"
    root = ET.parse(ui).getroot()
    assert root.tag == "ui"
    assert root.find("./widget[@name='AlterarConfigWindow']") is not None


def test_expected_controls_are_present():
    ui = Path(__file__).parents[1] / "src" / "alterarconfig" / "ui" / "main_window.ui"
    root = ET.parse(ui).getroot()
    names = {node.attrib.get("name") for node in root.iter("widget")}
    assert {"cmbProfile", "txtNmServer", "txtNmDatabase", "txtUsuario",
            "txtSenha", "txtFromName", "txtFromAddress", "txtRemoteHost",
            "txtHTM", "txtTXT", "btnLoad", "btnSave", "btnClose"} <= names
