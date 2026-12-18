"""Compatibilidade candidata com frmConfigura.CRIPTO do VB6.

A evidência estática descreve XOR repetitivo sobre caracteres ANSI,
com chave padrão CCLSW. A página 1252 é uma hipótese para Windows
brasileiro e precisa ser confrontada com o runtime VB6 original.
Isto NÃO é criptografia segura.
"""

from __future__ import annotations

DEFAULT_KEY = "CCLSW"
DEFAULT_ENCODING = "cp1252"


def cripto_legacy(
    value: str,
    key: str = DEFAULT_KEY,
    *,
    encoding: str = DEFAULT_ENCODING,
) -> str:
    """Aplica o XOR cíclico compatível com a rotina reconstruída.

    O mesmo procedimento cifra e decifra. Caracteres não representáveis
    na página ANSI selecionada geram UnicodeEncodeError, em vez de
    substituição silenciosa de bytes.
    """
    if not key:
        raise ValueError("A chave não pode ser vazia.")

    data = value.encode(encoding, errors="strict")
    key_bytes = key.encode(encoding, errors="strict")
    result = bytes(
        byte ^ key_bytes[index % len(key_bytes)]
        for index, byte in enumerate(data)
    )
    return result.decode(encoding, errors="strict")
