# Contrato da API (#51)

Todos em `ExamsController`, com papel `Admin` ou `Backoffice`.

## `GET /api/exams/{publicNoticeId}/exams/{examId}/questions`

Cada item passa a ter `isReviewed` (`true` ou `false`). O resto não muda.

## `PATCH /api/exams/{publicNoticeId}/exams/{examId}/questions/{questionId}`

```json
{ "question": { "...": "como hoje" }, "reviewed": true }
```

- `reviewed`: `true` marca, `false` desmarca, `null` ou ausente mantém.
- `question.isReviewed` é ignorado.
- `question.isNullified` passa a ser gravado (antes era ignorado); `null` ou ausente mantém.
- `200`: `CommandResult`, como hoje.

## `POST /api/exams/{publicNoticeId}/exams/{examId}/questions`

Mesmo campo `reviewed`; só `true` cria a questão já revisada. `question.isNullified` também é gravado.

## Erros de `PATCH` e `POST` (mudança)

Antes, a recusa vinha como `200` com `success: false`. Agora é Problem Details, com `code` e `traceId`:

| Status | `code` | Quando |
|---|---|---|
| 400 | `validation.failed` | corpo inválido |
| 404 | `question.not_found` | a questão não existe (`PATCH`) |
| 404 | `exam.not_found` | a prova não existe no edital ou a questão não está nela |
| 404 | `public_notice.not_found` | o edital não existe (`POST`) |

Quando há erro, nada é gravado.

## Endpoints públicos

`GET` de `QuestionsController` MUST NOT conter `isReviewed`.
