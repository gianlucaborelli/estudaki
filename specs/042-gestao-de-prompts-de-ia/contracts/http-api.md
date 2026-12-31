# Contrato HTTP: prompts de IA (#42)

Controller novo e fino: `Web/Estudaki.Api/Controllers/Backoffice/AiPromptsController.cs`,
rotas `api/ai/prompts/...`, `[Authorize(Roles = "Admin,Backoffice")]` (FR-002, mesma regra
de `AiConsultationsController`). Erros em Problem Details (`application/problem+json`) com
`code` e `traceId`, gerados por `ApiProblem`; textos em inglês, o Backoffice traduz pelo
`code`. JSON em camelCase. Datas em UTC (ISO 8601).

Enums (`status`, `outcome`, `reason`, `consultationType`) são sempre texto (research R14). As chaves
de `errors` usam o nome do campo no JSON, ex.: `content` (research R15).

`{name}`: nome do prompt (`^[a-z0-9-]{1,80}$`). `{hash}`: 64 caracteres hex minúsculos.

Erros comuns: `401` sem autenticação; `403` sem perfil; `400 validation.failed` para
`name`/`hash` mal formados.

---

## 1. Listar prompts

`GET /api/ai/prompts`

`200 OK`:

```json
[
  {
    "name": "review-question",
    "description": "Revisa uma questão em busca de defeitos.",
    "consultationType": "QuestionReview",
    "status": "InUse",
    "currentHash": "3f9a…(64)",
    "inUseSince": "2026-12-20T10:00:00Z",
    "inUseBy": "ana@estudaki.com"
  },
  {
    "name": "old-prompt",
    "description": null,
    "consultationType": null,
    "status": "NotUsed",
    "currentHash": "…",
    "inUseSince": "…",
    "inUseBy": null
  }
]
```

`status` ∈ `InUse | Inactive | NotRegistered | NotUsed`. Em `NotRegistered`,
`description`, `currentHash`, `inUseSince` e `inUseBy` são `null`. `inUseSince` e `inUseBy` dizem
quando e por quem a versão em uso entrou em uso (não mudam ao editar só a descrição); `inUseBy` é
`null` quando ela é a de início do histórico. Ordem: catálogo primeiro (por nome),
depois `NotUsed` (por nome).

## 2. Detalhe do prompt (versão em uso)

`GET /api/ai/prompts/{name}`

`200 OK`: os campos da lista, mais:

```json
{
  "content": "# Papel\nVocê revisa…",
  "revision": 4,
  "editable": true,
  "maxLength": 50000
}
```

`NotRegistered` → `content: null`, `revision: 0`. `NotUsed` → `editable: false`.

| Status | `code` | Quando |
|---|---|---|
| 404 | `ai_prompt.not_found` | Nome fora do catálogo e sem documento |

## 3. Salvar (nova versão, reuso de texto ou só descrição)

`PUT /api/ai/prompts/{name}`

```json
{ "content": "…", "description": "…", "expectedRevision": 4 }
```

`200 OK`:

```json
{ "outcome": "Created", "prompt": { /* detalhe, como no item 2 */ } }
```

`outcome` ∈ `Created | Reused | DescriptionUpdated | Unchanged | Reactivated` (ver
[data-model.md](../data-model.md)). `Unchanged` não escreve nada nem incrementa
`revision`; o Backoffice avisa "o texto não mudou" (US2-5). `Reactivated`: prompt inativo salvo com o
mesmo texto; não cria versão nem troca (botão "Reativar", research R18).

| Status | `code` | Quando |
|---|---|---|
| 400 | `validation.failed` | `content` vazio/só espaços (`errors.content`), `content` > 50.000 caracteres, `description` > 500, `expectedRevision` < 0 |
| 404 | `ai_prompt.not_found` | Nome fora do catálogo e sem documento |
| 409 | `ai_prompt.read_only` | Prompt `NotUsed` |
| 409 | `ai_prompt.conflict` | `expectedRevision` diferente da atual (FR-012) |

Mensagens de validação (inglês, fixas, para o Backoffice reconhecer pelo campo):
`content` → `"Prompt content is required."` / `"Prompt content must be at most 50000 characters long."`;
`description` → `"Prompt description must be at most 500 characters long."`.

## 4. Histórico

`GET /api/ai/prompts/{name}/versions`

`200 OK`:

```json
{
  "currentHash": "3f9a…",
  "revision": 4,
  "versions": [
    { "hash": "3f9a…", "createdAt": "…", "createdBy": "ana@…", "isCurrent": true, "consultations": 12 },
    { "hash": "77c1…", "createdAt": "…", "createdBy": null, "isCurrent": false, "consultations": 230 }
  ],
  "changes": [
    { "fromHash": "77c1…", "toHash": "3f9a…", "reason": "NewVersion", "changedAt": "…", "changedBy": "ana@…" },
    { "fromHash": null, "toHash": "77c1…", "reason": "HistoryStart", "changedAt": "…", "changedBy": null }
  ],
  "preHistory": [
    { "hash": "aa02…", "consultations": 40 }
  ]
}
```

`versions` e `changes` da mais recente para a mais antiga (FR-016). `preHistory`: hashes
encontrados nas consultas que não estão no histórico (US3-5). `NotRegistered` → listas
vazias e `preHistory` com o que houver.

| Status | `code` |
|---|---|
| 404 | `ai_prompt.not_found` |

## 5. Texto de uma versão

`GET /api/ai/prompts/{name}/versions/{hash}`

`200 OK`:

```json
{ "hash": "77c1…", "content": "…", "createdAt": "…", "createdBy": null, "isCurrent": false }
```

| Status | `code` | Quando |
|---|---|---|
| 404 | `ai_prompt.not_found` | Prompt inexistente |
| 404 | `ai_prompt.version_not_found` | Hash fora do histórico (inclui "anterior ao histórico") |

## 6. Voltar para uma versão

`POST /api/ai/prompts/{name}/revert`

```json
{ "hash": "77c1…", "expectedRevision": 4 }
```

`200 OK`: detalhe do prompt (item 2).

| Status | `code` | Quando |
|---|---|---|
| 404 | `ai_prompt.not_found` | Prompt inexistente |
| 404 | `ai_prompt.version_not_found` | Hash fora do histórico |
| 409 | `ai_prompt.read_only` | Prompt `NotUsed` |
| 409 | `ai_prompt.already_current` | Hash já é o em uso |
| 409 | `ai_prompt.conflict` | `expectedRevision` diferente da atual |

---

## Traduções no Backoffice (`ApiErrorService`)

| `code` | Mensagem |
|---|---|
| `ai_prompt.not_found` | Prompt não encontrado. |
| `ai_prompt.version_not_found` | Esta versão não está no histórico do prompt. |
| `ai_prompt.read_only` | Este prompt não é mais usado pelo sistema e não pode ser alterado. |
| `ai_prompt.already_current` | Esta já é a versão em uso. |
| `ai_prompt.conflict` | O prompt foi alterado por outra pessoa depois que você começou. Recarregue a versão nova; o seu texto continua no editor. |
| `validation.failed` (campo `content`) | O texto do prompt não pode ficar vazio. / O texto passa do limite de 50.000 caracteres. |
| `validation.failed` (campo `description`) | A descrição passa do limite de 500 caracteres. |
