# Contrato de mensageria e armazenamento (#15)

Tipos em `Backend/src/Core/Estudaki.Commons.Core/AI/Consultations/`, sem referência entre módulos
(princípio I). Publicação e assinatura sempre via `IMessageBus` (princípio III).

## Tipos

```csharp
public enum AiConsultationType { QuestionReview }

public enum AiConsultationOutcome { Completed, Failed }

public sealed class AiConsultationRequested : IntegrationEvent
{
    public Guid ConsultationId { get; init; }
    public AiConsultationType Type { get; init; }
    public string Input { get; init; }          // JSON do TInput (ReviewQuestionInput)
    public string? Reference { get; init; }     // "publicNotice:{id}"
    public string RequestedBy { get; init; }
    public DateTime RequestedAt { get; init; }
}

public sealed class AiConsultationCompleted : IntegrationEvent
{
    public Guid ConsultationId { get; init; }
    public AiConsultationType Type { get; init; }
    public AiConsultationOutcome Status { get; init; }
    public string? Error { get; init; }         // provider_error | invalid_response | prompt_not_found
    public DateTime CompletedAt { get; init; }
}

public static class AiConsultationStorage
{
    public const string Schema = "ai";
    public static string TypeName(AiConsultationType type);   // QuestionReview -> "question-review"
}

public static class AiConsultationPrompts
{
    public static string PromptName(AiConsultationType type);  // QuestionReview -> AIPromptNames.ReviewQuestion
    public static Type OutputType(AiConsultationType type);    // QuestionReview -> typeof(QuestionReview)
}
```

`AiConsultationRecord<TInput, TOutput>`: ver `data-model.md`. O módulo AI grava
`AiConsultationRecord<JsonElement, JsonElement>` (genérico, sem conhecer o tipo, FR-012), e o
Questions lê como `AiConsultationRecord<ReviewQuestionInput, QuestionReview>`. Os dois usam
`IJsonStorage` com `JsonSerializerDefaults.Web`.

## Filas

| Evento | Publicado por | Assinante (`subscriberName`) | Projeto |
|---|---|---|---|
| `AiConsultationRequested` | `RequestQuestionReview*CommandHandler` (Questions) | `AiConsultationWorker` | `Estudaki.Modules.Ai.WorkerService` |
| `AiConsultationCompleted` | `RunAiConsultationCommandHandler` (AI) | `QuestionReviewCompletionWorker` | `Estudaki.Modules.Questions.WorkerService` |

- `AiConsultationWorker`: `prefetchCount = Ai:Consultations:MaxConcurrency` (padrão 20), com
  um escopo de DI por mensagem e despacho de `RunAiConsultationCommand`.
- `QuestionReviewCompletionWorker`: despacha `CompleteQuestionReviewCommand` e ignora
  `Type ≠ QuestionReview`.
- Uma exceção no processamento move a mensagem para `[Error] {fila}` (comportamento atual do
  `IMessageBus`), e o reenvio manual dessa fila é o caminho de reexecução.

## Semântica de idempotência

| Situação | Módulo AI | Módulo Questions |
|---|---|---|
| Pedido reentregue, consulta `Completed` | Republica `AiConsultationCompleted`, sem chamar o provedor | Aviso repetido: marca não está `Pending`, no-op |
| Pedido reentregue, consulta `Failed` | Nada | — |
| Pedido reentregue, consulta `Processing` | Retoma (`Attempts + 1`) | — |
| Aviso de marca já `Failed` (timeout) | — | Ignorado (FR-011a) |

## Fluxo

```text
Backoffice ─POST reviews─▶ Questions: grava marcas Pending ─publish─▶ [AiConsultationRequested]
  └─(dryRun) só conta                                                       │
                                                                            ▼
                                           AI worker: INSERT Processing → prompt → provedor
                                           → S3 (ai/question-review/{id}/default.json)
                                           → UPDATE Completed/Failed → publish
                                                                            │
                                                     [AiConsultationCompleted]
                                                                            ▼
              Questions worker: lê S3 → compara → AwaitingDecision | Decided | Failed
                                 → IQuestionReviewNotifier → SSE → modal
```
