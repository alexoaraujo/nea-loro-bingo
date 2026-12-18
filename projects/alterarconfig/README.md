# AlterarConfig — Python + PySide6 + Qt Designer

Reconstrução desktop independente do utilitário VB6 `AlteraConfig.exe`.

## Referências examinadas

Repositório `alexoaraujo/sorteio`, branch `decompiler`:

- `decompiler/vb decompiler/REFERENCIAS/Projeto_AlteraConfig/frmConfigura.frm`
- `decompiler/33_ALTERACONFIG/REA_READBACK_2026-12-18.md`
- `decompiler/33_ALTERACONFIG/FRMCONFIGURA_VBGUARD_READBACK_2026-12-18.md`
- `decompiler/17_BASE_CONHECIMENTO/ALTERACONFIG_PERSISTENCIA_REGISTRO_2026-12-18.md`
- Reconstruções derivadas: `decompiler/33_ALTERACONFIG/reconstruido/modCRIPTO.bas` e `modPersistencia.bas`.

## Interface

O arquivo `src/alterarconfig/ui/main_window.ui` mantém os grupos do formulário legado:

- seleção LOTO / LOTOMANIA (LOTO inicial);
- Conexão: servidor, banco, usuário e senha;
- EMAIL: nome da conta, endereço e servidor remoto;
- Modelo EMAIL: HTM e TXT;
- botão OK com confirmação antes de salvar.

Abra o arquivo `.ui` no Qt Designer. Os identificadores dos controles são rastreáveis ao VB6; o campo de texto TXT preserva o nome original `txt`. A janela Qt é ampliada para legibilidade moderna e não é uma cópia pixel a pixel.

## Persistência

O VB6 usa `GetSetting` / `SaveSetting` no caminho:

```text
HKCU\Software\VB and VBA Program Settings\<AppName>\<Section>
```

Para o perfil selecionado (`LOTO` ou `LOTOMANIA`):

- `Conexao`: `Nm_Server`, `Nm_Database`, `User`, `Password`, `StrConexao`.
- `EMail`: `FromName`, `FromAddress`, `RemoteHost`, `HTM`, `TXT`.

O AppName `META.INI`, seção `LOTO`, é uma entrada separada do Registro para metadados. Não é um arquivo INI nesses callsites. A nova interface ainda não altera os metadados `Cd_Cliente`, `Cliente`, `CopyRight` e `Sistema`.

### Defaults e limites de segurança

A desmontagem de `RecuperaRegistro` confirmou:
- banco default `dbBINGO`, reproduzido na interface;
- template default de `StrConexao`, reproduzido exatamente;
- servidor default hardcoded no executável, omitido desta implementação até validação e autorização;
- defaults hardcoded de usuário/senha, incluindo uma conta SQL privilegiada e uma senha, deliberadamente não copiados.

Template literal confirmado:

```text
driver={SQL SERVER};server=[Nm_Server];UID=[User];PWD=[Password];database=[Nm_Database];
```

Se `StrConexao` não existir no Registro, a aplicação usa esse default. Se existir um template customizado, ele é preservado e expandido. Um template customizado sem os quatro marcadores causa bloqueio de gravação. Servidor, banco, usuário e senha também são obrigatórios antes de salvar. A string é persistida, mas nenhum driver é chamado e nenhuma conexão SQL é aberta. Como o template inclui `PWD`, a string expandida pode manter a senha em texto claro no Registro, conforme o contrato legado; por isso não deve ser exportada, registrada em logs ou compartilhada.

## CRIPTO

A rotina reconstruída usa `Asc/Mid$/Chr$`, XOR cíclico e chave default `CCLSW`. A implementação Python usa CP-1252 como hipótese de Windows brasileiro e preserva bytes que o codec estrito do Python não mapeia graficamente. A adaptação evita perda silenciosa, mas ainda não é equivalência certificada com o runtime VB6 x86/Windows. XOR é reversível e não é criptografia segura.

Se uma credencial existente não puder ser interpretada, o perfil fica bloqueado para gravação; o aplicativo não deve substituir silenciosamente os valores originais.

## Limites funcionais

- Nenhuma conexão SQL Server é aberta ou testada.
- Nenhum procedimento armazenado é executado.
- Defaults sensíveis do executável original não são incorporados.
- Metadados `META.INI/LOTO` não são alterados.
- Fora do Windows, a interface abre em modo demonstração e o botão OK fica desativado.
- A equivalência integral depende de vetores capturados do executável original em Windows isolado.

## Instalação no Windows

```powershell
py -3.11 -m venv .venv
.\.venv\Scripts\Activate.ps1
python -m pip install --upgrade pip
pip install -e ".[dev]"
python -m alterarconfig
```

Editar visualmente: abrir `src/alterarconfig/ui/main_window.ui` no Qt Designer.

## Testes

```powershell
pytest -q
```

A CI executa testes de XOR, template literal, expansão, persistência em memória, bloqueio de sobrescrita, carregamento do Qt Designer e leitura/gravação isolada no Registro do Windows.
