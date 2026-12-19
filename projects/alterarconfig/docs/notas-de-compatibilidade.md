# Notas de compatibilidade — AlterarConfig

## Registro VB6

O VB6 `GetSetting`/`SaveSetting` utiliza `HKCU\Software\VB and VBA Program Settings`. A camada Python utiliza `winreg` e grava valores REG_SZ no mesmo caminho.

O AppName das seções Conexao/EMail é o perfil selecionado: `LOTO` ou `LOTOMANIA`. `META.INI` é outro AppName para metadados na seção `LOTO`, não um arquivo INI nesses pontos de chamada.

## Valores padrão comprovados em RecuperaRegistro

A análise confirma os valores padrão passados ao `GetSetting`:
- `Nm_Server`: existe endereço fixo no binário; omitido até validação e autorização.
- `Nm_Database`: `dbBINGO`; adotado como padrão da interface.
- `User` e `Password`: existem valores fixos no executável, incluindo conta SQL privilegiada e senha. Não são copiados para a versão nova nem reproduzidos no repositório; exigir entrada explícita.
- `StrConexao`: literal confirmado e restaurado no controlador:

```text
driver={SQL SERVER};server=[Nm_Server];UID=[User];PWD=[Password];database=[Nm_Database];
```

A cadeia contém os quatro marcadores e é expandida antes da persistência. Valor personalizado existente no Registro prevalece. Se faltar marcador obrigatório, o salvamento é bloqueado.

## Transformação de credenciais

O módulo VB6 reconstruído informa chave padrão `CCLSW` e algoritmo `Asc/Mid$/Chr$ + XOR`. A versão Python:
- usa CP-1252 como hipótese de Windows brasileiro;
- preserva reversivelmente bytes CP-1252 sem mapeamento gráfico;
- bloqueia gravação se um valor existente não puder ser interpretado.

Isso evita perda silenciosa, mas não prova que a conversão Unicode/ANSI reproduza exatamente todas as versões do runtime VB6/Windows. A certificação exige vetores capturados em Windows com o binário original e dados sintéticos. XOR é reversível e não é criptografia segura.

## Interface

O formulário original declara 4710 × 6255 twips (aproximadamente 314 × 417 px a 96 DPI). A interface Qt usa escala ampliada; não é reprodução pixel a pixel. O identificador TXT original é `txt`, preservado.

## Metadados

O executável também grava `Cd_Cliente`, `Cliente`, `CopyRight` e `Sistema` em `META.INI/LOTO`. Valores dependem do fluxo original e não são inferidos. A implementação deixa essas chaves intocadas.
