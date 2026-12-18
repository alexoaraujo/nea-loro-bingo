# Gerencial — projeto desktop independente

Projeto reservado para reconstrução da interface do `Gerencial.exe` com Python + PySide6 + Qt Designer.

## Evidências iniciais

- O repositório de referência contém a leitura estática `decompiler/17_BASE_CONHECIMENTO/GERENCIAL_CONNECTION_READBACK_2026-12-18.md`.
- A rotina de configuração documenta GetSetting/SaveSetting, perfil com fallback LOTO, seção Conexao e defaults sqlBINGO/dbBINGO.
- A análise de conexão não identifica ainda o objeto COM/provider efetivamente consumidor da string.

A interface funcional ainda não foi gerada: é necessário obter o inventário dos formulários, menus, controles, eventos, relatórios e consultas de Gerencial. Nenhuma tela ou operação será presumida a partir dos nomes de tabelas.

## Independência

Este projeto terá ambiente, dependências, pacote Python, arquivos `.ui` e testes próprios. Não depende de AlterarConfig nem de Sorteio.
