# 048 — Detectar e unificar questões repetidas de um edital

**Issue**: #48 · **Branch**: `feat/48-unificar-questoes-repetidas`

## Resumo

Provas de um mesmo edital costumam repetir questões. No Backoffice, o botão **Unificar Questões**, no
bloco do edital, mostra as prováveis repetidas em grupos. A pessoa confere as diferenças, escolhe a
versão que fica e confirma. A mantida passa a valer para todas as provas do grupo, com o número de cada
uma, e as demais são excluídas.

Funciona para qualquer edital: não há regra por banca.

## Como usar

1. Abra o edital e clique em **Unificar Questões**. A análise começa em 90% de similaridade e aceita
   75%, 80%, 85%, 90% e 95%. Analisar não altera nada.
2. Escolha um grupo na tabela à esquerda; as questões dele aparecem à direita. As diferenças aparecem em relação à primeira questão ou, depois da escolha, à versão
   escolhida.
3. Confira o alerta de palavras que invertem o sentido (correta/incorreta, certo/errado,
   verdadeiro/falso, "exceto" e "não"). Ordem diferente das alternativas é só informação.
4. Retire do grupo o que não for repetido, escolha a versão e confirme. **A exclusão não pode ser
   desfeita.**
5. Ao lançar o gabarito, siga a ordem das alternativas da prova de origem, indicada na lista de
   questões e no editor.

**Questões publicadas**: a confirmação lista as que serão excluídas. A URL delas deixa de existir, sem
redirecionamento. É uma exceção ao princípio V da constituição, aprovada para a issue #48.

## Como a similaridade é calculada

- Compara enunciado e alternativas, sem acentos, maiúsculas, pontuação, espaços, formatação e imagens.
  Fórmulas entram pelo LaTeX. O gabarito não é comparado.
- Rodapés do caderno são descartados: sequências repetidas em três ou mais questões de uma prova e
  ausentes das outras provas.
- Coeficiente de Dice sobre trigramas. Todas as questões de um grupo atingem o nível entre si, e a
  similaridade exibida é a menor delas.
- Questões da mesma prova nunca ficam no mesmo grupo, salvo com o mesmo número (sobra de uma unificação
  interrompida).

Questões cuja diferença está só na imagem aparecem com 100%: confira as imagens antes de unificar.

## Endpoints

Papéis `Admin` ou `Backoffice`. Base: `/api/exams/{publicNoticeId}/duplicate-questions`.

| Endpoint | Uso |
|---|---|
| `GET /?minimumSimilarity=90` | grupos |
| `POST /comparison` | diferenças de um grupo; não altera nada |
| `POST /unification` | unifica um grupo |

Formatos e códigos de erro: [`contracts/api.md`](../../../specs/048-unificar-questoes-repetidas/contracts/api.md).

## Falha parcial

Não há transação no MongoDB. O comando valida tudo, grava os vínculos na mantida e só depois exclui as
demais. Se uma exclusão falhar, nenhuma prova perde a questão, e a resposta é
`question_unification.incomplete` com os ids que sobraram. **Tentar de novo** conclui; se o modal for
fechado, as sobras voltam a aparecer agrupadas na próxima análise.

As unificações são processadas uma por vez, com um bloqueio em memória que vale para uma única
instância da API. Com mais de uma, é preciso trocá-lo por um bloqueio distribuído.

## Vínculos em dobro

Parte das questões da base tem o mesmo vínculo com a prova gravado duas vezes (visto em São José do Rio
Preto e no CNU 2). A tela mostra cada prova uma vez, e a unificação grava cada vínculo uma só vez na
mantida. As questões não unificadas continuam como estão.

## Configuração e banco

Nenhuma configuração, migration ou biblioteca nova. A única escrita é na coleção `questions`: o campo
`Exams` da mantida e a exclusão das demais.

Cada unificação registra em log o edital, a mantida, as excluídas e o id de quem fez, sem conteúdo de
questão.

## Medições

Em 31/12/2026, na base de teste, comparando com um levantamento independente (distância de edição, sem
código da feature). Dados em
[`calibration/`](../../../specs/048-unificar-questoes-repetidas/calibration/README.md).

| Edital | Nível | Grupos | Repetidas encontradas | Tempo, com o banco |
|---|---|---|---|---|
| São José do Rio Preto 01/2025 (1.853 questões) | 90% | 54 | 672 de 673 (99,8%) | 2,5 s |
| Vunesp 146-2025 (301 questões) | 90% | 19 | 19 de 20 pares (95%) | 0,3 s |
| CNU 2 (541 questões) | 75% a 95% | 0 | nenhuma repetida | até 1,1 s |

- Em 90%, nenhum grupo indevido e nenhum grupo dividido em dois.
- As duas repetidas perdidas têm texto de outra questão colado na última alternativa, por erro de extração.
- Em 75%, o edital Vunesp mostra um grupo falso (79%), causado pelo mesmo tipo de erro: a proposta de
  redação foi colada nas duas questões. Abaixo de 90%, confira com mais cuidado.
- **Falta medir** um edital de outra banca com repetidas. Os da base com mais de uma prova são da Vunesp,
  o CNU 2 e o ENEM, e nenhum grupo apareceu nas edições de 2017 e 2023 do ENEM.
