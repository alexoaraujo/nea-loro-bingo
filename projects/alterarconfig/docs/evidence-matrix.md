# Matriz de evidências — AlterarConfig

| Requisito | Evidência legada | Implementação PySide6 | Situação |
|---|---|---|---|
| Perfil LOTO/LOTOMANIA | `optLoto`, `optLotoMania` e respectivos eventos | Botões de opção com leitura por perfil | Implementado estaticamente |
| Servidor | `txtNm_Server`; endereço padrão fixo no binário | Campo inicia vazio até autorização | Compatibilidade deliberadamente limitada |
| Banco | `txtNm_Database`; padrão `dbBINGO` | Padrão `dbBINGO` quando chave ausente | Implementado estaticamente |
| Usuário/senha | `txtUsuario`, `txtSenha`; XOR/`CCLSW`; valores fixos no executável | Campos mascarados; não copiar conta/senha padrão | Equivalência dinâmica pendente |
| StrConexao | `RecuperaRegistro`; literal padrão e quatro marcadores | Literal padrão, expansão dos quatro marcadores e rejeição de modelo inválido | Implementado estaticamente |
| E-mail | Controles de nome, endereço e servidor remoto | Campos equivalentes | Implementado |
| Modelos HTM/TXT | `txtHTM`, `txt` | `txtHTM`, `txt` | Implementado |
| Metadados | AppName `META.INI`, seção `LOTO`, quatro chaves | Não alterados | Não implementado deliberadamente |
| Teste de conexão SQL | Não demonstrado pelo fluxo analisado | Não executado | Fora do escopo |
| Recuperação de valores padrão | Valores no fluxo `RecuperaRegistro` | Somente valores não sensíveis reproduzidos | Parcial |

## Fontes de evidência

- `frmConfigura.frm`: formulário, controles e eventos.
- `REA_READBACK_2026-12-18.md`: desmontagem, pseudocódigo e pontos de chamada.
- `FRMCONFIGURA_VBGUARD_READBACK_2026-12-18.md`: perfil, chaves, modelo e CRIPTO.
- `ALTERACONFIG_PERSISTENCIA_REGISTRO_2026-12-18.md`: GetSetting/SaveSetting e limites de StrConexao.
- `modCRIPTO.bas` / `modPersistencia.bas`: reconstruções derivadas, não fontes originais.
