# Sorteio — Python + PySide6 + Qt Designer

Primeira reconstrução visual do formulário VB6 `frmSorteioRandomico` e dos diálogos `frmDtIniSorteio`, `frmConfigGeralRodada` e `frmProgramacao`.

## Fontes consultadas

Repositório `alexoaraujo/sorteio`, branch `decompiler`:

- `decompiler/02_CODIGO_RECUPERADO/frmSorteioRandomico.frm`
- `decompiler/02_CODIGO_RECUPERADO/frmDtIniSorteio.frm`
- `decompiler/09_SORTEIO/FLUXO_X86_SORTearTodasBolas_SP_SORTEIO.md`

## Primeira tela

A estrutura visual foi mapeada a partir do formulário recuperado:

- modalidade e identificação da rodada;
- horário atual e previsão do próximo sorteio;
- ordem da bola, imagem da bola atual e quatro posições de bolas recentes;
- status de atendimento;
- painéis de valor de cartela, quina, loto, acumulado, super loto e bola máxima;
- quantidade de bilhetes, faixa inicial/final e jogadores;
- áreas reservadas para cartela e painel de bolas;
- controles de programação, iniciar, pausar, cancelar, vendas e configuração.

Os diálogos de início do próximo sorteio, configuração padrão da rodada e programação diária também foram convertidos para Qt Designer. Os grids TrueDBGrid foram representados por QTableWidget sem inventar colunas.

## ActiveX e operações

Os componentes ActiveX `Cartela15.ctrlCartela15` e `Painel.ctrlPainel` foram substituídos por áreas placeholder Qt. A aparência interna e a interação original ainda precisam ser reconstruídas com base nos OCX/FRX.

Todos os comandos de operação permanecem desabilitados. Esta versão não gera sorteios, não grava rodadas, não chama procedures SQL e não abre conexões. A sequência Fisher–Yates 1..90 e o contrato ADO `sp_SORTEIO` foram identificados na análise estática, mas não são executados por esta interface.

## Instalação

```powershell
py -3.11 -m venv .venv
.\.venv\Scripts\Activate.ps1
python -m pip install --upgrade pip
pip install -e ".[dev]"
python -m sorteio_desktop
```

Abra os arquivos `.ui` em `src/sorteio_desktop/ui/` no Qt Designer.

## Testes

```powershell
pytest -q
```

Os testes verificam XML Qt Designer, carregamento via QUiLoader, presença dos controles recuperados e bloqueio das operações ainda não reconstruídas.


## Modelo isolado de ciclo de vida (novo)

`src/sorteio_desktop/lifecycle.py` contém uma máquina de estados determinística para testar a orquestração da interface: DRAFT → READY → RUNNING ↔ PAUSED, com saídas CANCELLED ou FINISHED. Ela rejeita transições inválidas e mantém um histórico imutável de eventos.

**Importante:** essa máquina é uma política explícita da nova aplicação para testes e não uma tradução certificada do fluxo VB6. Não contém algoritmo aleatório, timer, persistência, COM, ADO ou SQL. Os botões da tela continuam desabilitados até a reconstrução dos eventos originais.
