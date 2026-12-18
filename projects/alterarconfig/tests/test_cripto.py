from alterarconfig.compat.cripto import cripto_legacy

import pytest


def test_xor_round_trip_ascii():
    original = "usuario123"
    encoded = cripto_legacy(original)
    assert encoded != original
    assert cripto_legacy(encoded) == original


def test_xor_round_trip_portuguese_cp1252():
    original = "Configuração São Paulo"
    assert cripto_legacy(cripto_legacy(original)) == original


def test_xor_preserves_cp1252_undefined_byte_values():
    # Â (0xC2) XOR C (0x43) produces byte 0x81, which Python's
    # strict cp1252 codec rejects. The compatibility adapter must preserve it.
    encoded = cripto_legacy("Â")
    assert encoded == "\u0081"
    assert cripto_legacy(encoded) == "Â"


def test_custom_key_round_trip():
    original = "senha"
    assert cripto_legacy(cripto_legacy(original, "CHAVE"), "CHAVE") == original


def test_explicit_empty_key_is_rejected():
    with pytest.raises(ValueError):
        cripto_legacy("senha", "")
