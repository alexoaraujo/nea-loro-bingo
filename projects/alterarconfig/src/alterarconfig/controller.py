"""Controlador da interface AlterarConfig."""

from __future__ import annotations

from PySide6.QtWidgets import QMessageBox, QMainWindow, QLineEdit

from alterarconfig.compat.cripto import cripto_legacy
from alterarconfig.persistence.windows_registry import SettingsStore


CONNECTION_KEYS = ("Nm_Server", "Nm_Database", "User", "Password")
EMAIL_KEYS = ("FromName", "FromAddress", "RemoteHost", "HTM", "TXT")


class AlterarConfigController:
    def __init__(self, window: QMainWindow, store: SettingsStore) -> None:
        self.window = window
        self.store = store
        self._bind()

    def _widget(self, name: str):
        widget = self.window.findChild(object, name)
        if widget is None:
            raise RuntimeError(f"Controle Qt ausente: {name}")
        return widget

    def _bind(self) -> None:
        self.profile = self._widget("cmbProfile")
        self.server = self._widget("txtNmServer")
        self.database = self._widget("txtNmDatabase")
        self.username = self._widget("txtUsuario")
        self.password = self._widget("txtSenha")
        self.from_name = self._widget("txtFromName")
        self.from_address = self._widget("txtFromAddress")
        self.remote_host = self._widget("txtRemoteHost")
        self.htm = self._widget("txtHTM")
        self.txt = self._widget("txtTXT")

        self._widget("btnLoad").clicked.connect(self.load_profile)
        self._widget("btnSave").clicked.connect(self.save_profile)
        self._widget("btnClose").clicked.connect(self.window.close)
        self.profile.currentTextChanged.connect(self.load_profile)
        self.load_profile()

    def _profile(self) -> str:
        return self.profile.currentText().upper()

    def load_profile(self) -> None:
        app = self._profile()
        self.server.setText(self.store.read(app, "Conexao", "Nm_Server"))
        self.database.setText(self.store.read(app, "Conexao", "Nm_Database"))

        # O Registro contém valores XOR do legado; decodificação é compatibilidade
        # candidata, não uma prova de igualdade byte a byte com VB6.
        for widget, key in ((self.username, "User"), (self.password, "Password")):
            encoded = self.store.read(app, "Conexao", key)
            try:
                widget.setText(cripto_legacy(encoded) if encoded else "")
            except (UnicodeError, ValueError):
                widget.clear()

        for widget, key in (
            (self.from_name, "FromName"),
            (self.from_address, "FromAddress"),
            (self.remote_host, "RemoteHost"),
            (self.htm, "HTM"),
            (self.txt, "TXT"),
        ):
            widget.setText(self.store.read(app, "EMail", key))

        self.window.statusBar().showMessage(f"Perfil {app} carregado")

    def save_profile(self) -> None:
        app = self._profile()
        try:
            values = {
                "Nm_Server": self.server.text().strip(),
                "Nm_Database": self.database.text().strip(),
                "User": cripto_legacy(self.username.text()),
                "Password": cripto_legacy(self.password.text()),
            }
            email_values = {
                "FromName": self.from_name.text(),
                "FromAddress": self.from_address.text(),
                "RemoteHost": self.remote_host.text(),
                "HTM": self.htm.text(),
                "TXT": self.txt.text(),
            }
            for key, value in values.items():
                self.store.write(app, "Conexao", key, value)
            for key, value in email_values.items():
                self.store.write(app, "EMail", key, value)
        except Exception as exc:
            QMessageBox.critical(self.window, "Falha ao salvar", str(exc))
            return

        self.window.statusBar().showMessage(
            f"Configurações do perfil {app} gravadas. Nenhuma conexão SQL foi aberta."
        )
        QMessageBox.information(
            self.window,
            "Configuração salva",
            "Os campos de Conexao e EMail foram gravados no Registro do usuário. "
            "StrConexao foi preservada sem alteração nesta versão.",
        )
