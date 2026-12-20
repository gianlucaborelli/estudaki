# Data Model: Correção de questões por IA (#15)

Nomes de código em inglês (princípio IX). Cada módulo tem as próprias tabelas (princípio I).

---

## Módulo AI — PostgreSQL, schema `Ai` (`AiDbContext`, novo)

### `Ai.Consultations` → entidade `AiConsultation`

| Campo | Tipo | Regras |
|---|---|---|
| `Id` | `uuid` PK | Vem do pedido (`ConsultationId`). Nunca gerado pelo módulo AI. |
| `Type` | `varchar(40)` | `AiConsultationType` como texto (`QuestionReview`). |
| `Reference` | `varchar(120)` null | Texto opaco (`publicNotice:{id}`). Índice. |
| `PromptName` | `varchar(80)` | Ex.: `review-question`. |
| `PromptHash` | `char(64)` null | SHA-256 hex do texto do prompt; null se o prompt não existia. |
| `Model` | `varchar(80)` null | `ModelId` devolvido pelo provedor. |
| `InputTokens` | `bigint` null | |
| `OutputTokens` | `bigint` null | |
| `Status` | `varchar(20)` | `Processing`, `Completed`, `Failed`. |
| `Error` | `varchar(40)` null | Código: `provider_error`, `invalid_response`, `prompt_not_found`. |
| `ErrorDetail` | `varchar(2000)` null | Mensagem técnica (em inglês) para log/diagnóstico; nunca vai para a UI. |
| `Attempts` | `int` | Começa em 1; +1 a cada retomada de `Processing`. |
| `RequestedBy` | `varchar(120)` | Id da pessoa que pediu. |
| `RequestedAt` | `timestamptz` | Do pedido. Índice (filtro por período). |
| `StartedAt` | `timestamptz` | Primeira recepção pelo worker. |
| `CompletedAt` | `timestamptz` null | |
| `DurationMs` | `bigint` null | Duração da última tentativa. |

Índices: `IX_Consultations_Reference`, `IX_Consultations_RequestedAt_Model`.

**Transições** (regras de domínio, testes unitários):

```text
(nova) ──Start──▶ Processing ──Complete(tokens)──▶ Completed
                     │  ▲
                     │  └──Resume (reentrega) : Attempts+1
                     └──Fail(code)──▶ Failed
Completed / Failed: estados finais (Complete/Fail sobre eles → InvalidOperationException)
```

### Registro no S3: `AiConsultationRecord<TInput, TOutput>` (Core)

Chave: `{Root}/ai/{type-kebab}/{consultationId}/default.json` (via `AiConsultationStorage.KeyFor`,
ex.: `ai/question-review/…`). Gravado uma vez por consulta concluída.

| Campo | Conteúdo |
|---|---|
| `ConsultationId`, `Type`, `Reference` | |
| `PromptName`, `PromptHash`, `PromptText` | Texto exato usado. |
| `Model` | |
| `Input` | `TInput` (para revisão: `ReviewQuestionInput`). |
| `RawResponse` | Texto bruto do provedor. |
| `Output` | `TOutput` interpretado (para revisão: `QuestionReview`). |
| `InputTokens`, `OutputTokens` | |
| `RequestedAt`, `StartedAt`, `CompletedAt` | |

---

## Contrato da revisão (Core, `Estudaki.Commons.Core/AI/Consultations/QuestionReview`)

Movidos de `Questions.Application` para o Core e alterados conforme a regra 4 da issue.

### `ReviewQuestionInput` (antigo `IAQuestion`)

| Campo | Tipo | Observação |
|---|---|---|
| `Id` | string | Id da questão. |
| `MainArea` | string | |
| `SubAreas` | string[] | |
| `Statement` | `ReviewContent` | |
| `QuestionSupports` | `ReviewContent[]` | Um por texto de apoio, `Id` = id do `QuestionSupport`. |
| `Alternatives` | `ReviewAlternative[]` | |
| `ReviewNotes` | `ReviewNote[]` | Observações da questão e dos seus textos de apoio (FR-035). Vazio quando não há. |

`ReviewContent`: `Id` (string), `Type` (`Text` \| `Image`), `Text` (HTML com cada `<img>` trocada
por `[imagem]`), `Order` (int).
`ReviewAlternative : ReviewContent`: `Letter`, `IsCorrect` (enviados só como contexto; mudanças
neles são descartadas).

Ids dos conteúdos: `statement`, `support:{supportId}` e `alternative:{letter}`.

