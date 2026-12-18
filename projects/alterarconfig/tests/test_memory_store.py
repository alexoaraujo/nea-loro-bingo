from alterarconfig.persistence.windows_registry import MemorySettingsStore


def test_memory_store_round_trip():
    store = MemorySettingsStore()
    store.write("LOTO", "Conexao", "Nm_Server", "localhost")
    assert store.read("LOTO", "Conexao", "Nm_Server") == "localhost"


def test_memory_store_default():
    store = MemorySettingsStore()
    assert store.read("LOTO", "Conexao", "Nm_Server", "default") == "default"
