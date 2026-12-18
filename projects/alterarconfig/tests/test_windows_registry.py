import sys
import uuid

import pytest

pytestmark = pytest.mark.skipif(sys.platform != "win32", reason="Windows Registry only")


def test_windows_registry_store_round_trip_in_temporary_section():
    import winreg

    from alterarconfig.persistence.windows_registry import (
        ROOT,
        WindowsRegistryStore,
    )

    section = "_NEA_LORO_BINGO_CI_" + uuid.uuid4().hex
    key = "synthetic_probe"
    store = WindowsRegistryStore()
    path = ROOT + "\\LOTO\\" + section

    try:
        store.write("LOTO", section, key, "synthetic-only")
        assert store.read("LOTO", section, key) == "synthetic-only"
    finally:
        try:
            with winreg.OpenKey(
                winreg.HKEY_CURRENT_USER, path, 0, winreg.KEY_SET_VALUE
            ) as handle:
                winreg.DeleteValue(handle, key)
        except FileNotFoundError:
            pass
        try:
            winreg.DeleteKey(winreg.HKEY_CURRENT_USER, path)
        except FileNotFoundError:
            pass
