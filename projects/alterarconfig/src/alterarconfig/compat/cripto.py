"""Compatibilidade candidata com frmConfigura.CRIPTO do VB6.

A rotina reconstruída usa Asc/Mid$/Chr$ e XOR cíclico com a chave
default CCLSW. O ANSI code page real depende do Windows de execução.
CP-1252 é a hipótese do ambiente brasileiro, ainda não certificada
contra o runtime VB6 x86. Não é criptografia segura.
"""

from __future__ import annotations

DEFAULT_KEY = "CCLSW"
DEFAULT_ENCODING = "cp1252"

# CP-1252 deixa cinco bytes sem mapeamento gráfico. O Windows/VB6 pode
# preservá-los como controles C1 ao converter ANSI para BSTR. O codec
# Python estrito rejeita esses bytes; esta tabela mantém a transformação
# reversível, sem descartar informação. A equivalência exata ainda exige
# um vetor produzido pelo executável original no Windows.
_CP1252_SPECIAL = {
    0x81: "\u0081",
    0x8D: "\u008D",
    0x8F: "\u008F",
    0x90: "\u0090",
    0x9D: "\u009D",
}
_CP1252_DECODE = {}
for _byte in range(256):
    try:
        _char = bytes((_byte,)).decode("cp1252", errors="strict")
    except UnicodeDecodeError:
        _char = _CP1252_SPECIAL[_byte]
    _CP1252_DECODE[_byte] = _char
_CP1252_ENCODE = {char: byte for byte, char in _CP1252_DECODE.items()}


def _encode_ansi(value: str, encoding: str) -> bytes:
    if encoding.lower().replace("_", "-") in {"cp1252", "windows-1252"}:
        try:
            return bytes(_CP1252_ENCODE[char] for char in value)
        except KeyError as exc:
            raise UnicodeEncodeError(
                "cp1252", value, value.index(exc.args[0]), value.index(exc.args[0]) + 1,
                "caractere não representável na página ANSI selecionada",
            ) from None
    return value.encode(encoding, errors="strict")


def _decode_ansi(data: bytes, encoding: str) -> str:
    if encoding.lower().replace("_", "-") in {"cp1252", "windows-1252"}:
        return "".join(_CP1252_DECODE[byte] for byte in data)
    return data.decode(encoding, errors="strict")


def cripto_legacy(
    value: str,
    key: str = DEFAULT_KEY,
    *,
    encoding: str = DEFAULT_ENCODING,
) -> str:
    """Aplica XOR ANSI cíclico; a mesma função cifra e decifra.

    Uma chave explicitamente vazia é rejeitada, conforme o caminho de erro
    esperado para a rotina VB6 reconstruída quando o argumento é fornecido
    vazio. A omissão do argumento usa CCLSW.
    """
    if not key:
        raise ValueError("A chave não pode ser vazia.")

    data = _encode_ansi(value, encoding)
    key_bytes = _encode_ansi(key, encoding)
    result = bytes(
        byte ^ key_bytes[index % len(key_bytes)]
        for index, byte in enumerate(data)
    )
    return _decode_ansi(result, encoding)
