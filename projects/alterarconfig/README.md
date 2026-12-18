# AlterarConfig — PySide6

Primeira reconstrução desktop do utilitário VB6 `AlteraConfig.exe`.

## Evidências usadas

Referência principal: `alexoaraujo/sorteio`, branch `decompiler`.

- Formulário original: `decompiler/vb decompiler/REFERENCIAS/Projeto_AlteraConfig/frmConfigura.frm`.
- Readback estático: `decompiler/33_ALTERACONFIG/FRMCONFIGURA_VBGUARD_READBACK_2026-12-18.md`.
- Contratos de persistência: `decompiler/33_ALTERACONFIG/REA_READBACK_2026-12-18.md`.
- Implementação VB6 reconstruída de referência: `decompiler/33_ALTERACONFIG/reconstruido/modPersistencia.bas` e `modCRIPTO.bas`.

## Controles identificados

- Perfil: LOTO / LOTOMANIA.
- Conexão: `Nm_Server`, `Nm_Database`, `User`, `Password`.
- E-mail: `FromName`, `FromAddress`, `RemoteHost`, `HTM`, `TXT`.
- Ação original: `cmdOk`.

## Persistência

A evidência estática aponta GetSetting/SaveSetting do VB6, sob:

`HKEY_CURRENT_USER\\Software\\VB and VBA Program Settings\\<AppName>\\<Section>`

Para conexão e e-mail, AppName é LOTO ou LOTOMANIA. A aplicação grava as chaves conhecidas em `Conexao` e `EMail`.

**Importante:** a implementação atual não grava `StrConexao`, não executa teste de conexão e não altera configurações de SQL Server. Isso evita assumir detalhes ainda não certificados. O XOR legado é reversível e não é criptografia moderna.

## Instalação (Windows)

```powershell
py -3.11 -m venv .venv
.\.venv\Scripts\Activate.ps1
python -m pip install --upgrade pip
pip install -e ".[dev]"
python -m alterarconfig
```

Abrir o arquivo `src/alterarconfig/ui/main_window.ui` no Qt Designer para editar a interface.

## Testes

```powershell
pytest
```

## Limitações atuais

- Interface inicial; ainda precisa de comparação visual com o formulário original em execução.
- A rotina CRIPTO implementa XOR ANSI com página Windows-1252 como hipótese explícita; requer comparação byte a byte em Windows x86/VB6.
- Os metadados `META.INI/LOTO` e as opções de impressão/fotos/layout ainda não estão expostos na UI.
- Nenhuma senha é escrita em logs.
