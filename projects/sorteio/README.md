# Sorteio — projeto desktop independente

Projeto reservado para reconstrução da interface do `Sorteio.exe` com Python + PySide6 + Qt Designer.

## Fontes de referência já localizadas

- `decompiler/02_CODIGO_RECUPERADO/frmSorteioRandomico.frm`
- `decompiler/02_CODIGO_RECUPERADO/frmDtIniSorteio.frm`
- `decompiler/15_SORTEIO_EXE/02_CODIGO/` (módulos recuperados)
- `decompiler/09_SORTEIO/FLUXO_X86_SORTearTodasBolas_SP_SORTEIO.md`

A interface funcional ainda não foi gerada: primeiro será necessário extrair inventário de controles, propriedades, imagens FRX, eventos e dependências COM/ActiveX. Não serão inventados campos ou operações.

## Independência

Este projeto terá ambiente, dependências, pacote Python, arquivos `.ui` e testes próprios. Não depende da aplicação AlterarConfig.
