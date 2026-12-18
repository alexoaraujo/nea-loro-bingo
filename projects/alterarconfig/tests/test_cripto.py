from alterarconfig.compat.cripto import cripto_legacy


def test_xor_round_trip_ascii():
    original = "usuario123"
    encoded = cripto_legacy(original)
    assert encoded != original
    assert cripto_legacy(encoded) == original


def test_xor_round_trip_portuguese_cp1252():
    original = "Configuração São Paulo"
    assert cripto_legacy(cripto_legacy(original)) == original


def test_custom_key_round_trip():
    original = "senha"
    assert cripto_legacy(cripto_legacy(original, "CHAVE"), "CHAVE") == original
