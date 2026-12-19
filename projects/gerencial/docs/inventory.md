# Gerencial — inventário de evidências

## Fontes disponíveis

- Repositório legado: `alexoaraujo/loto`, ramificação `loto`.
- Binário: `Gerencial/Gerencial.exe` (4.120.576 bytes).
- Decompilação: `Gerencial/Gerencial.bas` (4.689.630 bytes).
- Dependências registradas: ActiveX Sheridan, DataWidgets, TrueDBGrid, TeeChart, ActiveReports, RichText e bibliotecas VB6.
- Leitura complementar: `alexoaraujo/sorteio`, ramificação `decompiler`, documentação de conexão do Gerencial.

## Resultado da varredura

O arquivo `Gerencial.bas` do VB Decompiler contém 96 blocos `Object:`, entre formulários, módulos e relatórios.

Exemplos identificados:
- Principal: `mdiLOTOGer`.
- Cadastros: `frmCadastro`, `frmCadFic`, `frmCadOcor`, `frmCadConta`, `frmCadTransFinan`, `frmCadFranquia`, `frmAtuCadFranquia`, `frmCadPremiacao`.
- Financeiro: `frmCaixa`, `frmTransFinan`, `frmBaixaTransFinan`, `frmGeraTransfFinan`, `frmPremiacoes`, `frmTransFinanPremio`, `frmEstornoTrans`.
- Programação/operação: `frmProgramacao`, `frmLiberaProgramacao`, `frmEstornaProgramacao`, `frmCancelaRodada`.
- Consultas/relatórios: `frmRelatorios`, `frmViewer`, `rptMovCaixa`, `rptResumoDiario`, `rptResumoRodada`, `rptPremiacoes`, `rptAcompanhaFinan`.
- Outros: `frmSenhaMes`, `frmMudaSenha`, `frmEnviarEmail`, `frmVBGuard`.

## Limite importante

A árvore atual não fornece arquivos individuais `.frm/.frx` do Gerencial. O `Gerencial.bas` contém pseudocódigo de eventos e textos do ListBar.

A interface `mdiLOTOGer` exibe grupos/itens identificados em `lstbar_GroupClick` e `lstbar_ListItemClick`: CADASTROS, FINAN, PROGRAMACAO, RELATORIOS, TOPBOLA, CONSULTAS, EMAIL e UTILIDADES. Também foram identificados comandos de barra de ferramentas: `cmdRefresh`, `cmdSenha`, `cmdSOBRESIS`, `cmdImprimir`, `cmdSair`.

A geometria original e a aparência dos controles ainda não foram recuperadas. Navegação e comandos não implementados permanecem desabilitados.

## Próxima engenharia reversa

1. Extrair recursos de formulário e mapa de objetos do Gerencial.exe.
2. Correlacionar os 96 objetos com formulários e manipuladores de eventos.
3. Recuperar menus, textos, controles, dimensões, propriedades e imagens.
4. Priorizar janela MDI e módulos com evidência de uso.
5. Converter cada formulário para `.ui` e ligar eventos após identificar contratos COM/ADO/SQL.
6. Manter ações financeiras e operações de banco desabilitadas até testes em ambiente descartável.
