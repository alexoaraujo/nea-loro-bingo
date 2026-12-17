# Auditoria técnica — Alterarconfig.exe e conexão com banco de dados

**Projeto de destino:** `alexoaraujo/nea-loro-bingo`  
**Origem indicada:** `alexoaraujo/loto`, branch `loto`, diretório `Utilitarios`  
**Data:** 2026-12-17  
**Classificação:** análise preliminar; não autoriza alteração de produção.

## 1. Objetivo

Documentar o funcionamento conhecido do utilitário legado `Alterarconfig.exe`, identificar como o sistema LOTO configura a conexão com SQL Server e estabelecer os pontos de validação necessários para reproduzir o comportamento no NEA Loro Bingo.

## 2. Resultado técnico já identificado

Em análise estática anterior do projeto auxiliar VB6 `REFERENCIAS/Projeto_AlteraConfig`, foram identificadas chamadas às funções:

- `GetSetting`: leitura de configurações persistidas no Registro do Windows.
- `SaveSetting`: gravação de configurações no Registro do Windows.

O grupo de configuração identificado é `Conexao`, com os campos:

| Campo | Finalidade |
|---|---|
| `Nm_Server` | Nome ou endereço do servidor SQL Server |
| `Nm_Database` | Nome do banco de dados |
| `User` | Login SQL |
| `Password` | Senha SQL; dado secreto, não documentar seu valor |
| `StrConexao` | String de conexão consumida pelo cliente |

O padrão de conexão identificado é compatível com ADO/ODBC para SQL Server:

```text
driver={SQL SERVER};
server=[Nm_Server];
UID=[User];
PWD=[Password];
database=[Nm_Database];
```

A string acima é um modelo ilustrativo com placeholders, não uma credencial utilizável.

## 3. Configuração observada no sistema legado

Na auditoria de configuração informada anteriormente, os aplicativos LOTO e LOTOMANIA apresentaram:

| Parâmetro | Valor observado |
|---|---|
| Servidor | `DESKTOP-C84FVAL` |
| Banco | `dbBingo` |
| Login | `sa` |
| Senha | Configurada; valor omitido |

Também foi identificado em `META.INI` o contexto do produto LOTO Virtual, com identificação da Meta Sistemas e referência de copyright 2000–2004.

**Importante:** esses valores registram a configuração examinada, não comprovam que o executável apontado na solicitação foi aberto e executado nesta sessão, nem que o servidor permanece disponível.

## 4. Fluxo funcional provável a validar

1. O operador abre o utilitário de configuração.
2. O utilitário apresenta ou recebe os parâmetros de conexão.
3. Os valores são persistidos no Registro do Windows sob a seção/aplicação correspondente.
4. O utilitário pode montar ou atualizar `StrConexao`.
5. O aplicativo principal lê os parâmetros e utiliza ADO/ODBC para abrir a conexão com SQL Server.

Os passos 1–5 constituem a hipótese de fluxo derivada do padrão VB6 identificado. A confirmação definitiva exige examinar o código-fonte correspondente ao executável e observar as chamadas efetivas em execução.

## 5. Pontos que ainda exigem validação direta do Alterarconfig.exe

- Localizar e obter o binário exato da branch `loto` e confirmar seu SHA-256.
- Identificar versão, arquitetura e dependências VB6/ADO/ODBC.
- Localizar o projeto VB6 correspondente (`.vbp`, `.frm`, `.bas`, `.cls`) e associá-lo ao executável por evidências.
- Confirmar a chave exata do Registro: raiz, subchaves, nome do aplicativo e valores.
- Confirmar se o utilitário grava `StrConexao` ou se a string é montada pelo aplicativo consumidor.
- Identificar se há teste de conexão, tratamento de erro e validação dos campos.
- Confirmar o comportamento quando servidor, banco, usuário ou senha estão vazios/incorretos.
- Confirmar dependências de driver SQL Server e versão do provider ADO.
- Comparar a configuração de LOTO e LOTOMANIA sem copiar segredos.

**Limitação desta entrega:** a leitura do caminho `Utilitarios/Alterarconfig.exe` pela API de conteúdo do GitHub retornou 404 nesta sessão. Portanto, o binário não foi inspecionado diretamente nesta execução. O resultado acima aproveita a análise estática anterior do projeto auxiliar VB6 e os dados de configuração já examinados; não deve ser interpretado como laudo final do binário.

## 6. Segurança e recomendações

- Não versionar senhas, strings de conexão completas, arquivos de configuração com credenciais ou dumps do Registro contendo segredos.
- Não utilizar o login administrativo `sa` na aplicação nova.
- Para o NEA, preferir identidade de banco com privilégio mínimo, segredo em variável de ambiente/secret manager e TLS validado.
- Não reutilizar automaticamente o servidor ou banco legado no ambiente novo.
- Separar configuração de desenvolvimento, homologação e produção.
- Não executar o utilitário legado contra banco de produção durante a engenharia reversa.
- Preservar o executável original e registrar hashes antes de qualquer teste.

## 7. Critérios para concluir a auditoria

| Verificação | Estado |
|---|---|
| Identificação do mecanismo VB6 `GetSetting/SaveSetting` no projeto auxiliar | Identificado em análise anterior |
| Campos da seção `Conexao` | Identificados |
| Padrão ADO/ODBC SQL Server | Identificado |
| Valores de conexão LOTO/LOTOMANIA | Observados em auditoria anterior |
| Binário exato `Alterarconfig.exe` | Pendente de acesso/validação |
| Associação inequívoca entre fonte VB6 e EXE | Pendente |
| Chave completa do Registro e fluxo de gravação | Pendente |
| Teste dinâmico controlado | Pendente |
| Implementação/adaptação no NEA Loro Bingo | Não iniciada |

## 8. Conclusão

A evidência disponível indica que o legado VB6 mantém parâmetros de conexão no Registro do Windows e utiliza uma string ADO/ODBC para conectar-se ao SQL Server. O NEA Loro Bingo deve documentar e implementar a configuração de banco de forma segura, sem transportar credenciais do legado.

Esta documentação é uma **auditoria preliminar**, não uma certificação do executável. O encerramento depende da obtenção do binário e, preferencialmente, do projeto VB6 correspondente para correlação estática e teste dinâmico isolado.
