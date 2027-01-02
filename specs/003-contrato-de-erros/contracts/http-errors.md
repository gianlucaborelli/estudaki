# Contrato: erros da API

## Formato

```http
HTTP/1.1 400 Bad Request
Content-Type: application/problem+json
Content-Language: pt-BR
```

```json
{
  "type": "about:blank",
  "title": "Invalid request.",
  "status": 400,
  "detail": "Confira os campos informados.",
  "instance": "/api/contacts",
  "code": "validation.failed",
  "traceId": "2b4f553773c3941d814dce9093feb748",
  "errors": { "message": ["A mensagem deve ter pelo menos 10 caracteres."] }
}
```

- `errors` só existe em `validation.failed`. Chaves em camelCase, com o caminho do JSON (`question.examId`, `changes[0].decision`); `request` quando não há campo.
- `question_unification.*` mantém a extensão `questionIds`.
- `Retry-After` continua no 429.
- O formato não depende do `Accept`.
- Respostas de sucesso não mudam.

## Idioma

| `Accept-Language` | Resposta |
|---|---|
| `pt-BR` | `pt-BR` |
| ausente, inválido ou não suportado | `pt-BR` |
| vários, com pesos | o suportado de maior peso |

## Códigos existentes (não mudam)

| `code` | Status | `title` |
|---|---|---|
| `validation.failed` | 400 | Invalid request. |
| `auth.invalid_credentials` | 401 | Invalid credentials. |
| `auth.email_not_confirmed` | 403 | E-mail not confirmed. |
| `auth.locked_out` | 423 | Account temporarily locked. |
| `rate_limit.exceeded` | 429 | Too many requests. |
| `public_notice.not_found` | 404 | Public notice not found. |
| `exam.not_found` | 404 | Exam not found for the question. |
| `question.not_found` | 404 | Question not found. |
| `question_review.not_found` | 404 | Review not found. |
| `question_review.item_not_found` | 404 | Review item not found. |
| `question_review.already_in_progress` | 409 | The question already has a review in progress. |
| `question_review.not_awaiting_decision` | 409 | The review is not awaiting a decision. |
| `question_review.item_already_decided` | 409 | The item was already decided. |
| `question_review.item_outdated` | 409 | The question changed after the review. |
| `question_review.changes_mismatch` | 400 | The changes sent are not the changes of the item. |
| `question_review.invalid_classification` | 422 | The resulting classification has a blank or too long name. |
| `question_review.record_unavailable` | 502 | The review record could not be read. |
| `question_unification.question_missing` | 409 | Some question no longer exists. |
| `question_unification.not_in_public_notice` | 409 | Some question does not belong to the public notice. |
| `question_unification.same_exam` | 409 | The group has different questions of the same exam. |
| `question_unification.content_changed` | 409 | The text of some question changed after it was checked. |
| `question_unification.published_not_confirmed` | 409 | The removal of published questions was not confirmed. |
| `question_unification.outdated` | 409 | The kept question changed during the operation. |
| `question_unification.incomplete` | 500 | Some copies were not removed. |
| `ai_prompt.not_found` | 404 | Prompt not found. |
| `ai_prompt.version_not_found` | 404 | The version is not in the history of the prompt. |
| `ai_prompt.read_only` | 409 | The prompt is not used by the system and cannot be changed. |
| `ai_prompt.already_current` | 409 | The version is already in use. |
| `ai_prompt.conflict` | 409 | The prompt changed since it was loaded. |
| `ai_prompt_complement.title_taken` | 409 | The category already has a complement with this title. |
| `ai_prompt_complement.already_used` | 409 | The complement was already used and cannot be deleted. |
| `ai_prompt_complement.order_conflict` | 409 | The complements of the category changed since they were loaded. |
| `ai_usage.invalid_period` | 400 | The period is missing, inverted or longer than 366 days. |

## Códigos novos

| `code` | Status | `title` | Quando |
|---|---|---|---|
| `auth.required` | 401 | Authentication required. | sem sessão válida (antes 302 em parte das rotas) |
| `auth.forbidden` | 403 | Access denied. | sem permissão |
| `route.not_found` | 404 | Route not found. | rota inexistente |
| `request.invalid` | 400 | Malformed request. | corpo ilegível ou ausente, e outros 4xx sem código próprio |
| `request.method_not_allowed` | 405 | Method not allowed. | método não aceito |
| `request.too_large` | 413 | Request body too large. | corpo acima do limite |
| `request.unsupported_media_type` | 415 | Unsupported media type. | `Content-Type` não aceito |
| `server.error` | 500 | Internal server error. | exceção não tratada |
| `question_support.not_found` | 404 | Question support not found. | texto de apoio inexistente (antes 200) |
| `public_notice.not_published` | 409 | The public notice has not been published. | reenvio ao IndexNow de edital não publicado |
| `index_now.already_confirmed` | 409 | IndexNow has already confirmed the question. | questão já confirmada |
| `index_now.queue_unavailable` | 503 | The IndexNow queue is unavailable. | questão publicada, aviso não enfileirado |
| `storage.upload_failed` | 502 | The file could not be stored. | falha ao gravar o arquivo (antes 400) |
| `analytics.invalid_period` | 400 | The analytics period is invalid. | período inválido no painel |
| `area.not_found` | 404 | Area not found. | comando ainda sem endpoint |
| `question.not_in_exam` | 409 | The question is not associated with the exam. | comando ainda sem endpoint |
| `public_notice.unification_failed` | 500 | The public notices could not be unified. | comando ainda sem endpoint |
| `auth.registration_failed` | 400 | The user could not be registered. | comando ainda sem endpoint |

## Endpoints com mudança de status

| Endpoint | Antes | Depois |
|---|---|---|
| `POST`/`PATCH …/contents/questions-support` com falha | 200 | 400 ou 404 |
| `POST …/contents/images`, `POST …/contents/exam-files` com edital inexistente | 400 | 404 |
| os mesmos, com falha do armazenamento | 400 | 502 |
| `POST`/`PATCH` de questão ou de texto de apoio sem o conteúdo essencial (FR-030) | 200 | 400 |
| `POST /api/questions/{id}/issues` com questão inexistente | 400 | 404 |
| `POST /api/questions/{id}/issues` sem `description` | 400 | 200 |
| JSON inválido em `exams`, `contacts`, `identity`, `questions` | 500 | 400 |
| rota protegida sem sessão | 302 ou 401 | 401 |
