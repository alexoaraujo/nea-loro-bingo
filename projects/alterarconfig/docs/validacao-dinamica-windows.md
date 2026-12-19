# Protocolo de validação dinâmica — AlterarConfig.exe

Situação: **PENDENTE DE EXECUÇÃO EM WINDOWS ISOLADO**  
Escopo: comparação de CRIPTO, persistência VB6 e expansão de StrConexao.  
Não utilizar contas, senhas, servidores ou bancos reais.

## 1. Preparação e cadeia de custódia

1. Criar máquina virtual Windows 10 isolada e usuário local descartável.
2. Criar ponto de restauração antes do teste.
3. Obter cópia do binário original no repositório SORTEIO e conferir SHA-256:
   `1aaa6693caee852be32111c3c32c5930ee3b2948e88749564a2eef2ef42acac1`.
4. Não substituir, editar ou recompilar o executável original.
5. Desconectar a máquina virtual de redes e bancos externos.
6. Confirmar que o usuário descartável não possui configurações reais na raiz VB6 do Registro.

## 2. Preparação de dados sintéticos

O executável usa GetSetting/SaveSetting na raiz VB6 do Registro. O literal padrão de StrConexao foi recuperado do argumento de GetSetting; a versão PySide6 usa o mesmo literal quando a chave não existe. O primeiro cenário deve ocorrer sem criar previamente essa chave.

Modelo padrão confirmado:

```text
driver={SQL SERVER};server=[Nm_Server];UID=[User];PWD=[Password];database=[Nm_Database];
```

Para testar modelos personalizados, usar somente este exemplo sintético:

```text
SERVER=[Nm_Server];DATABASE=[Nm_Database];UID=[User];PWD=[Password]
```

Entradas descartáveis:
- servidor: `NEA-TEST-SERVER`;
- banco: `NEA_TEST_DB`;
- usuário: `NEA_TEST_USER`;
- senha: sequência sintética, nunca reutilizada.

Repetir com caractere acentuado CP-1252, por exemplo `Â`. Nunca usar senha real. Não acessar o servidor padrão fixo no executável; substituí-lo pelo servidor sintético.

## 3. Captura da saída original sem expor credenciais

Depois de salvar no executável original, exportar somente os códigos UTF-16 dos valores persistidos `User` e `Password`. Não imprimir valores em texto.

PowerShell na sessão descartável:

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

O vetor contém somente nomes de campos e unidades UTF-16 do texto transformado. Não anexar exportação integral do Registro.

## 4. Comparação com Python

Executar a implementação candidata com as mesmas entradas sintéticas e comparar `[ord(c) for c in resultado]` com `Utf16CodeUnits` do executável original.

Critérios:
- **APROVADO:** unidades UTF-16 idênticas para cada entrada e ambos os perfis.
- **REPROVADO:** qualquer diferença, truncamento, substituição ou erro de conversão.
- **BLOQUEADO:** não foi possível obter saída original sem dados reais.

Não alterar tabela CP-1252 para forçar aprovação. Registrar diferenças e investigar o runtime ANSI do Windows.

## 5. Testes de persistência

1. LOTO: carregar, substituir servidor padrão pelo host sintético, alterar campos e salvar.
2. Fechar/reabrir executável original e conferir valores.
3. Repetir para LOTOMANIA.
4. Alternar perfis e confirmar isolamento das chaves.
5. Cancelar confirmação e verificar que o Registro não mudou.
6. Executar sem chave StrConexao e conferir literal padrão.
7. Repetir com modelo personalizado sintético e verificar preservação/expansão.
8. Confirmar que nenhum processo tentou conectar ao SQL Server.

## 6. Teste da versão PySide6

```powershell
py -3.11 -m venv .venv
.\.venv\Scripts\Activate.ps1
python -m pip install -e ".[dev]"
pytest -q
python -m alterarconfig
```

Comparar com vetores capturados do executável original. Fazer cópia das chaves sintéticas antes de cada execução.

## 7. Critérios de homologação

Marcar aprovação dinâmica somente quando:
- vetores CRIPTO forem idênticos;
- Registro usar AppNames, seções e chaves comprovados;
- perfis LOTO/LOTOMANIA permanecerem isolados;
- os quatro marcadores forem substituídos conforme o modelo fornecido;
- reabertura recuperar os mesmos valores;
- cancelamento/falha não sobrescrever dados silenciosamente;
- nenhuma conexão SQL for aberta.

Anexar somente vetores sintéticos mínimos, hashes e resultados. Reverter o ponto de restauração e eliminar a máquina virtual descartável.

## 8. Bloqueio atual

O executável original AlteraConfig.exe não foi executado nesta sessão. CP-1252 é adaptação reversível para bytes não mapeados pelo codec estrito do Python, mas permanece candidata até comparação dinâmica. Não há certificação de equivalência funcional completa.
