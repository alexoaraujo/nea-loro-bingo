# Notas de compatibilidade

## Registro

O VB6 `GetSetting` / `SaveSetting` usa HKCU\\Software\\VB and VBA Program Settings. A camada Python utiliza winreg e grava valores REG_SZ no mesmo caminho. O perfil de aplicação para Conexao/EMail é LOTO ou LOTOMANIA.

## String de conexão

O template documentado é:

```text
driver={SQL SERVER};server=[Nm_Server];UID=[User];PWD=[Password];database=[Nm_Database];
```

O valor final é expandido com os dados do formulário e persistido como `Conexao/StrConexao`. Não há tentativa de abrir a conexão.

## Transformação de credenciais

O módulo VB6 reconstruído informa que a chave default é CCLSW e que o algoritmo percorre caracteres com Asc/Mid$/Chr$ e XOR. A versão Python usa CP-1252 por hipótese local. O round-trip de testes Python não prova equivalência entre a conversão ANSI do VB6 e a representação Unicode do Registro. A certificação requer vetores capturados em Windows com o binário original, sem usar credenciais reais.

## Metadados

O executável também grava `Cd_Cliente`, `Cliente`, `CopyRight` e `Sistema` em `META.INI/LOTO`. Os valores dependem do fluxo do executável e não são inferidos nesta interface. A implementação deixa essas chaves intocadas.
