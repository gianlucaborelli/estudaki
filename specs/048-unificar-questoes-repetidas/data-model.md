# Data Model: unificar questões repetidas (#48)

Sem coleção, tabela ou campo novo no banco. Tudo abaixo de "Resultados" existe só em memória.

## Entidades existentes

### Question (MongoDB `questions`)

| Campo | Uso na feature |
|---|---|
| `Id` | Identifica a versão mantida e as excluídas |
| `Type` | Só tipos iguais são comparados |
| `Statement` | Texto comparado; nunca alterado |
| `Choices` | Alternativas; ordem nunca alterada |
| `IsPublished` | Aviso de URL; a mantida conserva o seu |
| `Exams[]` | Único campo gravado, e só na mantida |

### Choice (alternativa)

| Campo | Uso na feature |
|---|---|
| `Explanation` | Texto comparado; nunca alterado |
| `IsCorrect` | Não lido |

### QuestionExam (vínculo com a prova)

`ExamId`, `PublicNoticeId`, `QuestionNumber` e os dados desnormalizados seguem para a mantida sem
mudança. `SourceExamId` preenchido marca a prova de origem; nos vínculos recebidos fica vazio.

## Resultados (não persistidos)

### DuplicateQuestionGroup

| Campo | Descrição |
|---|---|
| `Similarity` | Menor nota entre os pares, em % inteiro, arredondada para baixo |
| `Excerpt` | Início do enunciado, para reconhecer o grupo na lista |
| `Questions` | 2 ou mais, ordenadas por prova (ordem do edital) e número |
| `AlternativeOrderDiffers` | Informação |
| `InvertedMeaningWords` | Palavras do alerta; vazio = sem alerta |

Cada questão do grupo leva seu `contentHash` (research R11). Retirar uma questão na tela não recalcula
nenhum desses campos.

A comparação com o nível usa só inteiros; 89,9% vira 89 e não atinge 90%.

### QuestionComparison

Diferenças de uma questão em relação à referência: enunciado, pares de alternativas (letra na
referência e na questão, partes do texto) e imagens de cada campo.

## Regras da análise

- Nível: 75, 80, 85, 90 (padrão) ou 95.
- Todo par do grupo atinge o nível; cada questão aparece em no máximo um grupo.
- Duas questões que compartilham prova não ficam no mesmo grupo, salvo mesmo número (> 0) nela.
- Questões sem texto comparável ficam de fora.

## Regras da unificação

Validadas nesta ordem, antes de qualquer gravação:

1. Pedido válido: de 2 a 200 ids distintos, no formato correto, com a mantida entre eles.
2. Edital existe.
3. Todas as questões existem.
4. Todas têm ao menos um vínculo com o edital.
5. Nenhum par tem conflito de prova.
6. O `contentHash` de cada questão é igual ao conferido.
7. Toda publicada a excluir foi confirmada.

**Vínculos finais** = vínculos da mantida + os das demais, sem repetir a mesma prova com o mesmo
número (nem os que a mantida já tinha em dobro). Vínculos com outros editais são preservados.

## Transições

```text
grupo aberto → versão escolhida → confirmação → vínculos gravados → demais excluídas → concluído
                                      │                 │
                                      │                 └─ falha: sobra cópia; repetir com as restantes conclui
                                      └─ recusa ou erro de validação: nada muda
```

## Escritas novas no repositório

| Operação | Condição | Retorno |
|---|---|---|
| Gravar os vínculos da mantida | mesmas provas da leitura | se alterou |
| Excluir uma questão | mesmas provas da leitura | se excluiu |
