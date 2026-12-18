# Matriz de evidências — AlterarConfig

| Requisito | Evidência legada | Implementação PySide6 | Estado |
|---|---|---|---|
| Perfil LOTO/LOTOMANIA | `optLoto`, `optLotoMania`; handlers 0x0040AB30/0x0040AE30 | Radio buttons com leitura por perfil | Implementado estaticamente |
| Servidor | `txtNm_Server`; GetSetting tem endereço default hardcoded | Campo inicia vazio até autorização para reutilizar o endpoint legado | Compatibilidade deliberadamente limitada |
| Banco | `txtNm_Database`; default `dbBINGO` | Default `dbBINGO` quando chave ausente | Implementado estaticamente |
| Usuário/senha | `txtUsuario`, `txtSenha`; CRIPTO XOR/CCLSW; defaults hardcoded no EXE | Campos mascarados; não copiar conta privilegiada/senha default | Pendente de equivalência dinâmica e aprovação |
| StrConexao | `RecuperaRegistro` 0x00408BA0; literal default recuperado no argumento de GetSetting; quatro marcadores | Usa o literal default quando chave ausente; expande os quatro marcadores; rejeita template customizado inválido | Implementado estaticamente |
| E-mail | `txtEMailFromName`, `txtEMailFromAddress`, `txtEMailRemoteHost` | Campos equivalentes | Implementado |
| Modelos HTM/TXT | `txtHTM`, `txt` | `txtHTM`, `txt` | Implementado |
| Metadados | AppName `META.INI`, seção `LOTO`, quatro chaves | Não alterados por falta dos valores/runtime correspondentes | Não implementado deliberadamente |
| Teste de conexão SQL | Não demonstrado pelo fluxo de persistência analisado | Não executado | Fora do escopo desta etapa |
| Recuperação de defaults | Defaults no fluxo `RecuperaRegistro` | Somente defaults não sensíveis reproduzidos | Parcial |

## Fonte de evidência

- `frmConfigura.frm`: layout, controles e handlers.
- `REA_READBACK_2026-12-18.md`: PE, pseudocódigo e callsites.
- `FRMCONFIGURA_VBGUARD_READBACK_2026-12-18.md`: perfil, chaves, template e CRIPTO.
- `ALTERACONFIG_PERSISTENCIA_REGISTRO_2026-12-18.md`: ordinais GetSetting/SaveSetting e limites de StrConexao.
- `modCRIPTO.bas` / `modPersistencia.bas`: reconstruções derivadas, não fontes originais.
