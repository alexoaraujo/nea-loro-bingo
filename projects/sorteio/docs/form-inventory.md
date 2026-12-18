# Inventário de formulários — Sorteio

## Fontes legadas

- `decompiler/02_CODIGO_RECUPERADO/frmSorteioRandomico.frm`
- `decompiler/02_CODIGO_RECUPERADO/frmDtIniSorteio.frm`
- `decompiler/09_SORTEIO/FLUXO_X86_SORTearTodasBolas_SP_SORTEIO.md`

## frmSorteioRandomico

Dimensão original declarada: 8265 x 5775 twips. O formulário usa `Threed.SSPanel`, `Threed.SSCommand`, `Threed.SSCheck`, `Cartela15.ctrlCartela15`, `Painel.ctrlPainel` e `SSDataWidgets_B_OLEDB.SSOleDBCombo`.

| Controle original | Função visual identificada | Representação Qt |
|---|---|---|
| `lblTipoRodada` | Modalidade | QLabel |
| `lblRodada` | Identificação da rodada | QLabel |
| `txtDt_Atual` | Hora atual | QLineEdit somente leitura |
| `lblProxSorteio` | Próximo sorteio | QLabel |
| `lblOrdemBola` | Ordem/posição da bola | QLabel |
| `imgBolaSorteada` | Imagem da bola atual | Placeholder visual; imagem original FRX pendente |
| `lblBolasRecentes` (4 instâncias) | Quatro bolas recentes | Quatro QLabel distintos |
| `lblStatus` | Estado “Jogando para” | QLabel |
| `lblVl_Cartela`, `lblVl_Linha`, `lblVl_Bingo`, `lblVl_Acumulado`, `lblVl_SuperBingo` | Valores monetários | QLabel |
| `lblQt_BolaMaxima` | Limite máximo de bola | QLabel |
| `lblQtCartelas`, `lblCartelaIni`, `lblCartelaFim`, `lblQtJogador` | Totais e faixa de cartelas | QLabel |
| `Bilhete` / `ctrlCartela15` | Cartela ActiveX | QFrame placeholder |
| `Painel` / `ctrlPainel` | Painel ActiveX | QFrame placeholder |
| `cboProgramacao` | Seleção de programação | QComboBox |
| `cmdPlay`, `cmdPause`, `cmdCancelar` | Operações de sorteio | QPushButton desabilitado |
| `cmdVerVenda`, `cmdConfRodada` | Vendas/configuração | QPushButton desabilitado |
| `cmdProgramacao`, `cmdProgramaDia`, `cmdDt` | Programação/data | QPushButton desabilitado |
| `chkEnviarEmail` | Opção de envio | QCheckBox desabilitado |

## frmDtIniSorteio

O formulário original contém:

- `txtDt_IniSorteio`: controle ActiveX TDBDate6Ctl.TDBDate.
- `txtHr_IniSorteio`: controle ActiveX TDBTime6Ctl.TDBTime.
- `cmdOk` e `cmdCancelar`: controles Sheridan SSCommand.
- Flag pública `Fl_Cancelar`.

A primeira UI Qt substitui os controles de data/hora por QDateEdit e QTimeEdit. A regra de validação/commit e o significado exato de Fl_Cancelar ainda exigem revisão do evento original.

## Eventos encontrados em frmSorteioRandomico

A listagem recuperada contém 49 procedimentos/eventos, entre eles:

- `Form_Load`, `Form_Unload`;
- `tmrHora_Timer`, `tmrRelogio_Timer`, `tmrSorteio_Timer`, `tmrIniSorteio_Timer`;
- `cmdPlay`, `cmdPause`, `cmdCancelar`, `cmdVerVenda`, `cmdConfRodada`;
- `cmdProgramacao`, `cmdProgramaDia`, `cmdDt`;
- `cboProgramacao`;
- rotinas internas `Proc_15_18` a `Proc_15_48`.

A existência do procedimento não certifica, por si só, sua semântica integral. Cada evento precisa ser relacionado ao pseudocódigo, chamadas COM/ADO e estado do formulário.

## Limites desta etapa

- Nenhum ActiveX original foi executado.
- Os arquivos FRX e as imagens/ícones originais ainda não foram reconstruídos.
- Nenhum timer inicia automaticamente.
- Nenhum botão de operação foi ligado a SQL ou a uma rotina de sorteio.
- O fluxo estático Fisher–Yates 1..90 e a chamada ADO `sp_SORTEIO` são evidências do executável, mas não são executados por esta interface.


## Formulários adicionais convertidos para Qt Designer

### frmConfigGeralRodada

Arquivo Qt: `src/sorteio_desktop/ui/config_round_dialog.ui`.

Campos identificados no formulário original:
- valores de cartela, série, linha, bingo, acumulado e super bingo;
- quantidade para bola máxima;
- tipo da série e tipo da rodada;
- quantidade de cartelas por jogador;
- habilitação de pré-venda;
- data e horário do próximo turno;
- comandos Atualizar e Fechar.

Os controles TDBNumber foram substituídos por QDoubleSpinBox/QSpinBox; os combos por QComboBox; data/hora por QDateEdit/QTimeEdit. Combos e comandos permanecem bloqueados até que as fontes de dados e eventos sejam confirmados.

### frmProgramacao

Arquivo Qt: `src/sorteio_desktop/ui/programming_dialog.ui`.

Campos identificados:
- período de consulta: `txtDataInicio`, `txtDataFim`;
- parâmetros financeiros e modalidade;
- data/hora inicial e final;
- intervalo em minutos;
- grid TrueOleDBGrid;
- comandos Visualizar, Processar, Atualizar, Fechar, Apagar e Checar inconsistências;
- indicadores de rodadas e inconsistências.

O controle TDBGrid foi substituído por QTableWidget sem presumir colunas. Todos os comandos que podem consultar, gravar ou apagar programação permanecem desabilitados até recuperar o contrato SQL e os eventos completos.
