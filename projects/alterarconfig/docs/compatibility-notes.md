# Notas de compatibilidade — AlterarConfig

## Registro VB6

O VB6 `GetSetting` / `SaveSetting` usa `HKCU\\Software\\VB and VBA Program Settings`. A camada Python utiliza `winreg` e grava valores REG_SZ no mesmo caminho. O AppName das seções Conexao/EMail é o perfil selecionado: `LOTO` ou `LOTOMANIA`. `META.INI` é um AppName separado para metadados na seção `LOTO`, não um arquivo INI nesses callsites.

## StrConexao — não presumir um template default

A evidência estática comprova:
- a chave `Conexao/StrConexao`;
- os marcadores `[Nm_Server]`, `[Nm_Database]`, `[User]` e `[Password]`;
- substituições desses marcadores antes de persistir a string;
- um caminho de consumo ODBC/Jet/SQL Server em checkpoints correlatos.

O valor literal inicial de `StrConexao` não foi recuperado do executável AlteraConfig. A forma `driver={SQL SERVER};...` não deve ser tratada como template certificado desse aplicativo. Há uma forma ODBC candidata no relatório de persistência, mas também não é valor literal de instalação.

A implementação só expande um template que já exista no Registro do perfil e contenha os quatro marcadores. Se não houver template compatível, o salvamento é bloqueado. Não há tentativa de abrir conexão.

## Transformação de credenciais

O módulo VB6 reconstruído informa chave default `CCLSW` e algoritmo `Asc/Mid$/Chr$ + XOR`. A versão Python:
- usa CP-1252 como hipótese de Windows brasileiro;
- preserva reversivelmente os bytes CP-1252 sem mapeamento gráfico, em vez de rejeitá-los pelo codec estrito do Python;
- bloqueia a gravação se um valor existente não puder ser interpretado.

Essa adaptação evita perda silenciosa de bytes, mas não prova que a conversão Unicode/ANSI reproduza exatamente o runtime VB6 em todas as versões do Windows. A certificação requer vetores capturados em Windows com o binário original, sem credenciais reais. XOR é reversível e não é criptografia segura.

## Interface

O formulário original declara 4710 × 6255 twips (aproximadamente 314 × 417 px a 96 DPI). A interface Qt usa escala ampliada para legibilidade moderna; não é uma reprodução pixel a pixel. O identificador do controle de texto TXT no formulário VB6 é `txt`, preservado na versão Qt.

## Metadados

O executável também grava `Cd_Cliente`, `Cliente`, `CopyRight` e `Sistema` em `META.INI/LOTO`. Os valores dependem do fluxo do executável e não são inferidos nesta interface. A implementação deixa essas chaves intocadas.
