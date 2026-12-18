# AlterarConfig — Python + PySide6 + Qt Designer

Reconstrução desktop independente do utilitário VB6 `AlteraConfig.exe`.

## Referências examinadas

Repositório `alexoaraujo/sorteio`, branch `decompiler`:

- Formulário: `decompiler/vb decompiler/REFERENCIAS/Projeto_AlteraConfig/frmConfigura.frm`.
- Readback estático: `decompiler/33_ALTERACONFIG/REA_READBACK_2026-12-18.md`.
- Adendo de formulário/persistência: `decompiler/33_ALTERACONFIG/FRMCONFIGURA_VBGUARD_READBACK_2026-12-18.md`.
- Reconstruções: `decompiler/33_ALTERACONFIG/reconstruido/modCRIPTO.bas` e `modPersistencia.bas`.

## Interface

O arquivo `src/alterarconfig/ui/main_window.ui` reproduz a estrutura do formulário original:

- seleção por opção LOTO / LOTOMANIA (LOTO inicial);
- grupo Conexão: servidor, banco, usuário e senha;
- grupo EMAIL: nome da conta, endereço e servidor remoto;
- grupo Modelo EMAIL: HTM e TXT;
- botão OK, com confirmação antes de salvar.

Abra o `.ui` no Qt Designer para editar posições, dimensões, fontes e propriedades. Os nomes dos controles foram mantidos próximos aos identificadores VB6 para facilitar rastreabilidade. O campo de texto do modelo TXT preserva o identificador original `txt`. A tela Qt é ampliada para legibilidade moderna e não é uma reprodução pixel a pixel do formulário VB6.

## Contrato de persistência reconstruído

O readback identifica chamadas do runtime VB6 `rtcGetSetting`/`rtcSaveSetting`, com raiz:

`HKCU\\Software\\VB and VBA Program Settings\\<AppName>\\<Section>`

Para o perfil selecionado:

- `Conexao`: `Nm_Server`, `Nm_Database`, `User`, `Password`, `StrConexao`.
- `EMail`: `FromName`, `FromAddress`, `RemoteHost`, `HTM`, `TXT`.

A aplicação carrega e grava as cinco chaves de Conexao, incluindo `StrConexao`, e as cinco chaves de EMail. A implementação exige um `StrConexao` já presente no Registro e com os quatro marcadores `[Nm_Server]`, `[Nm_Database]`, `[User]` e `[Password]`. Se estiver ausente ou não corresponder, o salvamento é bloqueado. O formato candidato do PE não é tratado como default certificado.

O perfil `META.INI/LOTO` (metadados `Cd_Cliente`, `Cliente`, `CopyRight`, `Sistema`) é escrito pelo fluxo original com dados de objeto/runtime ainda não reconstruídos como campos editáveis desta tela. Esta versão não altera esses metadados.

## CRIPTO e segurança

A reconstrução VB6 descreve XOR cíclico caractere a caractere via `Asc/Mid$/Chr# AlterarConfig — Python + PySide6 + Qt Designer

Reconstrução desktop independente do utilitário VB6 `AlteraConfig.exe`.

## Referências examinadas

Repositório `alexoaraujo/sorteio`, branch `decompiler`:

- Formulário: `decompiler/vb decompiler/REFERENCIAS/Projeto_AlteraConfig/frmConfigura.frm`.
- Readback estático: `decompiler/33_ALTERACONFIG/REA_READBACK_2026-12-18.md`.
- Adendo de formulário/persistência: `decompiler/33_ALTERACONFIG/FRMCONFIGURA_VBGUARD_READBACK_2026-12-18.md`.
- Reconstruções: `decompiler/33_ALTERACONFIG/reconstruido/modCRIPTO.bas` e `modPersistencia.bas`.

## Interface

O arquivo `src/alterarconfig/ui/main_window.ui` reproduz a estrutura do formulário original:

- seleção por opção LOTO / LOTOMANIA (LOTO inicial);
- grupo Conexão: servidor, banco, usuário e senha;
- grupo EMAIL: nome da conta, endereço e servidor remoto;
- grupo Modelo EMAIL: HTM e TXT;
- botão OK, com confirmação antes de salvar.

Abra o `.ui` no Qt Designer para editar posições, dimensões, fontes e propriedades. Os nomes dos controles foram mantidos próximos aos identificadores VB6 para facilitar rastreabilidade. O campo de texto do modelo TXT preserva o identificador original `txt`. A tela Qt é ampliada para legibilidade moderna e não é uma reprodução pixel a pixel do formulário VB6.

## Contrato de persistência reconstruído

O readback identifica chamadas do runtime VB6 `rtcGetSetting`/`rtcSaveSetting`, com raiz:

`HKCU\\Software\\VB and VBA Program Settings\\<AppName>\\<Section>`

Para o perfil selecionado:

- `Conexao`: `Nm_Server`, `Nm_Database`, `User`, `Password`, `StrConexao`.
- `EMail`: `FromName`, `FromAddress`, `RemoteHost`, `HTM`, `TXT`.

A aplicação carrega e grava as cinco chaves de Conexao, incluindo `StrConexao`, e as cinco chaves de EMail. A implementação exige um `StrConexao` já presente no Registro e com os quatro marcadores `[Nm_Server]`, `[Nm_Database]`, `[User]` e `[Password]`. Se estiver ausente ou não corresponder, o salvamento é bloqueado. O formato candidato do PE não é tratado como default certificado.

O perfil `META.INI/LOTO` (metadados `Cd_Cliente`, `Cliente`, `CopyRight`, `Sistema`) é escrito pelo fluxo original com dados de objeto/runtime ainda não reconstruídos como campos editáveis desta tela. Esta versão não altera esses metadados.

## CRIPTO e segurança

, chave default `CCLSW`, usando o ANSI code page ativo do Windows. A implementação Python usa CP-1252 como hipótese de ambiente Windows brasileiro e preserva os bytes sem mapeamento gráfico para evitar perda pelo codec estrito. É compatibilidade candidata, ainda não certificada byte a byte em VB6 x86/Windows. XOR é reversível e não é criptografia segura. Não registrar usuário/senha em logs.

## Limites funcionais

- Nenhuma conexão SQL Server é aberta ou testada.
- Nenhum procedimento armazenado é executado.
- A string `StrConexao` é expandida somente a partir de template preexistente com os quatro marcadores; sem esse template, o salvamento é bloqueado. Não é consumida por driver nesta etapa.
- Metadados `META.INI/LOTO` não são alterados.
- Fora do Windows, a interface abre em modo demonstração e o botão OK fica desativado.
- A equivalência integral exige comparação dinâmica com o executável VB6 original em ambiente Windows isolado.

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

A CI executa os testes de XOR, template, persistência em memória e carregamento do formulário Qt Designer.
