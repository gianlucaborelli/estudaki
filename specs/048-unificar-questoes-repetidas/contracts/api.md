# Contract: API

Base: `/api/exams/{publicNoticeId}/duplicate-questions`. Exige os papéis `Admin` ou `Backoffice`.
Erros em Problem Details, com `code` e `traceId`.

## GET `/` — grupos

Query: `minimumSimilarity` = `75`, `80`, `85`, `90` (padrão) ou `95`.

```json
{
  "minimumSimilarity": 90,
  "questionCount": 1853,
  "groups": [
    {
      "similarity": 97,
      "excerpt": "Assinale a alternativa correta sobre…",
      "alternativeOrderDiffers": true,
      "invertedMeaningWords": ["correta", "incorreta"],
      "questions": [
        {
          "questionId": "665f1f77bcf86cd799439011",
          "isPublished": false,
          "contentHash": "9f2c…",
          "exams": [{ "examId": "665f1f77bcf86cd799439012", "questionNumber": 5 }]
        }
      ]
    }
  ]
}
```

- `exams` traz só as provas deste edital; o nome da prova vem do edital já carregado na tela.
- `excerpt`: início do enunciado, com até 160 caracteres, em texto puro.
- Grupos em ordem decrescente de similaridade. Sem repetidas: `groups` vazio.
- `questionCount` é o total de questões do edital.

| Status | `code` |
|---|---|
| 400 | `validation.failed` |
| 404 | `public_notice.not_found` |

## POST `/comparison` — diferenças

Não altera nada; é POST por causa da quantidade de ids.

```json
{ "referenceQuestionId": "…011", "questionIds": ["…011", "…021"] }
```

Resposta 200:

```json
{
  "questions": [
    {
      "questionId": "…021",
      "contentHash": "41ab…",
      "statement": {
        "parts": [
          { "kind": "equal", "text": "Assinale a alternativa " },
          { "kind": "removed", "text": "correta" },
          { "kind": "inserted", "text": "incorreta" }
        ],
        "images": ["https://…/figura.png"]
      },
      "alternatives": [
        { "referenceOption": "A", "option": "C", "parts": [{ "kind": "equal", "text": "Brasília" }], "images": [] }
      ]
    }
  ]
}
```

- `removed` só existe na referência; `inserted`, só na questão. A própria referência vem só com `equal`.
- `option` ou `referenceOption` nulo: alternativa sem correspondente.
- `parts` é texto puro, com `[imagem]` no lugar de cada imagem.

Erros: os mesmos do POST `/unification`, exceto `content_changed`,
`published_not_confirmed`, `outdated` e `incomplete`.

## POST `/unification` — unificar

```json
{
  "keptQuestionId": "…011",
  "questions": [
    { "questionId": "…011", "contentHash": "9f2c…" },
    { "questionId": "…021", "contentHash": "41ab…" },
    { "questionId": "…031", "contentHash": "77de…" }
  ],
  "confirmedPublishedQuestionIds": []
}
```

Resposta 200: `{ "questionId": "…011", "examCount": 3, "removedCount": 2 }`

| Status | `code` | Situação | Alterou algo? |
|---|---|---|---|
| 400 | `validation.failed` | hash ausente, ids inválidos, repetidos, menos de 2, mais de 200 ou mantida fora da lista | não |
| 404 | `public_notice.not_found` | edital inexistente | não |
| 409 | `question_unification.question_missing` | alguma questão não existe mais | não |
| 409 | `question_unification.not_in_public_notice` | questão sem vínculo com o edital | não |
| 409 | `question_unification.same_exam` | questões diferentes da mesma prova | não |
| 409 | `question_unification.content_changed` | texto diferente do conferido; extensão `questionIds` | não |
| 409 | `question_unification.published_not_confirmed` | extensão `questionIds` lista as publicadas | não |
| 409 | `question_unification.outdated` | a mantida mudou de provas durante a operação | não |
| 500 | `question_unification.incomplete` | vínculos gravados, mas alguma cópia não foi excluída; extensão `questionIds` lista as restantes | sim; repetir com a mantida e só as restantes conclui |

## Mudança em contrato existente

`QuestionDto` ganha `sourceExamId` (string ou nulo), prova de origem da versão mantida, e `examCount`,
em quantas provas a questão aparece.
