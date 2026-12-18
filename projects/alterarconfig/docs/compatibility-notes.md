# Notas de compatibilidade — AlterarConfig

## Registro VB6

O VB6 `GetSetting` / `SaveSetting` usa `HKCU\\Software\\VB and VBA Program Settings`. A camada Python utiliza `winreg` e grava valores REG_SZ no mesmo caminho. O AppName das seções Conexao/EMail é o perfil selecionado: `LOTO` ou `LOTOMANIA`. `META.INI` é um AppName separado para metadados na seção `LOTO`, não um arquivo INI nesses callsites.

## Defaults comprovados em RecuperaRegistro

A análise do código de `RecuperaRegistro` confirma defaults passados ao `GetSetting`:
- `Nm_Server`: existe um endereço de servidor hardcoded no binário; o valor foi deliberadamente omitido da implementação/documentação até validação e autorização do proprietário do ambiente.
- `Nm_Database`: `dbBINGO`; adotado como default de interface.
- `User` e `Password`: o executável contém defaults hardcoded, incluindo uma conta SQL privilegiada e uma senha. Não são copiados para a versão nova nem reproduzidos neste repositório. A ausência desses valores exige entrada explícita do operador.
- `StrConexao`: o literal default está comprovado no argumento de `GetSetting` e foi restaurado no controlador:

```text
driver={SQL SERVER};server=[Nm_Server];UID=[User];PWD=[Password];database=[Nm_Database];
```

A string contém os quatro marcadores e é expandida antes da persistência. Se existir um valor customizado no Registro, ele prevalece sobre o default. Se o valor customizado não contiver todos os marcadores, o salvamento é bloqueado.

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
