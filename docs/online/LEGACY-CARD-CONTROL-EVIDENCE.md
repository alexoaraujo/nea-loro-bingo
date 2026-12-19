# Evidência legada — controle ctrlCartela15 e cartela de 15 posições

Data: 2026-12-19
Fonte: `alexoaraujo/sorteio@decompiler`, HEAD `815a708848501c6039d9c84e9c52fc0d6fef65ac`.
Fontes principais:
- `decompiler/02_CODIGO_RECUPERADO/COM/ctrlCartela15.typelib.md`
- `decompiler/02_CODIGO_RECUPERADO/ctrlCartela15.assinaturas.cls`
- `decompiler/02_CODIGO_RECUPERADO/ctrlCartela15.reconstruido.ctl`
- `decompiler/03_PSEUDOCODIGO/CORRELACAO_CONTROLES_FRM_TYPELIB.md`
- `decompiler/08_DESASSEMBLY/ctrlCartela15.Sorteado.asm.dump.txt`

## 1. Contrato COM confirmado

TypeLib identifica interface `_ctrlCartela15`, IID `{0D7A3EF8-674C-48E1-92BC-B3656FEFDD0E}`.

| Membro | Contrato |
|---|---|
| `Inicializa` | 6 × Optional ByRef Variant |
| `TrocaCores` | 8 × Optional ByRef Variant |
| `NumerosCartela` | ByRef SAFEARRAY(BSTR), Integer, Optional ByRef BSTR |
| `Sorteado` | Long |
| Propriedades de cor | OLE_COLOR / Long |

O chamador do formulário passa a `NumerosCartela` três argumentos: array de 15 BSTRs, máscara Integer e identificador/título opcional.

## 2. Estrutura visual reconstruída

O artefato `ctrlCartela15.reconstruido.ctl` representa 15 posições como três grupos de cinco:
- grupo 1: índices 11–15;
- grupo 2: índices 21–25;
- grupo 3: índices 31–35.

A reconstrução visual apresenta três fileiras de cinco células. A TypeLib e o código nativo confirmam 15 posições e processamento em três grupos de cinco. A geometria exata e a equivalência pixel a pixel não foram certificadas em execução dinâmica.

## 3. Máscara e marcação

O método `Sorteado(Long)` recebe uma máscara de bits/posições. O corpo nativo percorre os três grupos de cinco, reiniciando o contador de marcações em cada grupo.

Quando quatro ou cinco posições de um grupo estão marcadas:
- posições sorteadas recebem cores de estado sorteado;
- posições restantes do mesmo grupo recebem cores `CorArmado`.

**Interpretação segura:** é comportamento visual de destaque de um grupo quase completo. Não é prova de que quatro números numa linha já constituam vitória, nem revela regra de prêmio.

## 4. O que a evidência não determina

- Faixa numérica permitida para cada posição.
- Como os 15 números são gerados e distribuídos.
- Se existe restrição de repetição entre cartelas distintas.
- Se a cartela tem séries/colunas semânticas além dos três grupos visuais.
- Se os grupos de cinco correspondem aos padrões vencedores.
- Se linha é o primeiro padrão e bingo o segundo em todas as modalidades.
- Regras de empate, múltiplos ganhadores e encerramento.

A página ASP `Jogo_Ganhador.asp` mostra `Cd_Jogada=10` como Linha e `Cd_Jogada=11` como Bingo em um subsistema. Esse dado deve ser conciliado com o catálogo `CadJogada` e demais aplicações.

## 5. Decisão de produto recomendada

Para a primeira modalidade compatível com o legado, adotar provisoriamente um template de 15 posições organizadas em três grupos de cinco **somente como protótipo de domínio**, sem liberar geração ou validação até:
1. obter regra de distribuição dos números por posição;
2. recuperar/confirmar a lógica de geração da cartela;
3. reconciliar `CadJogada`, `GanhadoresRodada` e as rotinas de marcação;
4. aprovar padrões, empate e encerramento.

O novo modelo deve armazenar posições normalizadas (`card_cells`), não colunas fixas `Bola01..Bola16` do legado.

## 6. Estado

- 15 posições no contrato COM: **CONFIRMADO**.
- Três grupos de cinco na lógica de máscara: **CONFIRMADO**.
- Layout visual de três fileiras de cinco na reconstrução do OCX: **EVIDÊNCIA RECONSTRUÍDA; equivalência dinâmica pendente**.
- Regra vencedora de quatro posições: **NÃO CONFIRMADA**.
- Distribuição/faixas por posição: **PENDENTE**.
- Geração de cartelas online: **NÃO IMPLEMENTADA**.
