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
- O servidor .NET 10, a persistência PostgreSQL, a API REST e o transporte SignalR estão implementados na linha de desenvolvimento; consulte `apps/servidor/README.md` para escopo e limitações verificadas.
- O workflow `.github/workflows/servidor-dotnet.yml` executou com sucesso na branch `development` após a correção do gatilho. Execução 50573018781 (run 338): 33 testes PostgreSQL + 25 de domínio + 7 HTTP = 65/65 aprovados; compilações sem erros. O relatório TRX foi publicado no artefato `testes-servidor-dotnet` (ID 17344256833).

## Fidelidade e segurança

- Executáveis, DLLs e OCXs originais são preservados.
- Nenhuma operação de sorteio, movimentação financeira ou conexão de produção é executada pelas interfaces ainda não certificadas.
- Não versionar credenciais nem cadeias de conexão com senha.
- Nomes de objetos e pseudocódigo não substituem formulários originais nem provam equivalência.
- A ramificação `main` permanece preservada; o desenvolvimento dos aplicativos ocorre em ramificações independentes.
