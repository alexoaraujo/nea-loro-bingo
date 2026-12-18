import os

os.environ.setdefault("QT_QPA_PLATFORM", "offscreen")

from pathlib import Path

from PySide6.QtCore import QFile
from PySide6.QtWidgets import QApplication, QMessageBox, QRadioButton
from PySide6.QtUiTools import QUiLoader

from alterarconfig.compat.cripto import cripto_legacy
from alterarconfig.controller import AlterarConfigController, CONNECTION_TEMPLATE

from alterarconfig.persistence.windows_registry import MemorySettingsStore


UI_PATH = Path(__file__).parents[1] / "src" / "alterarconfig" / "ui" / "main_window.ui"


def make_window():
    app = QApplication.instance() or QApplication([])
    ui_file = QFile(str(UI_PATH))
    assert ui_file.open(QFile.OpenModeFlag.ReadOnly)
    try:
        window = QUiLoader().load(ui_file)
    finally:
        ui_file.close()
    return app, window


def test_controller_loads_selected_loto_profile():
    app, window = make_window()
    store = MemorySettingsStore()
    store.write("LOTO", "Conexao", "Nm_Server", "LAB-SQL")
    store.write("LOTO", "Conexao", "Nm_Database", "dbBingo")
    store.write("LOTO", "Conexao", "User", cripto_legacy("synthetic-user"))
    store.write("LOTO", "Conexao", "Password", cripto_legacy("synthetic-password"))
    store.write("LOTO", "EMail", "FromName", "Laboratório")

    controller = AlterarConfigController(window, store)

    assert controller.server.text() == "LAB-SQL"
    assert controller.database.text() == "dbBingo"
    assert controller.username.text() == "synthetic-user"
    assert controller.password.text() == "synthetic-password"
    assert controller.from_name.text() == "Laboratório"

    window.close()
    app.processEvents()



def test_controller_uses_safe_database_default_without_importing_legacy_credentials():
    app, window = make_window()
    store = MemorySettingsStore()
    controller = AlterarConfigController(window, store)

    assert controller.database.text() == "dbBINGO"
    assert controller.server.text() == ""
    assert controller.username.text() == ""
    assert controller.password.text() == ""

    window.close()
    app.processEvents()


def test_controller_switches_between_loto_profiles():
    app, window = make_window()
    store = MemorySettingsStore()
    store.write("LOTO", "Conexao", "Nm_Server", "SERVER-LOTO")
    store.write("LOTOMANIA", "Conexao", "Nm_Server", "SERVER-LOTOMANIA")

    controller = AlterarConfigController(window, store)
    option = window.findChild(QRadioButton, "optLotoMania")
    option.setChecked(True)
    controller.load_profile()

    assert controller.server.text() == "SERVER-LOTOMANIA"
    assert window.windowTitle().endswith("(LOTOMANIA)")

    window.close()
    app.processEvents()


def test_save_writes_connection_template_and_email(monkeypatch):
    app, window = make_window()
    store = MemorySettingsStore()
    controller = AlterarConfigController(window, store)

    controller.server.setText("LAB-SQL")
    controller.database.setText("dbBingo")
    controller.username.setText("synthetic-user")
    controller.password.setText("synthetic-password")
    controller.from_name.setText("QA")
    controller.from_address.setText("qa@example.invalid")
    controller.remote_host.setText("mail.example.invalid")
    controller.htm.setText("mail.htm")
    controller.txt.setText("mail.txt")

    monkeypatch.setattr(
        QMessageBox,
        "question",
        lambda *args, **kwargs: QMessageBox.StandardButton.Yes,
    )
    monkeypatch.setattr(QMessageBox, "information", lambda *args, **kwargs: None)

    controller.save_profile()

    assert store.read("LOTO", "Conexao", "Nm_Server") == "LAB-SQL"
    assert store.read("LOTO", "Conexao", "Nm_Database") == "dbBingo"
    assert store.read("LOTO", "Conexao", "User") == cripto_legacy("synthetic-user")
    assert store.read("LOTO", "Conexao", "Password") == cripto_legacy("synthetic-password")
    assert store.read("LOTO", "Conexao", "StrConexao") == (
        "driver={SQL SERVER};server=LAB-SQL;UID=synthetic-user;"
        "PWD=synthetic-password;database=dbBingo;"
    )
    assert store.read("LOTO", "EMail", "FromName") == "QA"
    assert store.read("LOTO", "EMail", "FromAddress") == "qa@example.invalid"
    assert store.read("LOTO", "EMail", "RemoteHost") == "mail.example.invalid"
    assert store.read("LOTO", "EMail", "HTM") == "mail.htm"
    assert store.read("LOTO", "EMail", "TXT") == "mail.txt"

    # The test deliberately uses synthetic credentials and never opens SQL.
    assert "[Nm_Server]" not in store.read("LOTO", "Conexao", "StrConexao")
    assert "[Nm_Database]" not in store.read("LOTO", "Conexao", "StrConexao")
    assert "[User]" not in store.read("LOTO", "Conexao", "StrConexao")
    assert "[Password]" not in store.read("LOTO", "Conexao", "StrConexao")

    window.close()
    app.processEvents()



