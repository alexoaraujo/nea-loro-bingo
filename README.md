# NEA Loro Bingo — aplicativos para computador

Três aplicativos independentes em Python + PySide6, com interfaces editáveis pelo Qt Designer.

## Ordem e situação do desenvolvimento

1. **AlterarConfig** — primeira reconstrução visual e funcional do formulário VB6 `frmConfigura`. Implementa perfis LOTO/LOTOMANIA, parâmetros de conexão/e-mail, persistência compatível com o Registro VB6, transformação XOR candidata e expansão da cadeia de conexão. Os testes de integração contínua registrados foram aprovados; equivalência dinâmica no Windows ainda pendente.
2. **Sorteio** — primeira reconstrução visual de `frmSorteioRandomico` e do diálogo `frmDtIniSorteio`. Telas e indicadores recuperados foram mapeados para Qt; áreas ActiveX são substitutos provisórios. Operações permanecem desabilitadas. A verificação de interface foi aprovada após correção do XML do Qt Designer.
3. **Gerencial** — projeto independente e estrutura MDI `mdiLOTOGer`. O inventário inicial identificou 96 objetos em `Gerencial.bas`; arquivos de formulário `.frm/.frx` não estão disponíveis na árvore examinada, portanto menus e formulários operacionais aguardam recuperação.

## Estrutura

- `projects/alterarconfig/`: pacote, interface, persistência, testes e documentação próprios.
- `projects/sorteio/`: pacote, interface, testes, inventário de formulários e documentação próprios.
- `projects/gerencial/`: pacote, interface principal, inventário e documentação próprios.
- Cada projeto possui seu próprio `pyproject.toml`, dependências e testes.
- Fluxos separados: `alteraconfig-tests.yml`, `sorteio-tests.yml`, `gerencial-tests.yml` e `desktop-windows-smoke.yml`.

## Instalação no Windows

Entre na pasta do aplicativo desejado e execute:

```powershell
py -3.11 -m venv .venv
.\.venv\Scripts\Activate.ps1
python -m pip install --upgrade pip
pip install -e ".[dev]"
pytest -q
```

Inicializadores:
- AlterarConfig: `python -m alterarconfig`
- Sorteio: `python -m sorteio_desktop`
- Gerencial: `python -m gerencial_desktop`

Os arquivos `.ui` em `src/*/ui/` podem ser abertos e editados no Qt Designer.

## Referências

- Legado: https://github.com/alexoaraujo/sorteio/tree/decompiler
- Origem adicional do Gerencial: https://github.com/alexoaraujo/loto/tree/loto/Gerencial
- Este repositório: https://github.com/alexoaraujo/nea-loro-bingo

## Documentação oficial em português do Brasil\n\nA regra de idioma e o índice dos documentos da plataforma on-line estão em [docs/online/INDICE-DOCUMENTACAO-PT-BR.md](docs/online/INDICE-DOCUMENTACAO-PT-BR.md). Toda documentação nova, interface, mensagem e manual deve seguir pt-BR.\n\n## Plataforma on-line

- Servidor de domínio .NET 10: [apps/servidor](apps/servidor/README.md).
- Pendências técnicas e políticas provisórias: [documento de pendências](docs/online/PENDENCIAS-TECNICAS-E-POLITICAS-PROVISORIAS.md).
- A implementação mais avançada do servidor .NET 10, persistência PostgreSQL, API REST, SignalR e auditorias está na branch `platform/online-foundation`. A branch `development` possui histórico divergente e não deve ser considerada equivalente; consulte `apps/servidor/README.md` e o relatório de divergência antes de integrar.
- O workflow `.github/workflows/servidor-dotnet.yml` executou com sucesso na branch `development`: execução 50573018781 (run 338), com 33 testes PostgreSQL + 25 de domínio + 7 HTTP = 65/65 aprovados. Esse resultado valida somente o código efetivamente presente no commit `cd26c959ce67eed794a36326d1e961192466b182` da branch `development`.

## Fidelidade e segurança

- Executáveis, DLLs e OCXs originais são preservados.
- Nenhuma operação de sorteio, movimentação financeira ou conexão de produção é executada pelas interfaces ainda não certificadas.
- Não versionar credenciais nem cadeias de conexão com senha.
- Nomes de objetos e pseudocódigo não substituem formulários originais nem provam equivalência.
- A ramificação `main` permanece preservada; o desenvolvimento dos aplicativos ocorre em ramificações independentes.