`ReviewNote`: `Field` (id do conteúdo, `mainArea` ou `subAreas`), `Removed`, `Inserted`,
`ContextBefore`, `ContextAfter` (texto normalizado, com `[imagem]`) e `Note` (texto da pessoa).
Para a IA, é a lista de sugestões que **não** devem ser feitas de novo e o motivo. O prompt
`review-question` precisa explicar o campo (passo manual de implantação).

### `QuestionReview` / `QuestionDefect`

Sem mudança de formato: `Question` (`ReviewQuestionInput` corrigido), `HasDefects`, `Summary`,
`Defects[] { Type, Description, Severity }`.

---

## Módulo Questions — PostgreSQL, schema `Questions` (`QuestionsDbContext`, existente)

### `Questions.QuestionAiConsultations` → entidade `QuestionReviewRequest` (a "marca")

| Campo | Tipo | Regras |
|---|---|---|
| `Id` | `uuid` PK | Gerado aqui (`Guid.CreateVersion7()`). É o `ConsultationId`. |
| `QuestionId` | `varchar(24)` | ObjectId da questão (MongoDB). |
| `PublicNoticeId` | `varchar(24)` | |
| `Type` | `varchar(40)` | `QuestionReview`. |
| `Status` | `varchar(20)` | `Pending`, `Failed`, `AwaitingDecision`, `Decided`. |
| `Error` | `varchar(40)` null | `publish_failed`, `timeout`, `provider_error`, `invalid_response`, `prompt_not_found`. |
| `RequestedBy` | `varchar(120)` | |
| `RequestedAt` | `timestamptz` | |
| `CompletedAt` | `timestamptz` null | |
| `DecidedAt` | `timestamptz` null | |

Índices:
- `IX_QuestionAiConsultations_PublicNoticeId_Status` (andamento por edital);
- `IX_QuestionAiConsultations_QuestionId_RequestedAt` (histórico e revisão mais recente);
- índice **único parcial** `UX_QuestionAiConsultations_Open` em `(QuestionId, Type)`
  `WHERE "Status" IN ('Pending','AwaitingDecision')`, que garante no banco FR-004 (no
  máximo uma revisão em andamento por questão e tipo), inclusive com pedidos concorrentes.

**Transições**:

```text
(novo) ─▶ Pending ─┬─ PublishFailed ─────────────▶ Failed (publish_failed)
                   ├─ Expire (> prazo) ──────────▶ Failed (timeout)
                   ├─ Complete(Failed, code) ────▶ Failed (code)
                   ├─ Complete(ok, 0 itens) ─────▶ Decided
                   └─ Complete(ok, ≥1 item) ─────▶ AwaitingDecision ─ último item decidido ─▶ Decided
Avisos de conclusão sobre um estado ≠ Pending: ignorados (no-op, idempotente).
```

"Em andamento" = `Pending` ou `AwaitingDecision`. `Failed` e `Decided` não bloqueiam novos pedidos.

### `Questions.QuestionAiConsultationDecisions` → entidade `QuestionReviewDecision`

| Campo | Tipo | Regras |
|---|---|---|
| `ConsultationId` | `uuid` | FK → `QuestionAiConsultations.Id`. |
| `Field` | `varchar(60)` | `statement`, `alternative:{letter}`, `support:{supportId}`, `mainArea`, `subAreas`. |
| `Decision` | `varchar(20)` | `Accepted`, `Rejected` ou `PartiallyAccepted` (resultado do item). |
| `DecidedBy` | `varchar(120)` | |
| `DecidedAt` | `timestamptz` | |

PK `(ConsultationId, Field)`: um item só pode ser decidido uma vez.
O antes e o depois completos **não** são gravados aqui (vêm do registro no S3).

### `Questions.QuestionAiConsultationChangeDecisions` → entidade `QuestionReviewChangeDecision`

Filha de `QuestionReviewDecision`, gravada na mesma transação.

| Campo | Tipo | Regras |
|---|---|---|
| `ConsultationId` | `uuid` | FK `(ConsultationId, Field)` → `QuestionAiConsultationDecisions`. |
| `Field` | `varchar(60)` | |
| `ChangeId` | `varchar(40)` | Id estável da mudança (`QuestionReviewChange.Id`). |
| `Decision` | `varchar(10)` | `Accepted` ou `Rejected`. |
| `Removed` | `text` | Trecho removido (normalizado). |
| `Inserted` | `text` | Trecho incluído (normalizado). |

PK `(ConsultationId, Field, ChangeId)`.

