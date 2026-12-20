# Contrato HTTP: revisão de questões e uso de IA (#15)

Todos os endpoints exigem `[Authorize(Roles = "Admin,Backoffice")]` (FR-026). Erros seguem
Problem Details (`application/problem+json`) com `code` e `traceId`, gerados por
`ApiProblem` (textos em inglês; o Backoffice traduz pelo `code`). JSON em camelCase.

Controllers novos (finos, só traduzem HTTP ↔ command/query):
- `Web/Estudaki.Api/Controllers/Backoffice/QuestionReviewsController.cs` (rotas `api/questions/...`);
- `Web/Estudaki.Api/Controllers/Backoffice/AiConsultationsController.cs` (rotas `api/ai/consultations/...`).

---

## 1. Revisar um edital

`POST /api/questions/reviews`

```json
{ "publicNoticeId": "665f…", "dryRun": false }
```

- `dryRun: true` não cria nada: só devolve as contagens para o diálogo de confirmação (FR-001a).
- Cria uma marca `Pending` por questão sem revisão em andamento e publica um
  `AiConsultationRequested` por marca, sem esperar a IA (FR-003).

`202 Accepted` (ou `200 OK` quando `dryRun`):

```json
{ "total": 30, "sent": 26, "skippedInProgress": 4, "failedToSend": 0 }
```

| Status | `code` | Quando |
|---|---|---|
| 400 | `validation.failed` | `publicNoticeId` ausente ou inválido |
| 404 | `public_notice.not_found` | Edital inexistente |

Edital sem questões → `202` com tudo zerado.

## 2. Revisar uma questão

`POST /api/questions/{questionId}/reviews`, sem corpo.

`202 Accepted`:

```json
{ "reviewId": "0193…", "status": "Pending" }
```

Se a publicação falhar, a resposta continua `202`, mas com `status: "Failed"` (a marca fica com
`publish_failed`).

| Status | `code` | Quando |
|---|---|---|
| 404 | `question.not_found` | Questão inexistente |
| 409 | `question_review.already_in_progress` | Já há revisão `Pending`/`AwaitingDecision` (FR-004) |

## 3. Andamento do edital

`GET /api/questions/reviews?publicNoticeId={id}`

`200 OK`:

```json
{
  "counts": { "pending": 3, "failed": 1, "awaitingDecision": 10, "decided": 12, "none": 4 },
  "questions": [
    { "questionId": "…", "questionNumber": 12, "latestReviewId": "0193…", "status": "AwaitingDecision", "error": null },
    { "questionId": "…", "questionNumber": null, "latestReviewId": null, "status": "None", "error": null }
  ]
}
```

`status` ∈ `None | Pending | Failed | AwaitingDecision | Decided` (revisão mais recente de cada questão).
`questionNumber`: número da questão na prova do edital; `null` quando ainda não definido (0).
`error` ∈ `publish_failed | timeout | provider_error | invalid_response | prompt_not_found | null`.

| Status | `code` |
|---|---|
| 404 | `public_notice.not_found` |

## 4. Histórico de uma questão

`GET /api/questions/{questionId}/reviews`

`200 OK`: lista, da mais recente para a mais antiga (FR-023):

```json
[
  { "reviewId": "…", "status": "Decided", "error": null,
    "requestedBy": "…", "requestedAt": "…", "completedAt": "…", "decidedAt": "…",
    "acceptedCount": 2, "rejectedCount": 1, "partiallyAcceptedCount": 1 }
]
```

| Status | `code` |
|---|---|
| 404 | `question.not_found` |

### 4a. Observações de uma questão

`GET /api/questions/{questionId}/review-notes`

`200 OK`: observações da questão e dos seus textos de apoio, da mais recente para a mais antiga
(FR-037). Sem edição nem exclusão nesta entrega.

```json
[
  { "id": "…", "field": "alternative:E", "targetType": "Question",
    "removed": "o ", "inserted": "", "contextBefore": "esforços com os ", "contextAfter": "países da União",
    "note": "Está assim no caderno oficial.", "reviewId": "…",
    "createdBy": "…", "createdAt": "…" }
]
```

