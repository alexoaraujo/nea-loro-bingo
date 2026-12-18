# Sorteio — Python + PySide6 + Qt Designer

Primeira reconstrução visual do formulário VB6 `frmSorteioRandomico`.

## Fontes consultadas

Repositório `alexoaraujo/sorteio`, branch `decompiler`:

- `decompiler/02_CODIGO_RECUPERADO/frmSorteioRandomico.frm`
- `decompiler/02_CODIGO_RECUPERADO/frmDtIniSorteio.frm`
- `decompiler/09_SORTEIO/FLUXO_X86_SORTearTodasBolas_SP_SORTEIO.md`

## O que a primeira tela representa

A estrutura visual foi mapeada a partir do formulário recuperado:

- modalidade e identificação da rodada;
- horário atual e previsão do próximo sorteio;
- ordem da bola, bola atual e quatro posições de bolas recentes;
- status de atendimento;
- painéis de valor de cartela, quina, loto, acumulado, super loto e bola máxima;
- quantidade de bilhetes, faixa inicial/final e jogadores;
- área reservada para cartela e painel de bolas;
- controles de programação, iniciar, pausar, cancelar, vendas e configuração.

Os componentes ActiveX `Cartela15.ctrlCartela15` e `Painel.ctrlPainel` foram substituídos por áreas de placeholder Qt. A aparência interna e a interação original desses controles ainda precisam ser reconstruídas com base nos OCX/FRX.

## Segurança e fidelidade

Todos os botões de operação e controles que dependem de contratos ainda não reconstruídos permanecem desabilitados. Esta tela não gera sorteios, não grava rodadas, não chama procedures SQL e não abre conexões. A sequência Fisher–Yates 1..90 e o contrato ADO `sp_SORTEIO` foram identificados na análise estática, mas a interface ainda não os executa.

## Instalação

```powershell
py -3.11 -m venv .venv
.\.venv\Scripts\Activate.ps1
python -m pip install --upgrade pip
pip install -e ".[dev]"
python -m sorteio_desktop
```

Abra `src/sorteio_desktop/ui/main_window.ui` no Qt Designer para editar o formulário.

## Testes

```powershell
pytest -q
```

O teste verifica XML Qt Designer, carregamento pelo QUiLoader e presença dos controles recuperados.
