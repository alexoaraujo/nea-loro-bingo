# Gerencial — inventário de evidências

## Fontes disponíveis

- Repositório legado: `alexoaraujo/loto`, branch `loto`.
- Binário: `Gerencial/Gerencial.exe` (4.120.576 bytes).
- Decompilação: `Gerencial/Gerencial.bas` (4.689.630 bytes).
- Dependências registradas na pasta: ActiveX Sheridan, DataWidgets, TrueDBGrid, TeeChart, ActiveReports, RichText e bibliotecas VB6.
- Readback complementar: `alexoaraujo/sorteio`, branch `decompiler`, `decompiler/17_BASE_CONHECIMENTO/GERENCIAL_CONNECTION_READBACK_2026-12-18.md`.

## Resultado da varredura

O arquivo `Gerencial.bas` do VB Decompiler contém 96 blocos `Object:`, entre formulários, módulos e relatórios. Exemplos identificados:

- Principal: `mdiLOTOGer`.
- Cadastros: `frmCadastro`, `frmCadFic`, `frmCadOcor`, `frmCadConta`, `frmCadTransFinan`, `frmCadFranquia`, `frmAtuCadFranquia`, `frmCadPremiacao`.
- Financeiro: `frmCaixa`, `frmTransFinan`, `frmBaixaTransFinan`, `frmGeraTransfFinan`, `frmPremiacoes`, `frmTransFinanPremio`, `frmEstornoTrans`.
- Programação e operação: `frmProgramacao`, `frmLiberaProgramacao`, `frmEstornaProgramacao`, `frmCancelaRodada`.
- Consultas e relatórios: `frmRelatorios`, `frmViewer`, `rptMovCaixa`, `rptResumoDiario`, `rptResumoRodada`, `rptPremiacoes`, `rptAcompanhaFinan`.
- Outros: `frmSenhaMes`, `frmMudaSenha`, `frmEnviarEmail`, `frmVBGuard`.

## Limite importante

A árvore atual não fornece arquivos individuais `.frm/.frx` do Gerencial. O `Gerencial.bas` contém pseudocódigo de eventos e strings do ListBar. A UI `mdiLOTOGer` já exibe os grupos/itens identificados nas rotinas `lstbar_GroupClick` e `lstbar_ListItemClick` (CADASTROS, FINAN, PROGRAMACAO, RELATORIOS, TOPBOLA, CONSULTAS, EMAIL e UTILIDADES), além dos comandos de toolbar identificados (`cmdRefresh`, `cmdSenha`, `cmdSOBRESIS`, `cmdImprimir`, `cmdSair`). A geometria original e a aparência dos controles ainda não foram recuperadas; a navegação e os comandos não implementados permanecem desabilitados.

## Próxima engenharia reversa

1. Extrair do Gerencial.exe os recursos de formulário e o mapa de objetos.
2. Correlacionar os 96 objetos com nomes de formulários e handlers.
3. Recuperar menus, captions, controles, dimensões, propriedades e imagens.
4. Priorizar o MDI principal e os módulos de cadastros/financeiro com evidência de uso.
5. Converter cada formulário para .ui e ligar os eventos após identificar contratos COM/ADO/SQL.
6. Manter ações financeiras e operações de banco desabilitadas até testes em ambiente descartável.
