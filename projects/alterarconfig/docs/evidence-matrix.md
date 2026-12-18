# Matriz de evidências — AlterarConfig

| Requisito | Evidência legada | Implementação PySide6 | Estado |
|---|---|---|---|
| Perfil LOTO/LOTOMANIA | `optLoto`, `optLotoMania`; handlers 0x0040AB30/0x0040AE30 | Radio buttons com leitura por perfil | Implementado estaticamente |
| Servidor | `txtNm_Server` | `txtNm_Server` | Implementado |
| Banco | `txtNm_Database` | `txtNm_Database` | Implementado |
| Usuário/senha | `txtUsuario`, `txtSenha`; CRIPTO XOR/CCLSW | Campos mascarados e adaptador CP-1252 reversível | Pendente de equivalência dinâmica |
| StrConexao | `cmdOk_Click` 0x004071F0; quatro marcadores comprovados | Exige template preexistente com os quatro marcadores; sem template, bloqueia gravação | Implementado estaticamente |
| E-mail | `txtEMailFromName`, `txtEMailFromAddress`, `txtEMailRemoteHost` | Campos equivalentes | Implementado |
| Modelos HTM/TXT | `txtHTM`, `txt` | `txtHTM`, `txt` | Implementado |
| Metadados | AppName `META.INI`, seção `LOTO`, quatro chaves | Não alterados por falta dos valores/runtime correspondentes | Não implementado deliberadamente |
| Teste de conexão SQL | Não demonstrado pelo fluxo de persistência analisado | Não executado | Fora do escopo desta etapa |
| Recuperação de defaults | GetSetting usa defaults transformados por CRIPTO | Defaults de instalação não presumidos | Pendente de extração estática/dinâmica |

## Fonte de evidência

- `frmConfigura.frm`: layout, controles e handlers.
- `REA_READBACK_2026-12-18.md`: PE, pseudocódigo e callsites.
- `FRMCONFIGURA_VBGUARD_READBACK_2026-12-18.md`: perfil, chaves, template e CRIPTO.
- `ALTERACONFIG_PERSISTENCIA_REGISTRO_2026-12-18.md`: ordinais GetSetting/SaveSetting e limites de StrConexao.
- `modCRIPTO.bas` / `modPersistencia.bas`: reconstruções derivadas, não fontes originais.
