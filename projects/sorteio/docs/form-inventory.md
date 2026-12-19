# Inventário de formulários — Sorteio

## Fontes legadas

- `decompiler/02_CODIGO_RECUPERADO/frmSorteioRandomico.frm`
- `decompiler/02_CODIGO_RECUPERADO/frmDtIniSorteio.frm`
- `decompiler/09_SORTEIO/FLUXO_X86_SORTearTodasBolas_SP_SORTEIO.md`

## frmSorteioRandomico

Dimensão original declarada: 8265 × 5775 twips. O formulário utiliza `Threed.SSPanel`, `Threed.SSCommand`, `Threed.SSCheck`, `Cartela15.ctrlCartela15`, `Painel.ctrlPainel` e `SSDataWidgets_B_OLEDB.SSOleDBCombo`.

| Controle original | Função visual identificada | Representação Qt |
|---|---|---|
| `lblTipoRodada` | Modalidade | QLabel |
| `lblRodada` | Identificação da rodada | QLabel |
| `txtDt_Atual` | Hora atual | QLineEdit somente leitura |
| `lblProxSorteio` | Próximo sorteio | QLabel |
| `lblOrdemBola` | Ordem/posição da bola | QLabel |
| `imgBolaSorteada` | Imagem da bola atual | Área provisória; imagem FRX pendente |
| `lblBolasRecentes` (4 instâncias) | Quatro bolas recentes | Quatro QLabel |
| `lblStatus` | Estado “Jogando para” | QLabel |
| `lblVl_Cartela`, `lblVl_Linha`, `lblVl_Bingo`, `lblVl_Acumulado`, `lblVl_SuperBingo` | Valores monetários | QLabel |
| `lblQt_BolaMaxima` | Limite máximo de bola | QLabel |
| `lblQtCartelas`, `lblCartelaIni`, `lblCartelaFim`, `lblQtJogador` | Totais e faixa de cartelas | QLabel |
| `Bilhete` / `ctrlCartela15` | Cartela ActiveX | QFrame provisório |
| `Painel` / `ctrlPainel` | Painel ActiveX | QFrame provisório |
| `cboProgramacao` | Seleção de programação | QComboBox |
| `cmdPlay`, `cmdPause`, `cmdCancelar` | Operações de sorteio | QPushButton desabilitado |
| `cmdVerVenda`, `cmdConfRodada` | Vendas/configuração | QPushButton desabilitado |
| `cmdProgramacao`, `cmdProgramaDia`, `cmdDt` | Programação/data | QPushButton desabilitado |
| `chkEnviarEmail` | Opção de envio | QCheckBox desabilitado |

## frmDtIniSorteio

Controles originais:
- `txtDt_IniSorteio`: ActiveX TDBDate6Ctl.TDBDate.
- `txtHr_IniSorteio`: ActiveX TDBTime6Ctl.TDBTime.
- `cmdOk` e `cmdCancelar`: Sheridan SSCommand.
- Indicador público `Fl_Cancelar`.

A primeira interface Qt substitui data/hora por QDateEdit e QTimeEdit. Regra de validação/confirmação e significado exato de Fl_Cancelar ainda exigem revisão do evento original.

## Eventos encontrados em frmSorteioRandomico

A listagem recuperada contém 49 procedimentos/eventos, entre eles:
- `Form_Load`, `Form_Unload`;
- `tmrHora_Timer`, `tmrRelogio_Timer`, `tmrSorteio_Timer`, `tmrIniSorteio_Timer`;
- comandos de iniciar, pausar, cancelar, vendas e configuração;
- seleção de programação;
- rotinas internas `Proc_15_18` a `Proc_15_48`.

A existência do procedimento não certifica sua semântica integral. Cada evento precisa ser relacionado ao pseudocódigo, chamadas COM/ADO e estado do formulário.

## Limites desta etapa

- Nenhum ActiveX original foi executado.
- Arquivos FRX e imagens/ícones originais ainda não foram reconstruídos.
- Nenhum temporizador inicia automaticamente.
- Nenhum botão operacional foi ligado a SQL ou rotina de sorteio.
- A sequência Fisher–Yates e chamada `sp_SORTEIO` são evidências estáticas, não operações executadas pela interface.

## Formulários adicionais convertidos

### frmConfigGeralRodada

Arquivo Qt: `src/sorteio_desktop/ui/config_round_dialog.ui`.

Campos identificados: valores de cartela, série, linha, bingo, acumulado e super bingo; quantidade para bola máxima; tipo de série/rodada; cartelas por jogador; pré-venda; data/hora do próximo turno; comandos Atualizar e Fechar.

Controles numéricos foram substituídos por QDoubleSpinBox/QSpinBox, listas por QComboBox e data/hora por QDateEdit/QTimeEdit. Listas e comandos permanecem bloqueados até confirmar fontes e eventos.

### frmProgramacao

Arquivo Qt: `src/sorteio_desktop/ui/programming_dialog.ui`.

Campos identificados: período de consulta, parâmetros financeiros e modalidade, data/hora inicial/final, intervalo em minutos, grade TrueOleDBGrid, comandos Visualizar, Processar, Atualizar, Fechar, Apagar e Checar inconsistências, indicadores de rodadas e inconsistências.

A grade foi substituída por QTableWidget sem presumir colunas. Comandos que consultam, gravam ou apagam programação permanecem desabilitados até recuperar contratos SQL e eventos completos.
