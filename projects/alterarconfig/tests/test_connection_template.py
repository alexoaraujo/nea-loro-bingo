from alterarconfig.controller import (
    AlterarConfigController,
    CONNECTION_TEMPLATE,
)


def test_connection_template_has_the_four_documented_tokens():
    assert "[Nm_Server]" in CONNECTION_TEMPLATE
    assert "[Nm_Database]" in CONNECTION_TEMPLATE
    assert "[User]" in CONNECTION_TEMPLATE
    assert "[Password]" in CONNECTION_TEMPLATE


def test_connection_template_expansion():
    value = AlterarConfigController._expand_connection(
        CONNECTION_TEMPLATE, "localhost\\SQLEXPRESS", "dbBingo", "appuser", "secret"
    )
    assert value == (
        "driver={SQL SERVER};server=localhost\\SQLEXPRESS;"
        "UID=appuser;PWD=secret;database=dbBingo;"
    )
    assert "[" not in value