### `Questions.QuestionReviewNotes` → entidade `QuestionReviewNote`

Criada quando uma mudança é recusada com observação (FR-034), na mesma transação da decisão.

| Campo | Tipo | Regras |
|---|---|---|
| `Id` | `uuid` PK | `Guid.CreateVersion7()`. |
| `TargetType` | `varchar(20)` | `Question` ou `QuestionSupport`. |
| `TargetId` | `varchar(24)` | Id da questão; para `support:{id}`, o id do texto de apoio (vale para todas as questões que o usam). |
| `Field` | `varchar(60)` | Como em `QuestionReviewDecision.Field`. |
| `Removed`, `Inserted` | `text` | Trechos normalizados. |
| `ContextBefore`, `ContextAfter` | `varchar(400)` | 6 tokens de cada lado (≈ 3 palavras, contando os espaços), no texto de antes. |
| `Note` | `varchar(500)` | Obrigatória, 1–500 caracteres. |
| `ConsultationId` | `uuid` | Revisão de origem. |
| `CreatedBy` | `varchar(120)` | |
| `CreatedAt` | `timestamptz` | |

Índice `IX_QuestionReviewNotes_TargetType_TargetId`. Sem edição nem exclusão nesta entrega.

---

## Modelos calculados (não persistidos)

### `QuestionReviewItem` (resultado da comparação, `Questions.Domain`)

| Campo | Observação |
|---|---|
| `Field` | Mesmo formato de `QuestionReviewDecision.Field`. |
| `Kind` | `Statement`, `Alternative`, `Support`, `MainArea`, `SubAreas`. |
| `Before`, `After` | Texto (com `[imagem]`) ou lista, no caso de `SubAreas`. |
| `SupportUsageCount` | Só para `Support`: quantas questões apontam para o texto (FR-019). |
| `State` | `Pending`, `Accepted`, `Rejected`, `PartiallyAccepted` ou `Outdated` (calculado ao abrir, R4). |
| `DecidedBy`, `DecidedAt` | Quando decidido. |
| `Changes` | `QuestionReviewChange[]` visíveis, na ordem do texto. |
| `HiddenChanges` | Mudanças escondidas por observação (FR-036), com a observação correspondente. |
| `TypographyOnly` | `true` quando antes e depois ficam iguais depois de igualar aspas, traços, espaços e Unicode (FR-014a). |

**Regras de montagem** (`QuestionReviewComparer`, função pura com testes unitários):
- Compara `Input` × `Output.Question` pelo `Id` do conteúdo, nunca pela lista da IA (FR-013).
- Campo igual depois da normalização de espaços → sem item.
- Alterações em `Letter`, `IsCorrect`, na ordem ou no número de alternativas e de textos de apoio,
  ids desconhecidos e mudança de marcadores `[imagem]` → descartadas, sem item nem aviso
  (FR-015, R3).
- `SubAreas`: um item só, comparando os conjuntos ordenados.
- Item sem mudanças visíveis (todas escondidas por observação) → sem item.

### `QuestionReviewChange` (`Questions.Domain`)

| Campo | Observação |
|---|---|
| `Id` | Estável e único no campo (ex.: hash curto de posição + removido + incluído; implementado com 12 hex do SHA-256). |
| `Removed`, `Inserted` | Trechos normalizados (com `[imagem]`). Para área/subáreas, o valor inteiro (subáreas ordenadas e unidas por `, `). |
| `Start` | Posição no texto de antes. |
| `ContextBefore`, `ContextAfter` | Tokens vizinhos, para exibição e para bater com observações. |
| `Labels` | Caracteres parecidos envolvidos (ex.: `curly-quote → straight-quote`), traduzidos na tela. |
| `Decision` | `Accepted` / `Rejected` quando o item já foi decidido. |

**Regras de divisão** (função pura com testes unitários): texto normalizado vira tokens
(palavras, espaços, pontuação); diff por token; trechos diferentes vizinhos = uma mudança; trecho
igual separa. Aplicar todas as mudanças sobre o antes MUST resultar exatamente no depois; aplicar
nenhuma, no antes. Uma mudança escondida bate com uma `ReviewNote` do **input da consulta** em
`Field`, `Removed`, `Inserted`, `ContextBefore` e `ContextAfter`.

### Andamento por edital (`QuestionReviewProgress`)

`{ pending, failed, awaitingDecision, decided, none }`, contado sobre a **revisão mais recente de cada
questão** do edital, mais a lista `[{ questionId, latestReviewId?, status | "none" }]` para o modal.
