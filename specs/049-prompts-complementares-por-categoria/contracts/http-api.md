# Contrato HTTP: prompts complementares (#49)

Todos os endpoints exigem `Admin` ou `Backoffice`. Erros em Problem Details com `code`. Enums como texto, datas em UTC, chaves de `errors` com o nome do campo no JSON, como na [#42](../../042-gestao-de-prompts-de-ia/contracts/http-api.md).

`{name}`: `^[a-z0-9-]{1,80}$`. `{prompt}`: nome de um prompt **padrão**. Comuns: `401`, `403`, `400 validation.failed`.

## Complementos — `AiPromptComplementsController`, `/api/ai/prompt-complements`

### 1. Listar

`GET ?prompt=review-question` → `200`, sempre com todas as categorias do tipo, na ordem do catálogo:

```json
[
  {
    "category": "BarExam",
    "orderRevision": 2,
    "complements": [
      {
        "name": "review-question-0f3c…", "title": "Áreas e subáreas da OAB", "isActive": true,
        "currentHash": "3f9a…", "inUseSince": "…", "inUseBy": "ana", "revision": 3
      }
    ]
  }
]
```

`404 ai_prompt.not_found`: `prompt` não é um padrão conhecido.

### 2. Criar

`POST` `{ "prompt": "review-question", "category": "BarExam", "title": "…", "content": "…", "isActive": true }` → `201` com o detalhe (item 8). Permitido mesmo com o padrão ausente ou inativo.

| Status | `code` | Quando |
|---|---|---|
| 400 | `validation.failed` | `category` fora da lista; `title` vazio ou > 100; `content` vazio ou > 50.000; `isActive` ausente |
| 404 | `ai_prompt.not_found` | `prompt` desconhecido |
| 409 | `ai_prompt_complement.title_taken` | Título repetido no mesmo tipo e categoria |

### 3. Editar

`PUT /{name}` `{ "title": "…", "content": "…", "expectedRevision": 3 }` → `200 { "outcome": "…", "prompt": {…} }`, com `outcome` ∈ `Created | Reused | TitleUpdated | Unchanged`. Não muda `isActive`.

Erros: `400`, `404 ai_prompt.not_found`, `409 ai_prompt.conflict`, `409 ai_prompt_complement.title_taken`.

### 4. Ativar ou desativar

`PUT /{name}/active` `{ "isActive": false, "expectedRevision": 3 }` → `200` com o detalhe. Já estava assim → `200`, sem gravar. Erros: `400`, `404`, `409 ai_prompt.conflict`.

### 5. Apagar

`DELETE /{name}?expectedRevision=3` → `204`. Erros: `400`, `404`, `409 ai_prompt.conflict`, `409 ai_prompt_complement.already_used`.

### 6. Ordenar

`PUT /order` `{ "prompt": "review-question", "category": "BarExam", "names": ["…", "…"], "expectedRevision": 2 }` → `200` com a categoria, como no item 1.

`names` precisa ter exatamente os complementos atuais da categoria, sem repetição. Se não tiver (alguém criou ou apagou um), ou se a `expectedRevision` for outra → `409 ai_prompt_complement.order_conflict`.

### 7. Ver texto final

`GET /preview?prompt=review-question&category=BarExam` → `200`:

```json
{ "available": true, "instructions": "…", "complements": [ { "name": "…", "title": "…", "hash": "…" } ] }
```

Padrão não cadastrado ou inativo → `available: false`, `instructions: null`, `complements: []`.

## Endpoints da #42 que mudam — `/api/ai/prompts`

### 8. `GET /{name}`

Aceita complemento e ganha `complement` (`null` no padrão):

```json
{ "complement": { "prompt": "review-question", "category": "BarExam", "title": "…", "canDelete": false } }
```

No complemento, `status` é `InUse` ou `Inactive`, `editable` é `true` e `description` é `null`.

### Demais

- `GET /`: não lista complementos.
- `GET /{name}/versions` e `/versions/{hash}`: aceitam complemento; `consultations` conta os usos dele.
- `POST /{name}/revert`: aceita complemento, sem mudar se está ativo.
- `PUT /{name}`: só padrões; complemento → `409 ai_prompt.read_only`.

## Revisão de questões — `/api/questions`

### 9. `GET /reviews/{reviewId}` (ganha campo)

```json
{
  "prompts": {
    "name": "review-question", "hash": "3f9a…",
    "complements": [ { "title": "Áreas e subáreas da OAB", "hash": "77c1…" } ]
  }
}
```

`null` sem registro (pendente ou falha). Registros anteriores à #49 → `complements: []`. O mesmo campo vem na resposta de `POST /reviews/{reviewId}/decisions`.

## Traduções no Backoffice

| `code` | Mensagem |
|---|---|
| `ai_prompt_complement.title_taken` | Já existe um complemento com este título nesta categoria. |
| `ai_prompt_complement.already_used` | Este complemento já foi usado em consultas de IA e não pode ser apagado. Você pode desativá-lo. |
| `ai_prompt_complement.order_conflict` | A lista de complementos mudou. Confira a ordem atual e tente de novo. |

Mensagens fixas de validação (inglês): `title` → `"Complement title is required."` / `"Complement title must be at most 100 characters long."`; `category` → `"Exam category is invalid."`; `content` → as da #42.

## Evento `AiConsultationRequested`

Ganha `Category` (`string?`). Ausente, não reconhecida ou sem complementos → só o prompt padrão.
