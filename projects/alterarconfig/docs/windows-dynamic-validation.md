# Protocolo de validação dinâmica — AlterarConfig.exe

Estado: **PENDENTE DE EXECUÇÃO EM WINDOWS ISOLADO**  
Escopo: comparação de CRIPTO, persistência VB6 e expansão de StrConexao.  
Não usar contas, senhas, servidores ou bancos reais.

## 1. Preparação e cadeia de custódia

1. Criar uma VM Windows 10 isolada e um usuário Windows local descartável.
2. Criar snapshot antes do teste.
3. Obter uma cópia do binário original no repositório SORTEIO e conferir:
   - SHA-256 esperado: `1aaa6693caee852be32111c3c32c5930ee3b2948e88749564a2eef2ef42acac1`.
4. Não substituir, editar ou recompilar o executável original.
5. Desconectar a VM de redes e bancos externos.
6. Confirmar que o usuário descartável não possui configurações reais em `HKCU\Software\VB and VBA Program Settings`.

## 2. Preparar dados sintéticos

O executável usa `GetSetting/SaveSetting` na raiz VB6 do Registro. A análise estática recuperou o literal default de `StrConexao` no argumento de `GetSetting`; a versão PySide6 usa o mesmo literal quando a chave não existe. Portanto, o primeiro cenário deve ser executado sem criar previamente a chave `StrConexao`.

Template default confirmado:

```text
driver={SQL SERVER};server=[Nm_Server];UID=[User];PWD=[Password];database=[Nm_Database];
```

Para testar também a preservação de templates customizados, pode-se criar um segundo cenário com fixture sintético:

```text
SERVER=[Nm_Server];DATABASE=[Nm_Database];UID=[User];PWD=[Password]
```

O fixture alternativo é apenas dado de teste. Não substitui nem altera o default literal recuperado.

Usar somente entradas descartáveis:
- servidor: `NEA-TEST-SERVER`;
- banco: `NEA_TEST_DB`;
- usuário: `NEA_TEST_USER`;
- senha: sequência sintética sem reutilização em qualquer serviço.

Repetir com uma entrada acentuada CP-1252, por exemplo `Â`, para exercitar o byte ANSI 0xC2. Nunca usar senha real. Não testar nem tentar acessar o servidor default hardcoded no executável; substituí-lo por `NEA-TEST-SERVER` na sessão isolada.

## 3. Capturar a saída original sem expor credenciais

Depois de salvar no executável original, exportar apenas os códigos UTF-16 dos valores persistidos `User` e `Password`. Não imprimir os valores em texto.

PowerShell (executar na sessão do usuário descartável):

```powershell
$path = 'HKCU:\Software\VB and VBA Program Settings\LOTO\Conexao'
$item = Get-ItemProperty -LiteralPath $path
$result = foreach ($name in @('User', 'Password')) {
    $value = [string]$item.$name
    [pscustomobject]@{
        Name = $name
        Utf16CodeUnits = @([int[]][char[]]$value)
    }
}
$result | ConvertTo-Json -Depth 4 | Set-Content -Encoding UTF8 .\legacy-cripto-vectors.json
```

O arquivo de vetor contém somente nomes de campo e unidades UTF-16 do texto transformado. Não anexar exports integrais do Registro.

## 4. Comparar com a implementação Python

Executar o candidato Python com exatamente as mesmas entradas sintéticas e comparar a lista `[ord(c) for c in resultado]` com `Utf16CodeUnits` do executável original.

Exemplo de comando (substituir apenas pelo texto sintético usado no teste):

```powershell
python -c "from alterarconfig.compat.cripto import cripto_legacy; print([ord(c) for c in cripto_legacy('Â')])"
```

Critério:
- **PASS:** unidades UTF-16 idênticas para cada entrada de teste e para ambos os perfis.
- **FAIL:** qualquer diferença, truncamento, substituição ou erro de conversão.
- **BLOCKED:** não foi possível obter a saída original sem usar dados reais.

Não alterar a tabela CP-1252 para forçar um PASS. Registrar a diferença e investigar o runtime ANSI do Windows.

## 5. Testes de persistência

Executar no usuário descartável:
1. LOTO: carregar, substituir qualquer valor de servidor default pelo host sintético, alterar os demais campos e salvar.
2. Fechar e reabrir o executável original; verificar os mesmos valores de tela.
3. Repetir para LOTOMANIA.
4. Alternar entre os perfis e confirmar isolamento das chaves.
5. Cancelar a confirmação de salvamento e verificar que o Registro não mudou.
6. Executar sem a chave `StrConexao` e confirmar o default literal.
7. Repetir com template customizado sintético e confirmar que ele é preservado e expandido.
8. Confirmar que nenhum processo tentou conectar a SQL Server.

## 6. Testar a versão PySide6

Instalar o projeto no mesmo tipo de Windows, mas continuar no usuário descartável:

```powershell
py -3.11 -m venv .venv
.\.venv\Scripts\Activate.ps1
python -m pip install -e ".[dev]"
pytest -q
python -m alterarconfig
```

Comparar os resultados da aplicação Python com os vetores já capturados do executável original. Fazer backup das chaves sintéticas antes de cada execução.

## 7. Critérios de homologação

A homologação dinâmica somente pode ser marcada PASS quando:
- os vetores CRIPTO forem idênticos;
- o Registro usar os AppNames/seções/chaves comprovados;
- os perfis LOTO e LOTOMANIA permanecerem isolados;
- os quatro marcadores forem substituídos conforme o template efetivamente fornecido;
- reabertura da aplicação recuperar os mesmos valores;
- cancelamento e falhas não provocarem sobrescrita silenciosa;
- a cadeia de conexão não for aberta durante esses testes.

Após os testes, anexar somente os vetores sintéticos mínimos, hashes e resultados. Reverter o snapshot e eliminar a VM descartável.

## 8. Bloqueio atual

Não foi executado o AlteraConfig.exe original nesta sessão. A implementação CP-1252 é uma adaptação reversível para bytes não mapeados pelo codec estrito do Python, mas continua candidata até comparação dinâmica. Nenhuma equivalência funcional completa está certificada.
