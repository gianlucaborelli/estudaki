# Data Model: Prompts complementares por categoria de prova (#49)

Decisões em [research.md](./research.md). Modelo anterior: [#42](../042-gestao-de-prompts-de-ia/data-model.md).

## AIPrompt (MongoDB, `ai_prompts` — ampliado)

| Campo | Tipo | Regra |
|---|---|---|
| `Complement` | AIPromptComplement? **novo** | `null` no padrão e nos documentos existentes |
| `Name` | string | no complemento, gerado `{nome do padrão}-{guid N}`; não muda |
| `Description` | string? | sempre `null` no complemento |
| `IsActive` | bool | no complemento, só muda por `SetActive` (R2) |

Demais campos, versões e trocas: iguais aos da #42.

### AIPromptComplement (embutido)

| Campo | Tipo | Regra |
|---|---|---|
| `ConsultationType` | AiConsultationType (texto) | não muda |
| `Category` | string | uma de `AiConsultationPrompts.Categories(type)`; não muda |
| `Title` | string | 1–100 caracteres, sem espaços nas pontas; único por tipo e categoria, sem diferenciar maiúsculas (R15) |

### Regras do domínio

- `static CreateComplement(defaultName, type, category, title, text, active, by, now)`: primeira versão, troca `NewVersion`, `IsActive = active`, `Revision = 1`.
- `SaveComplement(title, text, by, now) → AIPromptSaveOutcome`: as regras de texto são as de `Save` (`Created`, `Reused`, `Unchanged`); só o título mudou → `TitleUpdated` (**novo**). Não muda `IsActive`.
- `SetActive(active, now) → bool`: `false` se já estava assim (nada é gravado); senão `Revision + 1`, sem versão nem troca.
- `Revert`: igual à #42; em complemento, mantém `IsActive`.
- `Save` em complemento, ou `SaveComplement`/`SetActive` em padrão → `InvalidOperationException`.

```text
(novo) ─ CreateComplement ─▶ Ativo ⇄ Inativo      (SetActive)
                              └──────┴─▶ apagado   (só com zero usos)
```

## AIPromptComplementOrder (MongoDB, `ai_prompt_complement_orders` — nova)

| Campo | Tipo | Regra |
|---|---|---|
| `Id` | string (`_id`) | `{ConsultationType}:{Category}` |
| `Names` | list<string> | ordem dos complementos, ativos e inativos, sem repetição |
| `Revision` | long | 0 quando não há documento; +1 a cada gravação |

`Sort(complements)`: os de `Names`, na ordem; depois os demais por `CreatedAt`, `Name`. Nomes desconhecidos são ignorados.

## AiConsultation (Postgres, `Ai.Consultations` — sem coluna nova)

- `UsePrompt(promptHash, complements)`: grava o hash do padrão e **substitui** a lista de complementos; só em `Processing`.
- `PromptHash` continua sendo o do padrão (FR-018).

### AiConsultationComplement (Postgres, `Ai.ConsultationComplements` — nova)

| Coluna | Tipo | Regra |
|---|---|---|
| `ConsultationId` | uuid | PK (1), FK → `Consultations.Id`, cascata |
| `Position` | integer | PK (2); ordem de envio, a partir de 1 |
| `PromptName` | varchar(80) | obrigatório |
| `Title` | varchar(100) | título no momento da consulta |
| `PromptHash` | char(64) | obrigatório |

Índice `IX_ConsultationComplements_PromptName_PromptHash`. Migration `AddConsultationComplements`, gerada por `dotnet ef`.

Contagem por versão: padrão → `Consultations` por `PromptName`/`PromptHash`, como hoje; complemento → `ConsultationComplements` pelas mesmas colunas. Como a posição não muda o uso e um complemento aparece uma vez por consulta, a contagem de linhas é a de consultas.

## Contratos em Commons.Core

| Tipo | Mudança |
|---|---|
| `AiConsultationRequested` | `+ Category` (`string?`, sem limite: ausente ou não reconhecida usa só o padrão) |
| `AiConsultationPrompts` | `+ Categories(type)`, `+ ComplementRule(type)` |
| `AiConsultationRecord` | `+ Instructions` (`string?`), `+ Complements` (lista de `AiConsultationRecordComplement`: `PromptName`, `Title`, `PromptHash`; vazia nos registros antigos) |

## Montagem (`AIPromptAssembler`, não persistida)

`AssembleAsync(type, category) → AssembledPrompt?`: `null` quando o padrão não está em uso; senão `DefaultName`, `DefaultHash`, `DefaultText`, `Complements` (nome, título, hash, na ordem) e `Instructions`. `DefaultHash` é calculado do texto lido, como hoje.

## Questions

- `RequestQuestionReviewCommand`: não muda; o handler lê o edital da questão para obter a categoria (R11).
- `QuestionReviewProgressService.Request(review, input, category)`: preenche `Category`.
- `QuestionReviewDetail`: `+ Prompts` (`null` sem registro).
- Nenhuma migration em `QuestionsDbContext`.
