"""Acesso explícito à persistência VB6 no Registro do Windows."""

from __future__ import annotations

import sys
from typing import Protocol

ROOT = r"Software\VB and VBA Program Settings"
PROFILES = {"LOTO", "LOTOMANIA"}


class SettingsStore(Protocol):
    def read(self, app_name: str, section: str, key: str, default: str = "") -> str: ...
    def write(self, app_name: str, section: str, key: str, value: str) -> None: ...


class WindowsRegistryStore:
    """Adapta GetSetting/SaveSetting para a raiz documentada do VB6."""

    def __init__(self) -> None:
        if sys.platform != "win32":
            raise OSError("A persistência compatível com VB6 exige Windows.")
        import winreg
        self._winreg = winreg

    @staticmethod
    def _validate(app_name: str, section: str, key: str) -> None:
        if app_name not in PROFILES and app_name != "META.INI":
            raise ValueError("AppName não reconhecido.")
        if not section or not key:
            raise ValueError("Seção e chave são obrigatórias.")

    def read(self, app_name: str, section: str, key: str, default: str = "") -> str:
        self._validate(app_name, section, key)
        path = ROOT + "\\" + app_name + "\\" + section
        try:
            with self._winreg.OpenKey(self._winreg.HKEY_CURRENT_USER, path) as handle:
                value, _ = self._winreg.QueryValueEx(handle, key)
                return str(value)
        except FileNotFoundError:
            return default

    def write(self, app_name: str, section: str, key: str, value: str) -> None:
        self._validate(app_name, section, key)
        path = ROOT + "\\" + app_name + "\\" + section
        with self._winreg.CreateKeyEx(
            self._winreg.HKEY_CURRENT_USER,
            path,
            0,
            self._winreg.KEY_SET_VALUE,
        ) as handle:
            self._winreg.SetValueEx(handle, key, 0, self._winreg.REG_SZ, value)


class MemorySettingsStore:
    """Store em memória para testes e pré-visualização; nunca persiste."""

    def __init__(self) -> None:
        self._values: dict[tuple[str, str, str], str] = {}

    def read(self, app_name: str, section: str, key: str, default: str = "") -> str:
        return self._values.get((app_name, section, key), default)

    def write(self, app_name: str, section: str, key: str, value: str) -> None:
        self._values[(app_name, section, key)] = value
