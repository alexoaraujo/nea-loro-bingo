# Evidências de cartela, sorteio e padrões — descoberta da Fase 01

Data: 19/12/2026  
Escopo: leitura estática de fontes e documentos recuperados nos repositórios legados.  
Estado: **EVIDÊNCIA DOCUMENTAL; NÃO É IMPLEMENTAÇÃO NEM CERTIFICAÇÃO DE EQUIVALÊNCIA**.

## 1. Fontes examinadas

- [Reconstrução de SortearTodasBolas](https://github.com/alexoaraujo/sorteio/blob/decompiler/decompiler/03_PSEUDOCODIGO/SortearTodasBolas.md)
- [Reconstrução VB6 da permutação](https://github.com/alexoaraujo/sorteio/blob/decompiler/decompiler/02_CODIGO_RECUPERADO/basSORTEIO.reconstrucao.bas)
- [TypeLib ctrlCartela15](https://github.com/alexoaraujo/sorteio/blob/decompiler/decompiler/02_CODIGO_RECUPERADO/COM/ctrlCartela15.typelib.md)
- [Desmontagem de NumerosCartela](https://github.com/alexoaraujo/sorteio/blob/decompiler/decompiler/08_DESASSEMBLY/ctrlCartela15.NumerosCartela.asm.dump.txt)
- [Desmontagem de Sorteado](https://github.com/alexoaraujo/sorteio/blob/decompiler/decompiler/08_DESASSEMBLY/ctrlCartela15.Sorteado.asm.dump.txt)
- [Fluxo ADO e BolasRodada](https://github.com/alexoaraujo/sorteio/blob/decompiler/decompiler/11_SQL/BOLASRODADA_E_PROCEDURES.md)
- [Página ASP de ganhadores](https://github.com/alexoaraujo/loto/blob/main/lotogames/jogarbgo/Jogo_Ganhador.asp)
- [Página ASP de cartelas em jogo](https://github.com/alexoaraujo/loto/blob/main/lotogames/jogarbgo/Jogo_MostraCartelas.asp)

A leitura ocorreu pelo GitHub, em arquivos de código e documentação. Nenhuma conexão foi aberta a banco legado, ao projeto Neon sorteio ou ao clone dbBingo.

## 2. Sorteio de bolas — fatos confirmados estaticamente

1. O vetor de preparação contém os números de 1 a 90, convertidos para BSTR.
2. O código x86 chama `rtcRandomize` e `rtcRandomNext` sem argumento explícito.
3. O embaralhamento é Fisher–Yates descendente: índice de 90 até 1; `j = Fix(i * Rnd()) + 1`; troca do elemento atual pelo elemento escolhido.
4. O argumento aparente `10` nos símbolos do desmontador representa o tipo `VT_ERROR` do argumento opcional omitido, não uma semente numérica 10.
5. A sequência preparada em memória é consumida por outra rotina. O consumidor incrementa o cursor, lê a posição da sequência e chama o vínculo ADO configurado para `sp_SORTEIO`.
6. O vínculo `sp_SORTEIO` possui três parâmetros de entrada e quatro de saída no contrato ADO recuperado. O corpo T-SQL não foi recuperado.

**Limite:** o auxiliar VB6 reconstruído não foi compilado nem testado em execução e não deve ser usado como motor do NEA. `Randomize/Rnd` não atende ao requisito de aleatoriedade criptograficamente segura do novo motor. O NEA deverá usar CSPRNG, transação e persistência do evento antes da transmissão aos clientes.

## 3. Cartela — fatos confirmados e limite da geometria

1. A TypeLib de `ctrlCartela15.ocx` declara `NumerosCartela` com SAFEARRAY(BSTR) unidimensional de 15 posições, máscara Integer e BSTR opcional.
2. O controle também expõe `Sorteado(Long)`.
3. A desmontagem x86 de `NumerosCartela` percorre três blocos (deslocamentos 10, 20 e 30), com cinco posições por bloco. Isso sustenta a organização lógica em três grupos de cinco.
4. A página ASP `Jogo_MostraCartelas.asp` percorre `Bola01` até `Bola15` e apresenta quinze valores sequenciais. Ela não define, por si só, distribuição numérica por faixa ou coluna.
5. A reconstrução da cartela como três fileiras de cinco é coerente com o controle, mas a equivalência visual entre ActiveX, páginas ASP e a futura interface adaptável não está certificada.

**Decisão aprovada pelo produto:** 15 posições em três grupos de cinco.  
**Não aprovado/não descoberto:** distribuição dos valores 1..90 entre posições, ordenação, repetição entre cartelas, restrições por grupo, disposição visual final, células livres ou regra de unicidade global.

## 4. Marcações e realce — não confundir visual com apuração

O método `Sorteado(Long)` percorre a estrutura em grupos de cinco e aplica cores/estados visuais às posições. A documentação técnica registra que, quando quatro ou cinco posições do grupo estão marcadas, as restantes recebem o estado visual “armado”.

Esse é um comportamento visual do ActiveX. Não prova que quatro marcações sejam vitória, nem que o grupo de cinco seja um padrão vencedor. O novo produto deverá manter três conceitos separados:
- marcação automática: número sorteado presente na cartela;
- destaque/retorno visual: estado da interface;
- apuração: avaliação, no servidor, de padrões vencedores versionados.

## 5. Padrões Linha e Bingo — evidência limitada

A página `Jogo_Ganhador.asp` consulta registros de `Rodada_Jogadas` e, naquele contexto, apresenta `Cd_Jogada=10` como “Linha” e `Cd_Jogada=11` como “Bingo”.

Isso confirma rótulos em uma implementação web específica, mas não confirma:
- geometria do padrão Linha;
- se Linha significa grupo, fileira, coluna ou outra combinação;
- se há uma ou várias linhas válidas;
- se Bingo exige as 15 posições;
- se existem outros padrões/códigos;
- prioridade, coexistência ou progressão dos padrões;
- regra de empate, corte ou múltiplos ganhadores.

A consulta depende de `GanhadoresRodada`; a página exibe um resultado já registrado, não implementa a regra que determina o vencedor. O corpo de `sp_SORTEIO` e de outros procedimentos centrais não foi recuperado.

## 6. Risco relevante do legado

`Jogo_Ganhador.asp` concatena `ID_Rodada` e `Cd_Jogada`, recebidos pela cadeia de consulta, diretamente no SQL. Não houve exploração nem teste de segurança; o caso foi registrado como padrão inseguro de construção de consulta. O NEA deverá usar consultas parametrizadas, validação de entrada e autorização no servidor.

## 7. Decisões do NEA derivadas

| Identificador | Decisão | Situação |
|---|---|---|
| LEG-EVID-001 | Universo LOTO de 1 a 90 | Confirmado no legado e aprovado para o MVP |
| LEG-EVID-002 | 15 posições em 3 grupos de 5 | Confirmado no contrato do controle e aprovado pelo produto |
| LEG-EVID-003 | Gerador antigo usa VB6 Randomize/Rnd + Fisher–Yates | Confirmado estaticamente; não reutilizar |
| LEG-EVID-004 | Consumo por bola chama `sp_SORTEIO` | Confirmado no vínculo ADO; corpo SQL ausente |
| LEG-EVID-005 | `Sorteado(Long)` contém lógica de realce visual | Confirmado; não é regra de vitória |
| LEG-EVID-006 | ASP apresenta Linha/Bingo com códigos 10/11 | Confirmado somente como rótulo naquela página |
| LEG-EVID-007 | Distribuição e regras vencedoras completas | Não recuperadas; bloqueiam implementação de cartelas e apuração |

## 8. Descobertas ainda bloqueadas

- Especificação de geração de cartela, distribuição por posição e invariantes.
- Definição aprovada da geometria visual e dos nomes dos grupos.
- Catálogo de padrões com máscaras/posições exatas e exemplos positivos e negativos.
- Regra de progressão, coexistência e precedência dos padrões.
- Política de empate e prazo para reivindicação.
- Critério de encerramento da rodada, inclusive se não houver vencedor até a bola 90.
- Contrato de marcação manual autorizada e contestação.

## 9. Resultado

A descoberta confirma a permutação legada de 1 a 90, a estrutura lógica 3×5 do controle ActiveX, a separação entre realce visual e apuração e os rótulos Linha/Bingo em uma página ASP. A distribuição numérica e as regras vencedoras continuam sem evidência suficiente.

**A Fase 01 permanece PARCIAL. Nenhuma regra foi inventada, nenhuma migração foi aplicada e a produção permanece bloqueada.**
