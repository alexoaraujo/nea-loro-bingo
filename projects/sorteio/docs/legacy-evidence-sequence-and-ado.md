# Evidências recuperadas — sequência e ciclo do Sorteio.exe

Fonte primária: `alexoaraujo/sorteio`, branch `decompiler`, arquivo `decompiler/09_SORTEIO/FLUXO_X86_SORTearTodasBolas_SP_SORTEIO.md`.

Binário referido pela auditoria: PE32 x86, SHA-256 `73cede2c98e088e0259e760f29802894eb3c6085fc2d4704bdc1becd5257b7a3`. A análise é estática; o executável não foi executado nesta etapa.

## Sequência de bolas — evidência de alta confiança

| VA | Rotina exportada | Evidência |
|---|---|---|
| `0x004BC830` | `Proc_15_20_4BC830` | Preenche matriz textual de 1 a 90 e aplica Fisher–Yates descendente. |
| `0x004D0750` | `Proc_15_38_4D0750` | Incrementa índice `Me+0x9C`, lê matriz `Me+0x90`, copia valor atual para `Me+0xA0`. |
| `0x0049EF10` | `Proc_11_0_49EF10` | Configura/reutiliza `ADODB.Command` para `sp_SORTEIO`. |
| `0x004D13CF` | call site | Passa sete argumentos ByRef ao binder. |
| `0x004D1D50` | `Proc_15_40_4D1D50` | Handler de finalização quando `FimRodada` é verdadeiro. |
| `0x004A3EE0` | binder de `sp_FinalizaRodada` | CommandType=4 e parâmetro ID_Rodada adInteger/Input. |

A matriz começa com os textos 1..90. O PE chama `rtcRandomize` sem argumento explícito e `rtcRandomNext`. O loop descendente calcula `j = Fix(i * Rnd()) + 1`, com `i` de 90 até 1, e troca os elementos.

**Não substituir diretamente por `random.shuffle`** e afirmar equivalência: a sequência do runtime VB6 depende do gerador e da semântica de `Rnd/Randomize`. Uma implementação Python deve permanecer em adaptador experimental, com fonte de aleatoriedade injetável, até comparar vetores gerados em Windows VB6.

## Contrato ADO observado

`sp_SORTEIO` recebe três parâmetros Input e quatro Output. Os quatro Outputs retornam ao chamador por copyback ByRef:

- `Cd_Jogada`
- `Qt_JogadoresParaBater`
- `Cartela`
- `FimRodada`

O chamador testa `FimRodada`: se diferente de zero, despacha a finalização; caso contrário, reabilita `tmrSorteio`. A execução observada usa `CommandType=4` (`adCmdStoredProc`).

## Finalização observada

O handler chama `sp_FinalizaRodada` e depois consulta `GanhadoresRodada`, atualizando `Jogador.Premios` por vencedor via SQL inline. A fila de email depende de membro COM tardio ainda não identificado.

## Limites que não podem ser omitidos

- O corpo T-SQL de `sp_SORTEIO` e `sp_FinalizaRodada` não está no PE.
- Não há prova do DML em `BolasRodada`, transação, rollback ou idempotência.
- A string `sp_BolaSorteada` existe no PE, mas não foi encontrado binder/call site correspondente.
- Os offsets `Me+0x90`, `Me+0x9C`, `Me+0xA0` são evidência x86; os nomes simbólicos são mapeamentos analíticos.
- Nenhuma procedure SQL deve ser simulada como se sua semântica estivesse conhecida.

## Consequência para a reconstrução Python

1. Separar geração de sequência, consumo visual, binder ADO e persistência em componentes distintos.
2. Implementar primeiro somente o contrato de UI e a máquina de estados testável.
3. Não ativar botões de sorteio ou finalização até recuperar os corpos SQL e validar o runtime VB6.
4. Criar fixtures sintéticas para testar o marshalling e copyback, sem conectar ao banco.
5. Validar a equivalência do gerador em VM Windows isolada antes de qualquer homologação.
