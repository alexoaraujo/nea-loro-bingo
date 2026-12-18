# Continuação técnica — NEA Loto Bingo

Data de retomada: 2026-12-18

Branch de trabalho: `desktop/alterarconfig-pyside6`
Repositório: `alexoaraujo/nea-loro-bingo`
Referência de engenharia reversa: `alexoaraujo/sorteio`, branch `decompiler`

## Regras de preservação

- Não alterar `main` nesta fase.
- Não modificar, substituir ou remover binários originais.
- Não habilitar conexão com banco de produção, sorteios, movimentações financeiras ou procedures sem contrato reconstruído e testes isolados.
- Não tratar pseudocódigo, nomes de controles ou placeholders como prova de equivalência.
- Não versionar credenciais, senhas ou strings de conexão com segredo.

## 1. AlterarConfig — concluir antes de avançar

### Evidências existentes
- Formulário Qt Designer: `projects/alterarconfig/src/alterarconfig/ui/main_window.ui`.
- Persistência compatível com as chaves VB6 documentada em `projects/alterarconfig/README.md`.
- XOR cíclico com chave candidata `CCLSW`; CP-1252 é hipótese de ambiente, não resultado certificado.
- O salvamento exige template `StrConexao` preexistente com os marcadores `[Nm_Server]`, `[Nm_Database]`, `[User]`, `[Password]`.

### Pendências obrigatórias
- [ ] Recuperar o código-fonte completo de `CRIPTO` e suas chamadas no VB6.
- [ ] Confirmar codificação ANSI efetiva, conversão de bytes e tratamento de caracteres acentuados.
- [ ] Criar vetores de teste obtidos do executável original e comparar byte a byte.
- [ ] Confirmar a ordem e os nomes exatos de leitura/gravação no Registro.
- [ ] Confirmar a expansão real de `StrConexao`, inclusive espaços, delimitadores e valores vazios.
- [ ] Executar comparação dinâmica em Windows isolado com cópia do executável original.
- [ ] Registrar resultado PASS/BLOCKED por cenário, sem expor senhas.

Critério de conclusão: equivalência observável de leitura, edição, gravação e reabertura dos valores, além de vetores CRIPTO compatíveis. Até lá, manter a conexão SQL desativada.

## 2. Sorteio — recuperação visual e contratos

### Evidências existentes
- Tela principal Qt Designer: `projects/sorteio/src/sorteio_desktop/ui/main_window.ui`.
- Diálogos citados: `frmDtIniSorteio`, `frmConfigGeralRodada` e `frmProgramacao`.
- Os controles ActiveX `ctrlCartela15` e `ctrlPainel` estão representados apenas por placeholders.
- Os comandos operacionais permanecem desabilitados.

### Próximas tarefas
- [ ] Inventariar os arquivos `.frm`, `.frx`, `.ocx`, `.tlb` e dependências associados à tela principal.
- [ ] Extrair recursos gráficos e propriedades persistidas dos FRX; documentar offsets e tipos antes de interpretar.
- [ ] Recuperar os contratos de propriedades, métodos e eventos de `ctrlCartela15.ocx` e `ctrlPainel.ocx`.
- [ ] Criar widgets Qt substitutos, mantendo nomes de controles e rastreabilidade para os componentes originais.
- [ ] Comparar geometria, fontes, cores, estados, imagens e navegação com evidências do legado.
- [ ] Reconstruir eventos de programação, início, pausa, cancelamento e vendas sem executar efeitos reais.
- [ ] Mapear chamadas ADO/SQL, parâmetros, transações e efeitos em tabelas.
- [ ] Testar regras e concorrência com dados sintéticos em banco isolado.

Critério de conclusão: cada controle e evento deve ter fonte rastreável, comportamento especificado e teste. Nenhum sorteio real deve ser iniciado nesta etapa.

## 3. Gerencial — recuperar formulários antes de implementar módulos

### Evidências existentes
- Shell MDI: `projects/gerencial/src/gerencial_desktop/ui/main_window.ui`.
- Inventário inicial de 96 objetos em `Gerencial.bas`.
- O shell apresenta grupos e itens identificados, sem afirmar que a geometria seja cópia certificada.
- Os módulos e comandos ainda não implementados permanecem desabilitados.

### Próximas tarefas
- [ ] Localizar e inventariar fontes `.frm/.frx` e recursos do executável Gerencial.
- [ ] Cruzar cada objeto do inventário com formulário, controle, evento e módulo.
- [ ] Recuperar menus, barras, ícones, dimensões, fontes e propriedades.
- [ ] Identificar formulários ausentes e classificá-los como não recuperados, não presumidos.
- [ ] Mapear eventos para contratos SQL, procedures, views e tabelas.
- [ ] Priorizar leitura e relatórios antes de operações de escrita.
- [ ] Documentar contratos financeiros e de programação separadamente.
- [ ] Manter comandos sem implementação desabilitados.

Critério de conclusão: rastreabilidade entre objeto legado, tela Qt, evento, contrato de dados e teste.

## Integração e qualidade

- [ ] Manter `projects/alterarconfig`, `projects/sorteio` e `projects/gerencial` independentes.
- [ ] Executar testes de cada projeto e smoke tests Windows.
- [ ] Validar carregamento de todos os arquivos Qt Designer.
- [ ] Acrescentar testes de regressão baseados em evidências do legado.
- [ ] Só compartilhar componentes após demonstrar que não criam dependências indevidas.
- [ ] Produzir relatório de equivalência por aplicativo.
- [ ] Abrir PR para revisão; não integrar automaticamente em `main`.

## Bloqueios conhecidos

1. Não há comprovação dinâmica Windows de CRIPTO/StrConexao.
2. Os ActiveX do Sorteio ainda não foram substituídos por implementações equivalentes.
3. A recuperação dos FRX e recursos visuais é pendente.
4. Os formulários originais do Gerencial não foram localizados na árvore examinada.
5. Os contratos SQL e efeitos de escrita ainda exigem reconstrução e validação.

## Próximo marco

Concluir primeiro a matriz de equivalência do AlterarConfig; em seguida avançar na extração FRX/ActiveX do Sorteio e na recuperação dos formulários do Gerencial. Preservar o estado seguro e auditável até que cada marco seja comprovado.