| Status | `code` |
|---|---|
| 404 | `question.not_found` |

## 5. Detalhe da revisão

`GET /api/questions/reviews/{reviewId}`

Lê o registro no S3 e monta os itens pela comparação (FR-013), já com o estado `Outdated`
calculado (FR-017), as mudanças de cada item (FR-013a) e as escondidas por observação (FR-036).

`200 OK`:

```json
{
  "reviewId": "…", "questionId": "…", "publicNoticeId": "…",
  "status": "AwaitingDecision", "error": null,
  "requestedBy": "…", "requestedAt": "…", "completedAt": "…", "decidedAt": null,
  "summary": "…",
  "defects": [ { "type": "Erro de OCR", "description": "…", "severity": "Média" } ],
  "items": [
    { "field": "alternative:E", "kind": "Alternative",
      "before": "… com os o países … da UniãoEuropéia.", "after": "… com os países … da União Européia.",
      "state": "Pending", "typographyOnly": false, "supportUsageCount": null,
      "decidedBy": null, "decidedAt": null,
      "changes": [
        { "id": "c1a2", "removed": "o ", "inserted": "", "start": 31,
          "contextBefore": "esforços com os ", "contextAfter": "países da União",
          "labels": [], "decision": null },
        { "id": "9f03", "removed": "UniãoEuropéia", "inserted": "União Européia", "start": 118,
          "contextBefore": "fora da ", "contextAfter": ".", "labels": [], "decision": null }
      ],
      "hiddenChanges": [] },
    { "field": "statement", "kind": "Statement", "before": "…", "after": "…",
      "state": "Pending", "typographyOnly": true, "supportUsageCount": null,
      "decidedBy": null, "decidedAt": null,
      "changes": [ { "id": "07bd", "removed": "”", "inserted": "\"", "start": 210,
                     "contextBefore": "Está Doente", "contextAfter": ", as mais",
                     "labels": ["curly-quote>straight-quote"], "decision": null } ],
      "hiddenChanges": [ { "removed": "o ", "inserted": "", "note": "Está assim no caderno oficial." } ] },
    { "field": "support:66a1…", "kind": "Support", "before": "…", "after": "…",
      "state": "Outdated", "supportUsageCount": 3, "decidedBy": null, "decidedAt": null },
    { "field": "subAreas", "kind": "SubAreas", "before": ["A","B"], "after": ["A","B","C"],
      "state": "Accepted", "supportUsageCount": null, "decidedBy": "…", "decidedAt": "…" }
  ]
}
```

- `before`/`after` são string ou, para `subAreas`, array de strings. Imagens aparecem como `[imagem]`.
- `changes`: mudanças visíveis, na ordem do texto; o destaque da tela vem daqui (FR-014). Para
  `mainArea`/`subAreas`, uma mudança só com o valor inteiro (`subAreas` ordenadas e unidas por `, `).
- `labels`: códigos de caracteres parecidos (FR-014a), traduzidos no Backoffice
  (ex.: `curly-quote>straight-quote` → "aspas curvas → aspas retas").
- `hiddenChanges`: sugestões repetidas escondidas por observação (FR-036); só para exibição.
- `state` pode ser também `PartiallyAccepted`.
- Para `Pending` e `Failed` (sem registro), `items`, `defects` e `summary` vêm vazios.

| Status | `code` | Quando |
|---|---|---|
| 404 | `question_review.not_found` | Revisão inexistente |
| 404 | `question.not_found` | Questão excluída (edge case) |
| 502 | `question_review.record_unavailable` | Registro do S3 não pôde ser lido |

## 6. Decidir um item

`POST /api/questions/reviews/{reviewId}/decisions`

```json
{
  "field": "alternative:E",
  "changes": [
    { "changeId": "c1a2", "decision": "Rejected", "note": "Está assim no caderno oficial." },
    { "changeId": "9f03", "decision": "Accepted" }
  ]
}
```

