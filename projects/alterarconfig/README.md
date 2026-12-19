# AlterarConfig — Python + PySide6 + Qt Designer

Reconstrução independente para computador do utilitário VB6 `AlteraConfig.exe`.

## Referências examinadas

Repositório `alexoaraujo/sorteio`, ramificação `decompiler`:
- `decompiler/vb decompiler/REFERENCIAS/Projeto_AlteraConfig/frmConfigura.frm`
- `decompiler/33_ALTERACONFIG/REA_READBACK_2026-12-18.md`
- `decompiler/33_ALTERACONFIG/FRMCONFIGURA_VBGUARD_READBACK_2026-12-18.md`
- `decompiler/17_BASE_CONHECIMENTO/ALTERACONFIG_PERSISTENCIA_REGISTRO_2026-12-18.md`
- Reconstruções derivadas: `modCRIPTO.bas` e `modPersistencia.bas`.

## Interface

O arquivo `src/alterarconfig/ui/main_window.ui` mantém os grupos do formulário legado:
- seleção LOTO/LOTOMANIA;
- conexão: servidor, banco, usuário e senha;
- e-mail: nome, endereço e servidor remoto;
- modelos de e-mail HTM e TXT;
- botão OK com confirmação antes de salvar.

Abra o arquivo `.ui` no Qt Designer. Identificadores rastreáveis ao VB6 foram preservados, inclusive o controle de texto TXT chamado `txt`. A janela Qt foi ampliada para legibilidade; não é cópia pixel a pixel.

## Persistência no Registro

O VB6 usa `GetSetting`/`SaveSetting` no caminho:

```text
HKCU\Software\VB and VBA Program Settings\<AppName>\<Section>
```

Para o perfil selecionado (`LOTO` ou `LOTOMANIA`):
- `Conexao`: `Nm_Server`, `Nm_Database`, `User`, `Password`, `StrConexao`.
- `EMail`: `FromName`, `FromAddress`, `RemoteHost`, `HTM`, `TXT`.

O AppName `META.INI`, seção `LOTO`, é entrada separada do Registro para metadados; não é arquivo INI nesses pontos de chamada. A interface nova ainda não altera `Cd_Cliente`, `Cliente`, `CopyRight` e `Sistema`.

### Valores padrão e segurança

A desmontagem de `RecuperaRegistro` confirmou:
- banco padrão `dbBINGO`, reproduzido na interface;
- modelo padrão de `StrConexao`, reproduzido literalmente;
- servidor padrão fixo no executável, omitido até validação/autorização;
- usuário/senha padrão sensíveis, incluindo conta SQL privilegiada, deliberadamente não copiados.

Modelo literal confirmado:

```text
driver={SQL SERVER};server=[Nm_Server];UID=[User];PWD=[Password];database=[Nm_Database];
```

Se `StrConexao` não existir no Registro, usa-se o padrão. Se houver modelo personalizado, ele é preservado e expandido. Modelo sem os quatro marcadores bloqueia a gravação. Servidor, banco, usuário e senha também são obrigatórios. A cadeia é persistida, mas nenhum driver é chamado e nenhuma conexão SQL é aberta. Como contém `PWD`, pode manter senha em texto claro no Registro, conforme contrato legado; não exportar, registrar ou compartilhar.

## CRIPTO

A rotina reconstruída usa `Asc/Mid$/Chr$`, XOR cíclico e chave padrão `CCLSW`. A implementação Python usa CP-1252 como hipótese de Windows brasileiro e preserva bytes que o codec estrito não mapeia graficamente. Isso evita perda silenciosa, mas não certifica equivalência com o runtime VB6 x86/Windows. XOR é reversível e não é criptografia segura.

Se uma credencial existente não puder ser interpretada, o perfil fica bloqueado para gravação; não substituir valores silenciosamente.

## Limites funcionais

- Nenhuma conexão SQL Server é aberta ou testada.
- Nenhum procedimento armazenado é executado.
- Valores sensíveis do executável original não são incorporados.
- Metadados `META.INI/LOTO` não são alterados.
- Fora do Windows, a interface abre em modo de demonstração e o botão OK fica desativado.
- Equivalência integral depende de vetores capturados do executável original em Windows isolado.

## Instalação no Windows

```powershell
py -3.11 -m venv .venv
.\.venv\Scripts\Activate.ps1
python -m pip install --upgrade pip
pip install -e ".[dev]"
python -m alterarconfig
```

Interface visual: `src/alterarconfig/ui/main_window.ui` no Qt Designer.

## Testes

```powershell
pytest -q
```

A integração contínua executa testes de XOR, modelo literal, expansão, persistência em memória, bloqueio de sobrescrita, carregamento do Qt Designer e leitura/gravação isolada no Registro do Windows.
