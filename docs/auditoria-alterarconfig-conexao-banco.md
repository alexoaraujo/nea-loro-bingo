# Auditoria técnica — AlteraConfig.exe e conexão com banco de dados

**Projeto de destino:** `alexoaraujo/nea-loro-bingo`  
**Origem:** `alexoaraujo/loto`, branch `loto`, diretório `Utilitarios`  
**Data da atualização:** 2026-12-17  
**Classificação:** auditoria estática preliminar; sem execução do binário.

## 1. Identificação inequívoca do executável

O nome real encontrado no repositório é **`AlteraConfig.exe`** (não `Alterarconfig.exe`).

- Caminho: `Utilitarios/AlteraConfig.exe`
- Branch: `loto`
- Tamanho: 65.536 bytes (64 KiB)
- Git blob SHA-1: `4d85f6841e39be69c224c310b01ce9cf9d3063e3`
- Arquitetura PE: x86 / Intel 386 (32 bits)
- Assinatura PE: `PE\0\0`
- Seções: `.text`, `.data`, `.rsrc`
- Importação direta observada: `MSVBVM60.DLL` (runtime Visual Basic 6)

Link: https://github.com/alexoaraujo/loto/blob/loto/Utilitarios/AlteraConfig.exe

**Nota sobre integridade:** o identificador acima é o Git blob SHA-1, não um SHA-256 calculado sobre o arquivo. O SHA-256 ainda precisa ser calculado após obtenção dos bytes em ambiente local/controlado.

## 2. Evidências extraídas diretamente do binário

A leitura Base64 do blob foi bem-sucedida e permitiu extrair strings ASCII/Unicode e a tabela de importações PE, sem executar o programa.

### 2.1 Interface e campos

Foram encontradas referências a:

- Formulário: `frmConfigura`
- Título/legenda: `Altera Configura` / `Altera Configuração`
- Opções de produto: `optLoto` e `optLotoMania`
- Campos: `txtNm_Server`, `txtNm_Database`, `txtUsuario`, `txtSenha`
- Rótulos: `Nome do Servidor`, `Nome do Banco de Dados`, `Usuário`, `Senha`
- Botão: `cmdOk`

Isso confirma que o executável é um configurador VB6 com seleção LOTO/LOTOMANIA e campos de servidor, banco, usuário e senha.

### 2.2 Dados e nomes de configuração

Foram extraídas as strings:

- `[Nm_Server]`
- `[Nm_Database]`
- `[User]`
- `[Password]`
- `Conexao`
- `Nm_Server`
- `Nm_Database`
- `User`
- `Password`
- `StrConexao`
- `META.INI`
- `Cd_Cliente`
- `Cliente`
- `LotoGames`
- `Sistema`
- `Loto Virtual`
- `Meta Sistemas`
- `CopyRight`
- `2000-2004`

Foi encontrada também a string literal `200.173.122.18`. Ela pode representar um endereço padrão ou referência de configuração, mas seu uso efetivo não foi provado; não deve ser tratado como servidor ativo nem como destino autorizado.

### 2.3 Conexão SQL

O executável contém literalmente o modelo:

```text
driver={SQL SERVER};server=[Nm_Server];UID=[User];PWD=[Password];database=[Nm_Database];
```

A presença da string comprova que o binário contém esse formato de conexão ODBC para SQL Server. Não comprova, isoladamente, em que rotina é usada, se é gravada no INI ou no Registro, nem se a conexão é testada pelo próprio configurador.

### 2.4 Importações e APIs

A tabela de importação PE mostrou `MSVBVM60.DLL`, coerente com Visual Basic 6. Também foram identificadas referências a `GetComputerNameA`, `GetPrivateProfileIntA`, `kernel32`, `MAPI32.DLL` e funções MAPI de e-mail.

A presença de `META.INI` e `GetPrivateProfileIntA` é evidência de uso ou referência à família de APIs de perfil/INI. Não basta para afirmar quais chaves são lidas ou gravadas. A importação direta de `GetPrivateProfileStringA` não apareceu na tabela examinada; chamadas dinâmicas ou indiretas ainda são possíveis.

**Correção importante:** a hipótese anterior de que este executável usa `GetSetting/SaveSetting` e grava a configuração no Registro não foi confirmada pelo binário. Essa informação veio de análise de um projeto auxiliar VB6 e não deve ser atribuída automaticamente a `AlteraConfig.exe`. A persistência efetiva ainda precisa ser demonstrada.

## 3. Modelo de conexão observado

