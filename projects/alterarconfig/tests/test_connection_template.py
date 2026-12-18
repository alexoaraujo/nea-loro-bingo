from alterarconfig.controller import (
    AlterarConfigController,
    CONNECTION_TOKENS,
)


def test_connection_template_requires_exact_four_legacy_markers():
    assert CONNECTION_TOKENS == (
        "[Nm_Server]", "[Nm_Database]", "[User]", "[Password]"
    )


def test_connection_template_expansion_uses_existing_template():
    # Synthetic template fixture only; not a claimed default from the legacy EXE.
    template = (
        "SERVER=[Nm_Server];DATABASE=[Nm_Database];"
        "UID=[User];PWD=[Password]"
    )
    value = AlterarConfigController._expand_connection(
        template, "localhost\\SQLEXPRESS", "dbBingo", "appuser", "secret"
    )
    assert value == (
        "SERVER=localhost\\SQLEXPRESS;DATABASE=dbBingo;"
        "UID=appuser;PWD=secret"
    )
    assert "[" not in value
