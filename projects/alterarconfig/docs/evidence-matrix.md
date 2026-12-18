# Matriz de evidências — AlterarConfig

| Requisito | Evidência legada | Implementação PySide6 | Estado |
|---|---|---|---|
| Perfil LOTO/LOTOMANIA | `optLoto`, `optLotoMania`; handlers 0x0040AB30/0x0040AE30 | Radio buttons com leitura por perfil | Implementado estaticamente |
| Servidor | `txtNm_Server` | `txtNm_Server` | Implementado |
| Banco | `txtNm_Database` | `txtNm_Database` | Implementado |
| Usuário/senha | `txtUsuario`, `txtSenha` | Campos mascarados e CRIPTO candidato | Pendente de equivalência dinâmica |
| StrConexao | cmdOk_Click 0x004071F0; template com quatro tokens | Exige template preexistente com quatro marcadores; sem template, bloqueia gravação | Implementado estaticamente |
| E-mail | `txtEMailFromName`, `txtEMailFromAddress`, `txtEMailRemoteHost` | Campos equivalentes | Implementado |
| Modelos HTM/TXT | `txtHTM`, `txt` | `txtHTM`, `txtTXT` | Implementado |
| Metadados | `META.INI/LOTO`, quatro chaves | Não alterados por falta dos valores/runtime correspondentes | Não implementado deliberadamente |
| Teste de conexão SQL | Não demonstrado pelo fluxo de persistência analisado | Não executado | Fora do escopo desta etapa |

## Fonte de evidência

- `frmConfigura.frm`: layout, controles e handlers.
- `REA_READBACK_2026-12-18.md`: PE, pseudocódigo e callsites.
- `FRMCONFIGURA_VBGUARD_READBACK_2026-12-18.md`: perfil, chaves, template e CRIPTO.
- `modCRIPTO.bas` / `modPersistencia.bas`: reconstruções derivadas, não fontes originais.