| Campo | Origem/uso indicado pelas strings |
|---|---|
| `Nm_Server` | Nome/endereço do SQL Server |
| `Nm_Database` | Banco de dados |
| `User` | Login |
| `Password` | Senha; segredo não reproduzido |
| `StrConexao` | String de conexão |
| `Conexao` | Nome de seção/grupo encontrado |

Modelo de conexão embutido no executável:

```text
driver={SQL SERVER};
server=[Nm_Server];
UID=[User];
PWD=[Password];
database=[Nm_Database];
```

A quebra de linhas é apenas para legibilidade; a string extraída do binário está em uma única linha.

## 4. Fluxo funcional reconstruído — confiança parcial

1. O usuário abre o formulário `frmConfigura`.
2. Seleciona LOTO ou LOTOMANIA.
3. Informa servidor, banco, usuário e senha.
4. Aciona `cmdOk`.
5. O programa provavelmente monta/atualiza os valores de configuração e a string `StrConexao`.

Os passos 1–3 são fortemente sustentados pelos nomes de controles e rótulos extraídos. O passo 4 é sustentado pela existência do controle `cmdOk`. O comportamento interno do evento `cmdOk_Click`, o destino da gravação e eventual teste de conexão não foram descompilados nem observados em execução; portanto, o passo 5 permanece hipótese.

## 5. Configuração do legado previamente observada

Em auditoria anterior foram informados os seguintes valores para LOTO e LOTOMANIA:

| Parâmetro | Valor observado |
|---|---|
| Servidor | `DESKTOP-C84FVAL` |
| Banco | `dbBingo` |
| Login | `sa` |
| Senha | Configurada; omitida |

Esses valores são evidência de uma configuração observada anteriormente, não uma leitura demonstrada do conteúdo atual do executável. Não se deve inferir que `200.173.122.18` substitui o servidor observado.

## 6. Arquivos web relacionados

Foi lido `lotogames/web.config` na branch `loto`. Ele contém configuração ASP.NET antiga e um atributo `sqlConnectionString` de estado de sessão com referência a `127.0.0.1` e login `sa`, sem senha preenchida. Esse atributo pertence à configuração de sessão ASP.NET e **não demonstra** que o utilitário VB6 usa a mesma conexão ou o mesmo banco.

O arquivo `lotogames/util/atuconfsite.asp` instancia `ConfSite.clsConfSite` e lê valores de configuração do site para o objeto `Application`; não estabelece, por si só, a relação com `AlteraConfig.exe`.

## 7. Limitações da análise atual

- Foi possível identificar e ler os bytes do EXE via Base64, mas não executá-lo.
- SHA-256 calculado sobre os bytes do binário obtidos por Base64; o cálculo foi feito em memória, sem executar o EXE.
- Não foi feita descompilação completa do P-code/código nativo VB6 nem reconstrução do evento `cmdOk_Click`.
- Não foi localizada, nesta etapa, a fonte VB6 correspondente (`.vbp`, `.frm`, `.bas`, `.cls`) que prove a lógica interna.
- Não foram confirmadas a chave/arquivo de persistência, as opções exatas de INI, nem se o utilitário testa a conexão.
- Não foram executadas conexões contra servidor ou banco real.
- A string `200.173.122.18` não foi atribuída a um endpoint operacional.

## 8. Segurança e recomendações para o NEA Loro Bingo

- Não versionar senha, string de conexão completa ou exportações de Registro/INI com credenciais.
- Não reutilizar o login administrativo `sa` na aplicação nova.
- Utilizar identidade de banco com privilégio mínimo, segredo em secret manager/variável protegida e TLS validado.
- Separar desenvolvimento, homologação e produção.
- Não copiar automaticamente o endereço IP embutido no EXE para configuração do NEA.
- Não executar o utilitário legado contra produção; usar VM isolada e banco descartável/snapshot.
- Preservar o binário original e registrar SHA-256 calculado localmente antes dos testes.

## 9. Matriz de evidências

| Verificação | Estado |
|---|---|
| Caminho e nome real do EXE | Confirmado |
| Tamanho e Git blob SHA | Confirmados |
| PE x86 32-bit | Confirmado |
| Runtime Visual Basic 6 | Confirmado pela importação `MSVBVM60.DLL` |
| Formulário e campos de conexão | Confirmados por strings |
| Seleção LOTO/LOTOMANIA | Confirmada por strings |
| Modelo de conexão ODBC SQL Server | Confirmado por string literal |
| Referência a `META.INI` e API de perfil INI | Confirmada por strings/importação |
| Chaves efetivamente lidas/escritas | Pendente |
| Persistência em Registro versus INI | Pendente |
| Lógica do evento `cmdOk_Click` | Pendente |
| Teste dinâmico isolado | Pendente |
| SHA-256 do conteúdo binário | Calculado: `1aaa6693caee852be32111c3c32c5930ee3b2948e88749564a2eef2ef42acac1` |
| Implementação no NEA | Não iniciada |

