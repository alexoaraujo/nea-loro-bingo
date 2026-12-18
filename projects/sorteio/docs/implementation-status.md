# Sorteio desktop — registro de continuidade

Data de retomada: 2026-12-18.

## Estado recuperado

- Repositório legado: `alexoaraujo/sorteio`.
- Branch de referência: `decompiler`.
- HEAD consultado: `7252ab0128945a79fd442c832f88d1760a50ff62`.
- Commit mais recente consultado: documentação `AUD-23`, sincronização de bitmap paralelo.
- Branch de implementação: `desktop/sorteio-pyside6` no repositório `alexoaraujo/nea-loro-bingo`.

## Evidências de origem revisadas

1. `frmSorteioRandomico.frm`: formulário principal, com painel de bolas, bola atual, quatro posições de bolas recentes, relógios, programação e comandos de operação.
2. `frmProgramacao.frm`: parâmetros financeiros, tipo de rodada/série, datas/horas e grid.
3. `REFERENCIAS/15_SORTEIO_EXE/README.md`: inventário dos 142 procedimentos exportados, contratos ADO, referências PE e limitações da engenharia reversa.

O README de origem declara explicitamente que não houve execução do binário, conexão SQL nem compilação VB6. A cobertura do inventário e a leitura de bytes não equivalem a tradução completa dos corpos.

## Implementação desktop já presente na branch

- Tela principal em `src/sorteio_desktop/ui/main_window.ui`.
- Diálogos `start_schedule_dialog.ui`, `config_round_dialog.ui` e `programming_dialog.ui`.
- Inicializador `src/sorteio_desktop/main.py`.
- Testes de estrutura XML, carregamento QUiLoader, presença de controles e bloqueio de operações não validadas.
- Os ActiveX `ctrlCartela15` e `ctrlPainel` são placeholders Qt.
- Comandos de sorteio, programação, vendas, cancelamento e persistência continuam desabilitados.

## Ajuste realizado nesta retomada

O workflow `.github/workflows/sorteio-tests.yml` agora inclui a branch dedicada `desktop/sorteio-pyside6` no gatilho de push, além da branch anterior.

## Limites e próximos passos

- Não declarar equivalência funcional do Sorteio.exe.
- Não executar procedimentos SQL, nem conectar a bancos reais.
- Recuperar eventos e contratos do formulário, timers, estado de rodada e consumo de sequência.
- Distinguir chamadas COM confirmadas de slots ainda candidatos.
- Criar testes sintéticos para transições de estado e regras matemáticas apenas após comprovação das fórmulas.
- Validar a aparência e os controles ActiveX substitutos em Windows isolado.

Nenhum binário legado foi modificado ou executado nesta etapa.
