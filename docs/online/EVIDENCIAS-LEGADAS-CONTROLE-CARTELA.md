# Evidências do legado — controle ctrlCartela15 e cartela de 15 posições

Data: 19/12/2026  
Fonte: `alexoaraujo/sorteio@decompiler`, revisão `815a708848501c6039d9c84e9c52fc0d6fef65ac`.

Arquivos principais:
- `decompiler/02_CODIGO_RECUPERADO/COM/ctrlCartela15.typelib.md`
- `decompiler/02_CODIGO_RECUPERADO/ctrlCartela15.assinaturas.cls`
- `decompiler/02_CODIGO_RECUPERADO/ctrlCartela15.reconstruido.ctl`
- `decompiler/03_PSEUDOCODIGO/CORRELACAO_CONTROLES_FRM_TYPELIB.md`
- `decompiler/08_DESASSEMBLY/ctrlCartela15.Sorteado.asm.dump.txt`

## 1. Contrato COM confirmado

A TypeLib identifica a interface `_ctrlCartela15`, IID `{0D7A3EF8-674C-48E1-92BC-B3656FEFDD0E}`.

| Membro | Contrato |
|---|---|
| `Inicializa` | 6 argumentos Variant opcionais por referência |
| `TrocaCores` | 8 argumentos Variant opcionais por referência |
| `NumerosCartela` | SAFEARRAY(BSTR) por referência, Integer e BSTR opcional por referência |
| `Sorteado` | Long |
| Propriedades de cor | OLE_COLOR / Long |

O formulário chamador passa três argumentos a `NumerosCartela`: matriz de 15 textos BSTR, máscara Integer e identificador/título opcional.

## 2. Estrutura visual reconstruída

O artefato `ctrlCartela15.reconstruido.ctl` representa 15 posições como três grupos de cinco:
- grupo 1: índices 11–15;
- grupo 2: índices 21–25;
- grupo 3: índices 31–35.

A reconstrução visual apresenta três fileiras de cinco células. A TypeLib e o código nativo confirmam 15 posições e processamento em três grupos de cinco. A geometria exata e a equivalência visual pixel a pixel não foram certificadas por execução dinâmica.

## 3. Máscara e marcação

O método `Sorteado(Long)` recebe uma máscara de bits/posições. O código nativo percorre os três grupos de cinco, reiniciando o contador de marcações em cada grupo.

Quando quatro ou cinco posições de um grupo estão marcadas:
- posições sorteadas recebem cores de estado sorteado;
- posições restantes do mesmo grupo recebem as cores `CorArmado`.

**Interpretação segura:** é um destaque visual de um grupo quase completo. Não prova que quatro números em uma linha constituam vitória, nem revela uma regra de premiação.

## 4. O que as evidências não determinam

- Faixa numérica permitida para cada posição.
- Como os 15 números são gerados e distribuídos.
- Se existe restrição de repetição entre cartelas distintas.
- Se há séries ou colunas semânticas além dos três grupos visuais.
- Se os grupos de cinco correspondem aos padrões vencedores.
- Se Linha é o primeiro padrão e Bingo o segundo em todas as modalidades.
- Regras de empate, múltiplos ganhadores e encerramento.

A página ASP `Jogo_Ganhador.asp` mostra `Cd_Jogada=10` como Linha e `Cd_Jogada=11` como Bingo em um subsistema. Esse dado precisa ser conciliado com o catálogo `CadJogada` e as demais aplicações.

## 5. Recomendação para decisão do produto

Para a primeira modalidade compatível com o legado, adotar provisoriamente um modelo de 15 posições em três grupos de cinco **somente como protótipo de domínio**, sem liberar geração ou validação até:
1. obter a regra de distribuição numérica por posição;
2. recuperar ou confirmar a lógica de geração da cartela;
3. reconciliar `CadJogada`, `GanhadoresRodada` e rotinas de marcação;
4. aprovar padrões, empate e encerramento.

O novo modelo deverá armazenar posições normalizadas (`card_cells`), e não colunas fixas `Bola01..Bola16` do legado.

## 6. Situação

- 15 posições no contrato COM: **CONFIRMADO**.
- Três grupos de cinco na lógica da máscara: **CONFIRMADO**.
- Três fileiras de cinco na reconstrução visual do OCX: **EVIDÊNCIA RECONSTRUÍDA; equivalência dinâmica pendente**.
- Regra vencedora de quatro posições: **NÃO CONFIRMADA**.
- Distribuição/faixas por posição: **PENDENTE**.
- Geração de cartelas on-line: **NÃO IMPLEMENTADA**.
