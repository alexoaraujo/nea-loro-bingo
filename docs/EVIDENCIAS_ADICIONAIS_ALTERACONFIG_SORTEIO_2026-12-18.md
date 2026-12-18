# Adendo de evidências — AlterarConfig e formulários Sorteio

Data: 2026-12-18
Fontes: `alexoaraujo/sorteio`, branch `decompiler`.

## Persistência e CRIPTO do AlterarConfig

A leitura dos artefatos `REA_READBACK_2026-12-18.md` e `FRMCONFIGURA_VBGUARD_READBACK_2026-12-18.md` acrescenta evidências importantes à reconstrução desktop:

1. `rtcGetSetting` (ordinal 689) e `rtcSaveSetting` (ordinal 690) são chamadas do runtime VB6 para persistência no Registro:
   `HKCU\Software\VB and VBA Program Settings\<AppName>\<Section>`.
2. Os perfis `LOTO` e `LOTOMANIA` são AppNames dinâmicos das seções `Conexao` e `EMail`.
3. `META.INI` é outro AppName usado com a seção `LOTO` para os metadados `Cd_Cliente`, `Cliente`, `CopyRight` e `Sistema`. Não se deve confundir isso com leitura de um arquivo físico INI.
4. `CRIPTO` (VA `0x0040A5B0`) usa XOR simétrico com chave default `CCLSW`; o fluxo de gravação transforma `txtUsuario` e `txtSenha` antes de persistir `User` e `Password`. Na recuperação, os valores são transformados novamente antes de preencher os controles.
5. O template literal reconstruído é:
   `driver={SQL SERVER};server=[Nm_Server];UID=[User];PWD=[Password];database=[Nm_Database];`
6. A análise estática não localizou caller direto de `CRIPTO` entre os 24 pseudocódigos exportados. A associação da rotina ao fluxo de senha está documentada no adendo VBGuard/formulário; manter a lacuna de caller explícito no relatório Ghidra, sem declarar rastreamento completo.
7. A implementação desktop deve manter os quatro campos de conexão e a string de conexão sem registrar segredos em logs. A equivalência byte a byte da transformação ainda requer vetores obtidos do executável VB6 no Windows.

## Sorteio — evidência do diálogo frmDtIniSorteio

Fonte: `decompiler/02_CODIGO_RECUPERADO/frmDtIniSorteio.frm`.

- Formulário VB5/VB6 `frmDtIniSorteio`, caption `Início do Próx. Sorteio`.
- ClientWidth 3045 twips; ClientHeight 1455 twips; StartUpPosition centralizado.
- `ControlBox = 0` (sem botão de controle da janela).
- Controle de hora `TDBTime6Ctl.TDBTime`, nome `txtHr_IniSorteio`, posição (1800, 360), tamanho 1095 × 285 twips.
- Controle de data `TDBDate6Ctl.TDBDate`, nome `txtDt_IniSorteio`, posição (120, 360), tamanho 1620 × 285 twips.
- Botões `cmdOk` e `cmdCancelar`, ambos controles `Threed.SSCommand`, posicionados na faixa inferior.
- Painel externo `Threed.SSPanel pnlFundo`, com OLE blob em `frmDtIniSorteio.frx`.

### Consequência para o Qt Designer

O diálogo Qt deve preservar os nomes dos controles e as funções de data/hora, mas não presumir que QDateEdit/QTimeEdit reproduzam exatamente os controles Sheridan/True DB. As propriedades internas e recursos visuais estão no FRX e exigem extração separada.

O handler recuperado `cmdOK_Click` contém tratamento de erro e consulta a um objeto/rotina interna; o fluxo completo ainda não foi reduzido a uma especificação funcional confiável. Não implementar efeitos de negócio por inferência.

## Próxima tarefa de engenharia

- [ ] Atualizar a documentação do AlterarConfig para registrar o template literal e o ciclo XOR de User/Password.
- [ ] Conferir no código Python se a transformação ocorre tanto antes de salvar como depois de ler.
- [ ] Acrescentar vetores de teste derivados de execução controlada no Windows; não criar vetores fictícios e chamá-los de referência.
- [ ] Extrair o FRX de `frmDtIniSorteio` e mapear os OLE blobs dos controles de data/hora e botões.
- [ ] Repetir o procedimento nos FRX da tela principal e demais diálogos.