Um item por chamada, com **todas** as suas mudanças visíveis decididas (FR-016); não há
"aceitar/recusar tudo". `note` (1–500 caracteres) só em `Rejected` e cria uma observação
(FR-034). As mudanças aceitas são aplicadas juntas sobre o valor original, numa única gravação,
pelas mesmas regras da edição normal (FR-016a, FR-018); nenhuma aceita ⇒ a questão não muda.
Texto de apoio é aplicado no texto compartilhado. A checagem de desatualizado (FR-017) vale
quando houver ao menos uma mudança aceita.

`200 OK`: o detalhe atualizado da revisão (mesmo corpo do item 5).

| Status | `code` | Quando |
|---|---|---|
| 400 | `validation.failed` | `field` ou `decision` inválidos; `note` vazia, longa demais ou em mudança aceita |
| 400 | `question_review.changes_mismatch` | Lista de mudanças incompleta, com id desconhecido ou repetido |
| 404 | `question_review.not_found` | |
| 404 | `question_review.item_not_found` | `field` não está entre os itens |
| 404 | `question.not_found` | Questão ou texto de apoio excluído |
| 409 | `question_review.not_awaiting_decision` | Revisão não está em `AwaitingDecision` |
| 409 | `question_review.item_already_decided` | Item já decidido (inclusive concorrência) |
| 409 | `question_review.item_outdated` | `Accepted` com valor atual ≠ original (FR-017) |
| 422 | `question_review.invalid_classification` | Área/subáreas resultantes inválidas: nome vazio ou com mais de 120 caracteres (FR-018) |

## 7. Uso de IA

`GET /api/ai/consultations/usage?from=2026-12-01&to=2026-12-31&type=QuestionReview&model=gpt-…&reference=publicNotice:665f…`

- `from`/`to`: datas locais (America/Sao_Paulo), inclusivas, obrigatórias.
- `type`, `model`, `reference`: opcionais, igualdade exata.
- Conta só consultas `Completed` (tokens conhecidos) em `consultations`, e informa as
  `Failed` à parte.

`200 OK`:

```json
{
  "consultations": 120, "failed": 3, "inputTokens": 512340, "outputTokens": 140221,
  "byDay": [ { "date": "2026-12-19", "model": "gpt-…", "consultations": 30,
               "inputTokens": 120000, "outputTokens": 33000 } ],
  "byModel": [ { "model": "gpt-…", "consultations": 120,
                 "inputTokens": 512340, "outputTokens": 140221 } ],
  "models": ["gpt-…"]
}
```

`models` alimenta o filtro da tela. A referência por edital é montada pelo Backoffice
(`publicNotice:{id}`) a partir da lista de editais já existente (`GET /api/Exams`).

| Status | `code` | Quando |
|---|---|---|
| 400 | `ai_usage.invalid_period` | Período ausente, invertido ou maior que 366 dias |

---

## Mensagens em português no Backoffice (FR-027)

| `code` | Mensagem |
|---|---|
| `question_review.already_in_progress` | Esta questão já tem uma revisão em andamento. |
| `question_review.item_outdated` | A questão mudou desde a revisão; este item não pode mais ser aplicado. Você pode recusá-lo. |
| `question_review.item_already_decided` | Este item já foi decidido por outra pessoa. |
| `question_review.invalid_classification` | A classificação ficaria inválida: a área ou alguma subárea está vazia ou passa de 120 caracteres. |
| `question_review.not_awaiting_decision` | Esta revisão não está aguardando decisão. |
| `question_review.changes_mismatch` | As mudanças deste item mudaram. Recarregue a revisão e decida de novo. |
| `question_review.not_found` / `item_not_found` | Revisão ou item não encontrado. |
| `question_review.record_unavailable` | Não foi possível carregar o resultado da revisão. Tente de novo. |
| `question.not_found` | A questão não existe mais. |
| `public_notice.not_found` | Edital não encontrado. |
| `ai_usage.invalid_period` | Período inválido. Escolha até um ano. |
| *(sem tradução)* | Não foi possível concluir a operação. Tente de novo. |

Motivos de falha da revisão (campo `error`): `publish_failed` → "Não foi possível enviar o
pedido"; `timeout` → "Tempo esgotado"; `provider_error` → "Erro do provedor de IA";
`invalid_response` → "Resposta inválida da IA"; `prompt_not_found` → "Prompt de revisão não
cadastrado".