def test_save_requires_nonempty_connection_fields(monkeypatch):
    app, window = make_window()
    store = MemorySettingsStore()
    controller = AlterarConfigController(window, store)
    controller.server.setText("NEA-TEST-SERVER")
    controller.username.setText("synthetic-user")
    controller.password.clear()

    monkeypatch.setattr(
        QMessageBox,
        "question",
        lambda *args, **kwargs: QMessageBox.StandardButton.Yes,
    )
    monkeypatch.setattr(QMessageBox, "warning", lambda *args, **kwargs: None)

    controller.save_profile()

    assert store.read("LOTO", "Conexao", "Nm_Server") == ""
    assert store.read("LOTO", "Conexao", "StrConexao") == ""
    window.close()
    app.processEvents()



def test_save_rejects_credentials_outside_legacy_codepage(monkeypatch):
    app, window = make_window()
    store = MemorySettingsStore()
    controller = AlterarConfigController(window, store)
    controller.server.setText("NEA-TEST-SERVER")
    controller.database.setText("dbBINGO")
    controller.username.setText("漢")
    controller.password.setText("synthetic-password")

    monkeypatch.setattr(
        QMessageBox,
        "question",
        lambda *args, **kwargs: QMessageBox.StandardButton.Yes,
    )
    monkeypatch.setattr(QMessageBox, "warning", lambda *args, **kwargs: None)

    controller.save_profile()

    assert store.read("LOTO", "Conexao", "Nm_Server") == ""
    assert store.read("LOTO", "Conexao", "User") == ""
    assert store.read("LOTO", "Conexao", "StrConexao") == ""
    window.close()
    app.processEvents()


def test_save_cancel_does_not_write(monkeypatch):
    app, window = make_window()
    store = MemorySettingsStore()
    controller = AlterarConfigController(window, store)
    controller.server.setText("SHOULD-NOT-BE-SAVED")

    monkeypatch.setattr(
        QMessageBox,
        "question",
        lambda *args, **kwargs: QMessageBox.StandardButton.No,
    )

    controller.save_profile()

    assert store.read("LOTO", "Conexao", "Nm_Server") == ""
    window.close()
    app.processEvents()



def test_save_with_malformed_template_is_blocked(monkeypatch):
    app, window = make_window()
    store = MemorySettingsStore()
    store.write("LOTO", "Conexao", "StrConexao", "invalid-template")
    controller = AlterarConfigController(window, store)
    controller.server.setText("LAB-SQL")
    controller.database.setText("dbBingo")
    controller.username.setText("synthetic-user")
    controller.password.setText("synthetic-password")

    monkeypatch.setattr(
        QMessageBox,
        "question",
        lambda *args, **kwargs: QMessageBox.StandardButton.Yes,
    )
    monkeypatch.setattr(QMessageBox, "warning", lambda *args, **kwargs: None)

    controller.save_profile()

    assert store.read("LOTO", "Conexao", "Nm_Server") == ""
    assert store.read("LOTO", "Conexao", "StrConexao") == "invalid-template"
    window.close()
    app.processEvents()


def test_invalid_stored_credential_blocks_save_without_overwrite(monkeypatch):
    app, window = make_window()
    store = MemorySettingsStore()
    store.write("LOTO", "Conexao", "User", "漢")  # not representable in CP-1252
    store.write("LOTO", "Conexao", "Password", cripto_legacy("synthetic-password"))
    store.write("LOTO", "Conexao", "Nm_Server", "ORIGINAL-SERVER")
    store.write("LOTO", "Conexao", "StrConexao", "invalid-template")
    controller = AlterarConfigController(window, store)

    assert not controller.ok_button.isEnabled()
    assert "salvamento bloqueado" in controller.status_label.text().lower()

    monkeypatch.setattr(QMessageBox, "warning", lambda *args, **kwargs: None)
    controller.server.setText("SHOULD-NOT-OVERWRITE")
    controller.save_profile()

    assert store.read("LOTO", "Conexao", "Nm_Server") == "ORIGINAL-SERVER"
    assert store.read("LOTO", "Conexao", "User") == "漢"
    window.close()
    app.processEvents()
