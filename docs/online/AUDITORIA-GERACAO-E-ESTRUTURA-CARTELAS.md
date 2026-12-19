# AUD-01 — Auditoria da estrutura, geração e identidade das cartelas

Data: 19/12/2026  
Projeto: NEA Loto Bingo Online  
Branch: `platform/online-foundation`  
Idioma: português do Brasil  
Estado: **AUDITORIA DOCUMENTAL CONCLUÍDA; EQUIVALÊNCIA DO GERADOR E DISTRIBUIÇÃO NUMÉRICA PENDENTES**

## 1. Objetivo

Consolidar as evidências recuperadas sobre a cartela legada e estabelecer o contrato seguro para a evolução do gerador online, sem converter hipóteses de distribuição em regras oficiais.

## 2. Decisões e fatos confirmados

| Item | Evidência/decisão | Estado |
|---|---|---|
| Modalidade do MVP | LOTO de 90 bolas, universo 1–90 | Aprovado |
| Quantidade de posições | 15 posições | Confirmado pela TypeLib `ctrlCartela15` |
| Organização lógica | 3 grupos de 5 posições | Confirmado pela desmontagem de `NumerosCartela` e reconstrução do controle |
| Identidade da cartela | Cartela deve ter identificador próprio e vínculo explícito à rodada | Requisito aprovado |
| Marcação | Automática, derivada das bolas sorteadas | Regra funcional documentada |
| Autoridade | Servidor valida participação, marcação e resultado | Decisão de arquitetura |
| Apresentações | O produto prevê as opções 3x5 e 3x9 | Requisito de produto; equivalência visual com o legado ainda não certificada |

## 3. Evidências do controle legado

A interface COM `_ctrlCartela15` declara:

- `NumerosCartela`: SAFEARRAY(BSTR) com 15 posições, máscara Integer e identificador/título opcional;
- `Sorteado(Long)`: recebe uma máscara de posições;
- propriedades de cor para representação visual.

A desmontagem percorre três blocos de cinco posições. A reconstrução visual do controle representa três fileiras de cinco células. O método `Sorteado` realça posições e pode aplicar estado visual “armado” quando quatro ou cinco posições do grupo estão marcadas.

**Limite:** realce “armado” não é prova de vitória. A evidência não determina distribuição numérica por posição, ordenação, geração, repetição entre cartelas, nem padrão vencedor.

Referências internas:
- `docs/online/EVIDENCIAS-LEGADAS-CONTROLE-CARTELA.md`
- `docs/online/EVIDENCIAS-LEGADAS-CARTELA-SORTEIO-APURACAO.md`
- Repositório legado `alexoaraujo/sorteio`, branch `decompiler`, revisão indicada nos documentos acima.

## 4. Confronto com o gerador online existente

A documentação do servidor informa que há gerador tradicional 3x9, com cinco números por linha, faixas por coluna e CSPRNG, além de uma apresentação compacta 3x5.

Esse comportamento é uma implementação online existente, mas **não está comprovado como reprodução do algoritmo de geração legado**. As faixas tradicionais 1–9, 10–19, ..., 80–90 não podem ser atribuídas ao controle legado apenas pela estrutura COM de 15 posições.

A auditoria de código deve verificar:
1. como o gerador distribui os 15 números;
2. como cada posição recebe grupo, linha e coluna;
3. se a projeção 3x5 preserva exatamente os mesmos 15 valores e a mesma identidade;
4. se a apresentação 3x9 não introduz ou descarta posições;
5. se a regra estatística e os limites estão testados;
6. se a geração é executada exclusivamente no servidor;
7. se o resultado persistido é imutável após distribuição.

Até essa revisão, a implementação 3x9/3x5 deve ser tratada como **política de produto implementada, não equivalência certificada ao legado**.

## 5. Invariantes que podem ser testados agora

- Exatamente 15 posições por cartela.
- Índices de posição únicos e completos, de 1 a 15.
- Cada posição pertence a exatamente um dos três grupos de cinco.
- Valores inteiros entre 1 e 90.
- Nenhum número repetido dentro da mesma cartela.
- Identificador público único e não sequencial/previsível.
- Cartela vinculada explicitamente a jogador e rodada antes de concorrer.
- Cartela distribuída não pode ser silenciosamente substituída.
- Marcação calculada a partir da cartela e dos eventos oficiais persistidos.
- Cliente não pode alterar números, grupo, posição, participação ou resultado.

**Não fixar como invariante legado:** faixas por coluna, ordenação, distribuição estatística, unicidade global entre cartelas ou semântica vencedora dos grupos.