## 10. Conclusão

A análise direta do binário confirma que `AlteraConfig.exe` é um executável VB6 de 32 bits, com interface para selecionar LOTO/LOTOMANIA e informar servidor, banco, usuário e senha. O arquivo contém uma string de conexão ODBC para SQL Server e referências a `META.INI`/API de perfil INI.

Ainda não é possível afirmar com rigor se o configurador persiste os valores no INI, no Registro ou em ambos, nem se executa um teste de conexão ao confirmar. Essa conclusão depende de descompilação do evento de gravação ou observação dinâmica em VM isolada.

**Status final desta etapa: análise estática do binário concluída parcialmente; engenharia reversa do fluxo de persistência e teste dinâmico continuam pendentes.**


## 11. Varredura adicional da árvore Git — 2026-12-17

Foi consultada a árvore Git recursiva da branch `loto` do repositório de origem (`alexoaraujo/loto`), com **1.030 entradas** e resposta sem truncamento.

Resultado da busca por nomes de arquivos relacionados ao utilitário/configuração:

- Encontrado `Utilitarios/AlteraConfig.exe`.
- Não encontrados, nessa branch, arquivos `.vbp`, `.frm`, `.cls` ou `.bas` que correspondam ao projeto-fonte do configurador.
- Não encontrado arquivo `META.INI` na árvore examinada.
- A busca por nomes também identificou `Gerencial/Gerencial.bas`, um artefato grande (4.689.630 bytes) que não foi tratado como fonte do configurador: sua associação ao `AlteraConfig.exe` não está demonstrada e a tentativa de leitura textual UTF-8 foi recusada pelo serviço.
- A branch `main` também foi examinada pela árvore recursiva (891 entradas); não foram encontrados arquivos com esses nomes/extensões relacionados ao configurador.

**Interpretação:** a ausência desses arquivos na árvore não prova que nunca existiram ou que não estejam em outro histórico/branch/repositório. Significa apenas que não estão presentes com esses nomes na árvore atual examinada. Não atribuir a `Gerencial.bas` a lógica de `AlteraConfig.exe` sem evidência de vínculo.

### Próximos passos técnicos

1. Preservar uma cópia dos bytes do EXE com o SHA-256 registrado; repetir o cálculo localmente na VM antes da análise dinâmica para confirmar a cadeia de custódia.
2. Fazer análise de recursos e descompilação VB6/P-code com ferramenta apropriada, sem executar o binário no host.
3. Se a descompilação não recuperar o evento `cmdOk_Click`, executar o EXE em VM isolada com snapshot e monitoramento de arquivos/Registro/processos/rede, usando apenas banco descartável e credenciais sintéticas.
4. Registrar alterações de `META.INI`, arquivos auxiliares e chaves de Registro antes/depois da confirmação no formulário.
5. Observar chamadas ODBC e tráfego de rede para determinar se há teste de conexão; não conectar ao `dbBingo` original durante essa etapa.

### Atualização da matriz

| Verificação adicional | Estado |
|---|---|
| Árvore recursiva da branch `loto` | Examinada: 1.030 entradas, sem truncamento |
| Fonte VB6 correspondente presente na branch `loto` | Não localizada |
| `META.INI` presente na branch `loto` | Não localizado |
| Árvore recursiva da branch `main` | Examinada: 891 entradas |
| Fonte correspondente localizada na branch `main` | Não localizada |
| Associação de `Gerencial/Gerencial.bas` ao configurador | Não demonstrada |


### 11.1. Integridade criptográfica adicional

O conteúdo Base64 do arquivo foi decodificado em memória, totalizando 65.536 bytes, e o SHA-256 foi calculado sem executar o programa:

- SHA-256: `1aaa6693caee852be32111c3c32c5930ee3b2948e88749564a2eef2ef42acac1`.
- Git blob SHA-1: `4d85f6841e39be69c224c310b01ce9cf9d3063e3`.

Os dois identificadores têm finalidades diferentes: o Git blob SHA-1 identifica o objeto Git (incluindo o cabeçalho Git do blob), enquanto o SHA-256 acima identifica os bytes do executável. Recomenda-se recalcular o SHA-256 após salvar a cópia local na VM e comparar antes de abrir o arquivo.
