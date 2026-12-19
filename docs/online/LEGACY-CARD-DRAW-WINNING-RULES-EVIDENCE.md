# Evidências de cartela, sorteio e padrões — Discovery Fase 01

Data: 2026-12-19  
Escopo: leitura estática de fontes/documentos recuperados nos repositórios legados.  
Estado: **EVIDÊNCIA DOCUMENTAL; NÃO É IMPLEMENTAÇÃO NEM CERTIFICAÇÃO DE EQUIVALÊNCIA**.

## 1. Fontes examinadas

- [Reconstrução SortearTodasBolas](https://github.com/alexoaraujo/sorteio/blob/decompiler/decompiler/03_PSEUDOCODIGO/SortearTodasBolas.md)
- [Reconstrução VB6 da permutação](https://github.com/alexoaraujo/sorteio/blob/decompiler/decompiler/02_CODIGO_RECUPERADO/basSORTEIO.reconstrucao.bas)
- [TypeLib ctrlCartela15](https://github.com/alexoaraujo/sorteio/blob/decompiler/decompiler/02_CODIGO_RECUPERADO/COM/ctrlCartela15.typelib.md)
- [Dump NumerosCartela](https://github.com/alexoaraujo/sorteio/blob/decompiler/decompiler/08_DESASSEMBLY/ctrlCartela15.NumerosCartela.asm.dump.txt)
- [Dump Sorteado](https://github.com/alexoaraujo/sorteio/blob/decompiler/decompiler/08_DESASSEMBLY/ctrlCartela15.Sorteado.asm.dump.txt)
- [Fluxo ADO e BolasRodada](https://github.com/alexoaraujo/sorteio/blob/decompiler/decompiler/11_SQL/BOLASRODADA_E_PROCEDURES.md)
- [Página ASP de ganhadores](https://github.com/alexoaraujo/loto/blob/main/lotogames/jogarbgo/Jogo_Ganhador.asp)
- [Página ASP de cartelas em jogo](https://github.com/alexoaraujo/loto/blob/main/lotogames/jogarbgo/Jogo_MostraCartelas.asp)

A leitura foi feita por GitHub em arquivos de código e documentação. Nenhuma conexão foi aberta a banco legado, ao projeto Neon sorteio ou ao clone dbBingo.

## 2. Sorteio de bolas — fatos confirmados estaticamente

1. O vetor de preparação contém os números 1 a 90, convertidos para BSTR.
2. O código x86 chama `rtcRandomize` e `rtcRandomNext` sem argumento explícito.
3. O embaralhamento é Fisher–Yates descendente: índice de 90 até 1; `j = Fix(i * Rnd()) + 1`; troca do elemento atual pelo elemento escolhido.
4. O argumento aparente `10` nos exports do decompilador representa o VARTYPE `VT_ERROR` do argumento opcional omitido, não uma seed numérica 10.
5. A sequência preparada em memória é consumida por rotina separada. O consumidor incrementa o cursor, lê a posição da sequência e chama binder ADO configurado para `sp_SORTEIO`.
6. O binder `sp_SORTEIO` possui 3 parâmetros Input e 4 Output no contrato ADO recuperado. O corpo T-SQL não foi recuperado.

**Limite:** o helper VB6 reconstruído não foi compilado nem testado em runtime e não deve ser usado como motor de sorteio do NEA. `Randomize/Rnd` não atende ao requisito do novo motor por CSPRNG. Para o NEA, usar CSPRNG, transação e persistência do evento antes do broadcast.

## 3. Cartela — fatos confirmados e limite da geometria

1. A TypeLib de `ctrlCartela15.ocx` declara `NumerosCartela` com SAFEARRAY(BSTR) unidimensional de 15 posições, máscara Integer e BSTR opcional.
2. O controle também expõe `Sorteado(Long)`.
3. O dump x86 de `NumerosCartela` percorre três blocos (offsets 10, 20 e 30) com cinco posições por bloco. Isso sustenta a organização lógica em três grupos de cinco.
4. A página ASP `Jogo_MostraCartelas.asp` percorre `Bola01` até `Bola15` e apresenta quinze valores sequenciais. Ela não define, por si, distribuição numérica por faixa/coluna.
5. A reconstrução da cartela como três fileiras de cinco é uma leitura coerente do controle, mas a equivalência visual entre ActiveX, páginas ASP e o futuro layout responsivo não está certificada.

**Decisão aprovada do produto:** 15 posições em três grupos de cinco.  
**Não aprovado/descoberto:** distribuição dos valores 1..90 entre posições, ordenação, repetição entre cartelas, restrições por grupo, disposição visual final, células livres ou regra de unicidade global.

## 4. Marcações e realce — não confundir visual com apuração

O método `Sorteado(Long)` percorre a estrutura em grupos de cinco e aplica cores/estado visual às posições. A documentação técnica do TypeLib registra que, quando quatro ou cinco posições do grupo estão marcadas, as restantes recebem estado visual de “armado”.

Isso é comportamento visual do ActiveX. Não prova que quatro marcas sejam vitória, nem que o grupo de cinco seja um padrão vencedor. O novo produto deve manter três conceitos separados:
- marcação automática: número sorteado presente na cartela;
- destaque/feedback visual: estado de interface;
- apuração: avaliação no servidor de padrões vencedores versionados.

## 5. Padrões Linha e Bingo — evidência limitada

A página `Jogo_Ganhador.asp` seleciona registros de `Rodada_Jogadas` e, no contexto daquela página, apresenta `Cd_Jogada=10` como “Linha” e demais códigos como “Bingo”; o padrão 11 é explicitamente tratado como Bingo em outro trecho.

Isso confirma rótulos em uma implementação web específica, não:
- a geometria do padrão Linha;
- se Linha significa qualquer grupo, fileira, coluna ou outra combinação;
- se há uma ou várias linhas válidas;
- se Bingo exige as 15 posições;
- se existem outros padrões/códigos;
- a prioridade, coexistência ou progressão dos padrões;
- a regra de empate, corte ou múltiplos ganhadores.

A consulta depende de `GanhadoresRodada`; a página exibe resultado já registrado, não implementa a regra que determina o vencedor. O corpo de `sp_SORTEIO` e demais procedures centrais não foi recuperado.

## 6. Risco legado relevante

`Jogo_Ganhador.asp` concatena `ID_Rodada` e `Cd_Jogada` da query string no SQL. Não houve exploração nem teste de segurança; registrar como padrão inseguro de construção de consulta. O NEA deverá usar parâmetros SQL, validação de entrada e autorização no servidor.

## 7. Decisões do NEA derivadas

| ID | Decisão | Estado |
|---|---|---|
| LEG-EVID-001 | Universo do jogo LOTO 90: 1..90 | Confirmado no legado e aprovado para MVP |
| LEG-EVID-002 | 15 posições organizadas em 3 grupos de 5 | Confirmado no contrato do controle e aprovado pelo produto |
| LEG-EVID-003 | Gerador legado usa VB6 Randomize/Rnd + Fisher–Yates | Confirmado estaticamente; não reutilizar |
| LEG-EVID-004 | Consumo por bola chama `sp_SORTEIO` | Confirmado no binder ADO; corpo SQL ausente |
| LEG-EVID-005 | `Sorteado(Long)` contém lógica de realce visual | Confirmado; não é regra de vitória |
| LEG-EVID-006 | ASP apresenta Linha/Bingo com códigos 10/11 | Confirmado apenas como rótulo naquela página |
| LEG-EVID-007 | Distribuição e regras vencedoras completas | Não recuperadas; bloqueiam implementação de cartelas/apuração |

## 8. Requisitos de descoberta ainda bloqueados

- Especificação de geração de cartela, distribuição por posição e invariantes.
- Definição aprovada de geometria visual e nomenclatura dos grupos.
- Catálogo de padrões com máscaras/posições exatas e exemplos positivos/negativos.
- Regra de progressão, coexistência e precedência dos padrões.
- Política de empate e janela de reivindicação.
- Critério de encerramento de rodada, inclusive quando não há vencedor até a bola 90.
- Contrato de marcação manual autorizada e contestação.

## 9. Resultado

O discovery agora confirma a permutação legada 1..90, a estrutura lógica 3×5 do controle ActiveX, a separação entre realce visual e apuração, e os rótulos Linha/Bingo em uma página ASP. A distribuição numérica e as regras vencedoras continuam sem evidência suficiente. **Fase 01 permanece PARTIAL; nenhuma regra foi inventada, nenhuma migration foi aplicada e Production permanece HOLD.**
