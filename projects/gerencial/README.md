# Gerencial — projeto independente PySide6

Branch `desktop/gerencial-pyside6`.

Fonte recuperada: `alexoaraujo/gerencial`, commit `74e9f1f24ccdbc442fcfee000f6ee5834f8041cb`, arquivo `Gerencial/Gerencial.bas` (4.689.630 bytes; 119.374 linhas). A fonte consultada não contém `.frm`, `.frx`, `.vbp` ou o executável Gerencial.exe. Portanto, não é possível certificar equivalência visual nesta etapa.

Evidências: Registro VB6 `HKCU\\Software\\VB and VBA Program Settings\\LOTO\\Conexao`; defaults `sqlBINGO` e `dbBINGO`; chave CRIPTO default `CCLSW`; campos User, Password, Nm_Server, Nm_Database e StrConexao.

O scaffold será apenas navegação provisória. Não implementar conexão, execução SQL, gravações no Registro ou operações financeiras antes de recuperar os contratos e validar a versão do legado.

## Gate necessário

Obter Gerencial.exe, VBP, FRM/FRX e OCX/TypeLib da mesma versão. Até lá, nenhuma UI será apresentada como cópia do sistema original.