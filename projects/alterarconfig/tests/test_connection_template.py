from alterarconfig.controller import (
    AlterarConfigController,
    CONNECTION_TEMPLATE,
    CONNECTION_TOKENS,
)


def test_connection_template_is_the_default_recovered_from_vb6():
    assert CONNECTION_TEMPLATE == (
        "driver={SQL SERVER};server=[Nm_Server];UID=[User];"
        "PWD=[Password];database=[Nm_Database];"
    )


def test_connection_template_has_the_four_documented_tokens():
    assert CONNECTION_TOKENS == (
        "[Nm_Server]", "[Nm_Database]", "[User]", "[Password]"
    )


def test_connection_template_expansion():
    value = AlterarConfigController._expand_connection(
        CONNECTION_TEMPLATE, "localhost\\SQLEXPRESS", "dbBingo", "appuser", "secret"
    )
    assert value == (
        "driver={SQL SERVER};server=localhost\\SQLEXPRESS;UID=appuser;"
        "PWD=secret;database=dbBingo;"
    )
    assert "[" not in value