## 6. Distribuição e unicidade

A documentação histórica menciona uma série de 24.000 cartelas diferentes. Isso não prova que o universo completo de cartelas válidas seja exatamente 24.000 combinações, nem que a série seja gerada por permutação, catálogo fixo ou algoritmo específico.

Requisitos seguros para o novo sistema:
- evitar duplicidade de identificador;
- impedir duplicidade de posição dentro da cartela;
- validar a estrutura antes de persistir;
- registrar versão do algoritmo e da regra;
- persistir antes de distribuir;
- manter histórico de atribuição;
- tratar colisões com restrição transacional e nova tentativa limitada;
- não exigir unicidade global de conteúdo até decisão formal sobre a série.

## 7. Separação entre apresentação, marcação e apuração

1. **Apresentação:** 3x5 e 3x9 são formatos de visualização do produto.
2. **Marcação:** indica que uma posição contém número já extraído oficialmente.
3. **Realce visual:** cores e destaques não concedem vitória.
4. **Apuração:** somente o servidor avalia padrões versionados e aprovados.

O comportamento de quatro ou cinco posições realçadas no ActiveX não pode ser convertido em regra de vitória.

## 8. Regras de premiação — bloqueio relacionado

Há divergência documentada nos códigos legados 10 e 11:
- catálogo recuperado do VB6: Quina e Loto;
- página ASP específica: Linha e Bingo.

Os códigos não devem ser reutilizados como identificadores de padrões no NEA. A documentação de reconciliação permanece a referência:
`docs/online/RECONCILIACAO-CATALOGO-JOGADAS-E-APURACAO.md`.

O padrão de apuração implementado no MVP precisa ser tratado como regra de produto versionada, não como equivalência comprovada ao legado, até que a reconciliação e a homologação funcional sejam concluídas.

## 9. Plano de testes AUD-01

| ID | Cenário | Resultado esperado |
|---|---|---|
| CARD-001 | Gerar cartela | 15 posições válidas |
| CARD-002 | Inspecionar grupos | 3 grupos com 5 posições cada |
| CARD-003 | Limites | Nenhum valor fora de 1–90 |
| CARD-004 | Duplicidade interna | Cartela inválida é rejeitada |
| CARD-005 | Índices | Nenhuma posição duplicada ou ausente |
| CARD-006 | Projeção 3x5/3x9 | Mesmos 15 valores e identidade |
| CARD-007 | Persistência | Cartela recuperada idêntica após reinício |
| CARD-008 | Atribuição | Vínculo jogador/rodada explícito |
| CARD-009 | Imutabilidade | Alteração após distribuição é rejeitada |
| CARD-010 | Marcação | Derivada apenas de bolas persistidas |
| CARD-011 | Adulteração | API rejeita números/grupos enviados pelo cliente |
| CARD-012 | Concorrência | Colisão de identificador não gera duplicidade |

Nenhum caso acima é declarado aprovado por este documento. Resultados devem ser associados a uma execução de CI identificável.

## 10. Pendências para fechar a equivalência

- [ ] Revisar diretamente as classes do gerador e da cartela na branch.
- [ ] Verificar testes atuais e identificar lacunas para os 12 cenários.
- [ ] Documentar a transformação entre 3x5 e 3x9.
- [ ] Obter exemplos de cartelas legadas com dados sintéticos ou artefatos já recuperados.
- [ ] Recuperar a rotina completa que alimenta `NumerosCartela`.
- [ ] Determinar se a série de 24.000 é catálogo fechado, limite operacional ou descrição histórica.
- [ ] Aprovar formalmente distribuição, ordenação e política de repetição entre cartelas.
- [ ] Homologar visualmente em dispositivos reais.

## 11. Segurança e produção

- Não conectar ao SQL Server legado, ao Neon do projeto `sorteio` ou ao clone `dbbingo`.
- Não aplicar migrations ao Neon nesta atividade.
- Não habilitar compra, venda, créditos ou movimentações financeiras.
- Não ativar regras de premiação não homologadas.
- Não integrar a `main`.
- **PRODUCTION: HOLD.**

## 12. Resultado

A estrutura de 15 posições em três grupos de cinco está sustentada por evidência técnica do controle legado. A distribuição numérica e a geração específica da cartela não estão recuperadas. O gerador online e as duas apresentações já constam como implementados na documentação da branch, mas sua equivalência ao legado e a transformação visual precisam de revisão de código e testes.

**AUD-01 documental: concluída. AUD-01 de implementação/equivalência: em validação.**
