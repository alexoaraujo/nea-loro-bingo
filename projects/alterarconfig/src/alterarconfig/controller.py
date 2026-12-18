"""Controlador da interface fiel ao fluxo conhecido de frmConfigura."""

from __future__ import annotations

from PySide6.QtWidgets import (
    QDialog, QLabel, QLineEdit, QMessageBox, QPushButton, QRadioButton,
)

from alterarconfig.compat.cripto import cripto_legacy
from alterarconfig.persistence.windows_registry import SettingsStore

# Literal recuperado do argumento default de GetSetting em RecuperaRegistro.
# Valores de servidor/usuário/senha hardcoded do legado não são copiados.
DEFAULT_DATABASE = "dbBINGO"

CONNECTION_TEMPLATE = (
    "driver={SQL SERVER};server=[Nm_Server];UID=[User];"
    "PWD=[Password];database=[Nm_Database];"
)
CONNECTION_TOKENS = ("[Nm_Server]", "[Nm_Database]", "[User]", "[Password]")


class AlterarConfigController:
    def __init__(self, window: QDialog, store: SettingsStore) -> None:
        self.window = window
        self.store = store
        self.status_label = self._widget("lblStatus", QLabel)
        self._profile_load_error = False
        self._bind()

    def _widget(self, name: str, expected_type):
        widget = self.window.findChild(expected_type, name)
        if widget is None:
            raise RuntimeError(f"Controle Qt ausente ou incompatível: {name}")
        return widget

    def _bind(self) -> None:
        self.opt_loto = self._widget("optLoto", QRadioButton)
        self.opt_lotomania = self._widget("optLotoMania", QRadioButton)
        self.server = self._widget("txtNm_Server", QLineEdit)
        self.database = self._widget("txtNm_Database", QLineEdit)
        self.username = self._widget("txtUsuario", QLineEdit)
        self.password = self._widget("txtSenha", QLineEdit)
        self.from_name = self._widget("txtEMailFromName", QLineEdit)
        self.from_address = self._widget("txtEMailFromAddress", QLineEdit)
        self.remote_host = self._widget("txtEMailRemoteHost", QLineEdit)
        self.htm = self._widget("txtHTM", QLineEdit)
        self.txt = self._widget("txt", QLineEdit)
        self.ok_button = self._widget("cmdOk", QPushButton)

        self.ok_button.clicked.connect(self.save_profile)
        self.opt_loto.clicked.connect(self.load_profile)
        self.opt_lotomania.clicked.connect(self.load_profile)
        self.load_profile()

    def _profile(self) -> str:
        return "LOTOMANIA" if self.opt_lotomania.isChecked() else "LOTO"

    @staticmethod
    def _expand_connection(
        template: str, server: str, database: str, username: str, password: str
    ) -> str:
        return (
            template.replace("[Nm_Server]", server)
            .replace("[Nm_Database]", database)
            .replace("[User]", username)
            .replace("[Password]", password)
        )

    def load_profile(self) -> None:
        app = self._profile()
        self._profile_load_error = False
        self.server.setText(self.store.read(app, "Conexao", "Nm_Server"))
        self.database.setText(self.store.read(app, "Conexao", "Nm_Database", DEFAULT_DATABASE))

        for widget, key in ((self.username, "User"), (self.password, "Password")):
            encrypted = self.store.read(app, "Conexao", key)
            try:
                widget.setText(cripto_legacy(encrypted) if encrypted else "")
            except (UnicodeError, ValueError):
                # Não sobrescrever silenciosamente credencial que não pôde
                # ser interpretada. O perfil fica somente para leitura.
                widget.clear()
                self._profile_load_error = True

        for widget, key in (
            (self.from_name, "FromName"),
            (self.from_address, "FromAddress"),
            (self.remote_host, "RemoteHost"),
            (self.htm, "HTM"),
            (self.txt, "TXT"),
        ):
            widget.setText(self.store.read(app, "EMail", key))

        self.window.setWindowTitle(f"Altera Configurações ({app})")
        if self._profile_load_error:
            self.status_label.setText(
                "Leitura incompleta: credencial incompatível; salvamento bloqueado."
            )
            self.ok_button.setEnabled(False)
        else:
            self.status_label.setText(f"Perfil {app} carregado")
            self.ok_button.setEnabled(True)

    def save_profile(self) -> None:
        if self._profile_load_error:
            QMessageBox.warning(
                self.window,
                "Salvamento bloqueado",
                "Uma credencial existente não pôde ser interpretada. "
                "Nenhum valor será sobrescrito. Corrija a compatibilidade "
                "com o registro original antes de salvar.",
            )
            return

        app = self._profile()
        answer = QMessageBox.question(
            self.window,
            "Confirmar configuração",
            f"Atualiza configurações do {app}?",
            QMessageBox.StandardButton.Yes | QMessageBox.StandardButton.No,
            QMessageBox.StandardButton.No,
        )
        if answer != QMessageBox.StandardButton.Yes:
            return

        username = self.username.text()
        password = self.password.text()
        required = {
            "servidor": self.server.text().strip(),
            "banco de dados": self.database.text().strip(),
            "usuário": username.strip(),
            "senha": password,
        }
        missing = [name for name, value in required.items() if not value]
        if missing:
            QMessageBox.warning(
                self.window,
                "Campos obrigatórios",
                "Preencha os campos obrigatórios: " + ", ".join(missing) + ".",
            )
            return

        template = self.store.read(app, "Conexao", "StrConexao", CONNECTION_TEMPLATE)
        if not template or not all(token in template for token in CONNECTION_TOKENS):
            self.status_label.setText(
                "Salvamento bloqueado: StrConexao não contém os quatro marcadores."
            )
            QMessageBox.warning(
                self.window,
                "Template de conexão não validado",
                "O template StrConexao customizado não contém os quatro "
                "marcadores obrigatórios. Nenhuma configuração foi gravada.",
            )
            return

        try:
            encrypted_username = cripto_legacy(username)
            encrypted_password = cripto_legacy(password)
        except (UnicodeError, ValueError):
            QMessageBox.warning(
                self.window,
                "Credencial incompatível",
                "Usuário ou senha contém caracteres não representáveis na página "
                "ANSI de compatibilidade selecionada. Nenhuma configuração foi gravada.",
            )
            return

        connection_string = self._expand_connection(
            template, self.server.text(), self.database.text(), username, password
        )
        connection_values = {
            "Nm_Server": self.server.text(),
            "Nm_Database": self.database.text(),
            "User": encrypted_username,
            "Password": encrypted_password,
            "StrConexao": connection_string,
        }
        email_values = {
            "FromName": self.from_name.text(),
            "FromAddress": self.from_address.text(),
            "RemoteHost": self.remote_host.text(),
            "HTM": self.htm.text(),
            "TXT": self.txt.text(),
        }

        try:
            for key, value in connection_values.items():
                self.store.write(app, "Conexao", key, value)
            for key, value in email_values.items():
                self.store.write(app, "EMail", key, value)
        except Exception:
            # Não incluir texto da exceção: drivers/implementações podem
            # incorporar dados sensíveis em mensagens de erro.
            QMessageBox.critical(
                self.window,
                "Falha ao salvar",
                "Não foi possível concluir a gravação. Verifique o Registro "
                "e compare os valores antes de tentar novamente.",
            )
            return

        self.status_label.setText(f"Configurações do perfil {app} gravadas.")
        QMessageBox.information(
            self.window,
            "Configuração salva",
            f"As configurações de conexão e e-mail do perfil {app} foram gravadas. "
            "Nenhuma conexão com SQL Server foi aberta.",
        )
