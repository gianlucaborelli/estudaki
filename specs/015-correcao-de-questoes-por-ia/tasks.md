# Tasks: Correção de questões por IA com aceite humano e controle de tokens

**Input**: Design documents from `specs/015-correcao-de-questoes-por-ia/`

**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/ (http-api.md, messaging.md, realtime-sse.md), quickstart.md

**Issue**: #15

**Tests**: incluídos. A constituição (princípio IV) exige testes de domínio, handlers, consumidores e adapters, e a issue #15 lista os testes nos critérios de aceite. Em cada fase, os testes vêm antes da implementação e devem falhar primeiro.

**Organization**: tarefas agrupadas por user story, para implementar e testar cada uma de forma independente.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: pode rodar em paralelo (arquivos diferentes, sem dependência de tarefa incompleta)
- **[Story]**: user story da tarefa (US1–US4)

## Path Conventions

- Backend: `Backend/src/` (`Core/`, `Modules/<Módulo>/`, `Web/Estudaki.Api/`, `Tests/`)
- Backoffice: `Backoffice/src/` (`server.ts`, `app/core`, `app/shared`, `app/modules/<feature>`)
- Abreviações nos caminhos: `Q.` = `Backend/src/Modules/Questions/Estudaki.Modules.Questions.`, `AI.` = `Backend/src/Modules/AI/Estudaki.Modules.Ai.`

## Regras para quem implementa

- Projetos `.NET` novos ou removidos: só via `dotnet sln Backend/src/EstudaKi.slnx add|remove ...`. Nunca edite o `.slnx` à mão.
- Migrations: só via `dotnet ef migrations add`. Nunca edite migrations, Designer nem snapshot. **Nunca aplique migrations** em bancos do projeto; validar só em banco efêmero próprio.
- Bibliotecas: só as aprovadas no `plan.md` (Npgsql EF Core 10.0.3 e EF Core Design no `Ai.Infrastructure`; `DiffPlex` 1.9.0 no `Questions.Domain`, aprovado em 2026-12-19). Nenhuma outra.
- Código, logs e `title` de erro em inglês; textos do Backoffice em português; erros com `code` via `ApiProblem` (`contracts/http-api.md`).

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: projetos novos, limpeza e pastas.

- [X] T001 Remover a pasta órfã `Backend/src/Modules/AI/Estudaki.Modules.Ai.Data/` (fora do `.slnx` e sem referências; duplica `AIRepository`, research R11)
- [X] T002 Criar o projeto classlib `AI.WorkerService` em `Backend/src/Modules/AI/Estudaki.Modules.Ai.WorkerService/Estudaki.Modules.Ai.WorkerService.csproj` (net10.0, `FrameworkReference Microsoft.AspNetCore.App`, referências para `Estudaki.Infrastructure.Messaging` e `AI.Application`, espelhando `Q.WorkerService.csproj`) e registrá-lo com `dotnet sln Backend/src/EstudaKi.slnx add <csproj> --solution-folder /Modules/AI/`
- [X] T003 [P] Criar o projeto de testes xUnit `Backend/src/Tests/Estudaki.Modules.Ai.Tests/Estudaki.Modules.Ai.Tests.csproj` (mesmos pacotes e versões de `Tests/Estudaki.Modules.Questions.Tests`, referências para `AI.Application`, `AI.Adapter`, `AI.Domain`, `AI.WorkerService` e `Estudaki.Commons.Core`) e registrá-lo com `dotnet sln ... add ... --solution-folder /Tests/`
- [X] T004 [P] Adicionar `Npgsql.EntityFrameworkCore.PostgreSQL` 10.0.3 e `Microsoft.EntityFrameworkCore.Design` (mesma versão do `Analytics.Infrastructure`, `PrivateAssets=all`) e a referência para `Estudaki.Commons.Storage` em `Backend/src/Modules/AI/Estudaki.Modules.Ai.Infrastructure/Estudaki.Modules.Ai.Infrastructure.csproj`
- [X] T005 [P] Adicionar a referência para `Estudaki.Commons.Storage` em `Q.Application` (se ainda não houver) em `Backend/src/Modules/Questions/Estudaki.Modules.Questions.Application/Estudaki.Modules.Questions.Application.csproj`
- [X] T006 [P] Criar `Backend/docs/015-correcao-de-questoes-por-ia/README.md` com o esqueleto (resumo, como usar, configuração, falhas parciais, migrations), seguindo `Backend/docs/031-analytics-indexnow-cookies/README.md`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: contrato no Core, consulta de IA completa (pedido → provedor → S3 → aviso), persistência da marca, comparação, notificador, tradução de erros e proxy SSE. Tudo isso é usado por todas as stories.

**⚠️ CRITICAL**: nenhuma user story começa antes do fim desta fase.

### Contrato neutro no Core

- [X] T007 [P] Criar `AiConsultationType`, `AiConsultationOutcome`, `AiConsultationRequested` e `AiConsultationCompleted` (`IntegrationEvent`, campos de `contracts/messaging.md`) em `Backend/src/Core/Estudaki.Commons.Core/AI/Consultations/`
- [X] T008 [P] Criar `AiConsultationRecord<TInput,TOutput>` (campos de data-model.md "Registro no S3"), `AiConsultationStorage` (`Schema = "ai"`, `TypeName`) e `AiConsultationPrompts` (`PromptName`, `OutputType`) em `Backend/src/Core/Estudaki.Commons.Core/AI/Consultations/`
- [X] T009 [P] Mover `QuestionReview`/`QuestionDefect` de `Q.Application/AI/QuestionReview.cs` para `Backend/src/Core/Estudaki.Commons.Core/AI/Consultations/QuestionReview/QuestionReview.cs` e criar `ReviewQuestionInput`, `ReviewContent` (`Id`, `Type` Text|Image, `Text`, `Order`) e `ReviewAlternative` conforme data-model.md "Contrato da revisão" (ids `statement`, `support:{id}`, `alternative:{letter}`) em `.../QuestionReview/ReviewQuestionInput.cs`
- [X] T010 [P] Criar `AIAgentResult<T>` (`Result`, `RawText`, `ModelId`, `InputTokens`, `OutputTokens`) e `AIResponseFormatException` em `Backend/src/Core/Estudaki.Commons.Core/AI/` e adicionar `RunAgentWithUsageAsync<TResponse>` em `Backend/src/Core/Estudaki.Commons.Core/AI/IAIService.cs` (research R6)

### Módulo AI: resultado com tokens

- [X] T011 [P] Testes de `OpenAIChatService.RunAgentWithUsageAsync` com `IChatClient` falso (tokens, modelo e texto bruto devolvidos; JSON inválido → `AIResponseFormatException`; erro do provedor propagado) em `Backend/src/Tests/Estudaki.Modules.Ai.Tests/OpenAIChatServiceTests.cs`
- [X] T012 Implementar `RunAgentWithUsageAsync` (a partir de `ChatResponse<T>.Text`, `.ModelId`, `.Usage`) e fazer `RunAgentAsync` delegar a ele, mantendo o timeout e o retry do SDK, em `Backend/src/Modules/AI/Estudaki.Modules.Ai.Adapter/Services/OpenAIChatService.cs`. Adicionar `GetPromptOrDefaultAsync` (null se o prompt não existir), em vez de exceção, para o handler distinguir `prompt_not_found`

### Módulo AI: entidade, banco e worker

- [X] T013 [P] Testes de domínio de `AiConsultation` (Start, Complete com tokens, Fail com código, Resume incrementando `Attempts`, `Complete`/`Fail` em estado final → `InvalidOperationException`) em `Backend/src/Tests/Estudaki.Modules.Ai.Tests/AiConsultationTests.cs`
- [X] T014 Criar a entidade `AiConsultation` com os campos e as transições de data-model.md (`AiConsultation.Id`, `.Type`, `.Reference`, `.PromptName`, `.PromptHash`, `.Model`, `.InputTokens`, `.OutputTokens`, `.Status`, `.Error`, `.ErrorDetail`, `.Attempts`, `.RequestedBy`, `.RequestedAt`, `.StartedAt`, `.CompletedAt`, `.DurationMs`) em `Backend/src/Modules/AI/Estudaki.Modules.Ai.Domain/Entities/AiConsultation.cs`
- [X] T015 Criar `IAiConsultationRepository` (`TryAddAsync` devolvendo a linha existente em conflito de PK, `UpdateAsync`, `GetAsync`) e `IAiConsultationEventPublisher` em `Backend/src/Modules/AI/Estudaki.Modules.Ai.Application/Interfaces/`
- [X] T016 Criar `AiDbContext : EfContext` (schema `Ai`, tabela `Consultations`, tamanhos e tipos de data-model.md para `AiConsultation.*`, índices `IX_Consultations_Reference` e `IX_Consultations_RequestedAt_Model`, histórico de migrations no schema `Ai`) em `Backend/src/Modules/AI/Estudaki.Modules.Ai.Infrastructure/Data/AiDbContext.cs` e `AiConsultationRepository` em `.../Repository/AiConsultationRepository.cs`
- [X] T017 Gerar a migration inicial com `dotnet ef migrations add InitialAiConsultations --project .../Estudaki.Modules.Ai.Infrastructure --startup-project Backend/src/Web/Estudaki.Api --context AiDbContext --output-dir Data/Migrations` (nada de edição manual)
- [X] T018 Registrar `AddDbContext<AiDbContext>` (connection `PostgresConnection`), o repositório, `AddStorageService` e as opções `Ai:Consultations` (`MaxConcurrency` = 20) em `Backend/src/Modules/AI/Estudaki.Modules.Ai.Infrastructure/ServiceCollectionExtensions.cs`. Remover nele o `AddScoped<IAIService>` duplicado e os comentários "Remova esta linha"
- [X] T019 [P] Testes de `RunAiConsultationCommandHandler` com fakes (sucesso: S3 + `Completed` + aviso; falha do provedor, resposta inválida e prompt inexistente: `Failed` + aviso `Failed`, sem exceção; reentrega `Completed`: só republica, sem chamar o provedor; reentrega `Failed`: nada; `Processing`: retoma com `Attempts+1`; falha do S3: fica `Processing` e lança) em `Backend/src/Tests/Estudaki.Modules.Ai.Tests/RunAiConsultationCommandHandlerTests.cs`
- [X] T020 Implementar `RunAiConsultationCommand` (+ validator, + handler) seguindo research R7: SHA-256 do prompt em `AiConsultation.PromptHash`, gravação de `AiConsultationRecord<JsonElement,JsonElement>` pela chave de `AiConsultationStorage`, códigos `provider_error`/`invalid_response`/`prompt_not_found` em `AiConsultation.Error` (data-model.md) e logs estruturados sem prompt nem conteúdo, em `Backend/src/Modules/AI/Estudaki.Modules.Ai.Application/Consultations/`
- [X] T021 [P] Teste do `AiConsultationWorker` (assina sem bloquear, tenta de novo quando o broker falha, despacha um command por mensagem num escopo próprio) em `Backend/src/Tests/Estudaki.Modules.Ai.Tests/AiConsultationWorkerTests.cs`
- [X] T022 Implementar `AiConsultationWorker` (`BackgroundService`, `SubscribeAsync<AiConsultationRequested>` com `prefetchCount = MaxConcurrency`, `SemaphoreSlim` com o mesmo limite, retry de assinatura a cada 30 s, como `QuestionsPublicationWorker`), `AiConsultationEventPublisher` (`IMessageBus`) e `AddAiConsultations()` em `Backend/src/Modules/AI/Estudaki.Modules.Ai.WorkerService/`

### Módulo Questions: marca, decisões e comparação

- [X] T023 [P] Testes de domínio de `QuestionReviewRequest` (transições de data-model.md: `PublishFailed`, `Expire`, `Complete` com e sem itens, `Complete(Failed)`, aviso sobre estado ≠ `Pending` sem efeito, `Decided` ao decidir o último item) em `Backend/src/Tests/Estudaki.Modules.Questions.Tests/QuestionReviewRequestTests.cs`
- [X] T024 Criar as entidades `QuestionReviewRequest` (`QuestionReviewRequest.Id` via `Guid.CreateVersion7()`, `.QuestionId`, `.PublicNoticeId`, `.Type`, `.Status`, `.Error`, `.RequestedBy`, `.RequestedAt`, `.CompletedAt`, `.DecidedAt`, com as transições) e `QuestionReviewDecision` (`QuestionReviewDecision.ConsultationId`, `.Field`, `.Decision`, `.DecidedBy`, `.DecidedAt`) conforme data-model.md, em `Q.Domain/Entities/QuestionReviewRequest.cs` e `Q.Domain/Entities/QuestionReviewDecision.cs`
- [X] T025 Criar `IQuestionReviewRepository` (inserir em lote tolerando o índice único parcial, buscar a mais recente por questão e por edital, histórico, atualizar, inserir decisão com o conflito de PK tratado como "já decidido", expirar em lote) em `Q.Domain/Repositories/IQuestionReviewRepository.cs`
- [X] T026 Mapear `QuestionReviewRequest` em `Questions.QuestionAiConsultations` e `QuestionReviewDecision` em `Questions.QuestionAiConsultationDecisions` (tipos e tamanhos de data-model.md; índices `IX_QuestionAiConsultations_PublicNoticeId_Status` e `IX_QuestionAiConsultations_QuestionId_RequestedAt`; índice único parcial `UX_QuestionAiConsultations_Open` em `(QuestionId, Type)` com `HasFilter("\"Status\" IN ('Pending','AwaitingDecision')")`; PK composta `(ConsultationId, Field)` com FK) em `Q.Infrastructure/Data/QuestionsDbContext.cs`, e implementar `QuestionReviewRepository` em `Q.Infrastructure/Data/Repositories/QuestionReviewRepository.cs`
- [X] T027 Gerar a migration com `dotnet ef migrations add AddQuestionAiConsultations --project Backend/src/Modules/Questions/Estudaki.Modules.Questions.Infrastructure --startup-project Backend/src/Web/Estudaki.Api --context QuestionsDbContext --output-dir Data/Migrations` e conferir que ela não toca na tabela `Areas`
- [X] T028 [P] Testes de `ReviewContentFormatter` (`<img ...>` → `[imagem]`; `Type = Image` quando o campo é só uma imagem; devolução das imagens na ordem; contagem de marcadores divergente detectada; normalização de espaços nas pontas) em `Backend/src/Tests/Estudaki.Modules.Questions.Tests/ReviewContentFormatterTests.cs`
- [X] T029 [P] Testes de `QuestionReviewComparer` (um item por campo alterado com antes/depois; campo igual sem item; mudanças em `Letter`, `IsCorrect`, ordem ou número de alternativas e textos de apoio, ids desconhecidos e marcadores `[imagem]` diferentes descartadas; `subAreas` como um só item por conjunto ordenado; `mainArea` como string) em `Backend/src/Tests/Estudaki.Modules.Questions.Tests/QuestionReviewComparerTests.cs`
- [X] T030 Implementar `ReviewContentFormatter` (regex de `<img>`, research R3) e `QuestionReviewComparer` + `QuestionReviewItem` (campos de data-model.md `QuestionReviewItem.*`) como funções puras em `Q.Domain/Reviews/`
- [X] T031 Criar o mapeamento `Question` + `QuestionSupport[]` → `ReviewQuestionInput` usando `ReviewContentFormatter` (substitui `ToIaQuestion`) em `Q.Application/Reviews/ReviewQuestionInputMapper.cs`, e remover `Q.Application/Commands/ReviewQuestionsByPublicNoticeId/` e `Q.Application/AI/QuestionReview.cs`, ajustando os `using`

### Notificador, requisitante e composição

- [X] T032 [P] Criar `IQuestionReviewNotifier` (`NotifyAsync(QuestionReviewUpdate)`, `Subscribe(publicNoticeId)` → `IAsyncEnumerable`) e `IAiConsultationRequester` (`RequestAsync(AiConsultationRequested)`) em `Q.Application/Reviews/`
- [X] T033 [P] Teste do `InMemoryQuestionReviewNotifier` (assinante só recebe o seu edital; dois assinantes recebem o mesmo aviso; cancelar remove o assinante) em `Backend/src/Tests/Estudaki.Modules.Questions.Tests/InMemoryQuestionReviewNotifierTests.cs`
- [X] T034 Implementar `InMemoryQuestionReviewNotifier` (singleton, um `Channel` por assinante, research R2) em `Q.Infrastructure/Reviews/InMemoryQuestionReviewNotifier.cs` e registrá-lo, com o `QuestionReviewRepository`, em `Q.Infrastructure/Extensions/ServiceCollectionExtensions.cs`
- [X] T035 Implementar `AiConsultationRequester` (`IMessageBus.PublishAsync`) e `AddQuestionReviews()` (registra o requester e as opções `Questions:Reviews:PendingTimeoutMinutes` = 30; os workers entram nas stories) em `Q.WorkerService/AiConsultationRequester.cs` e `Q.WorkerService/QuestionReviewsExtensions.cs`
- [X] T036 Chamar `AddAiConsultations()` e `AddQuestionReviews()` em `Backend/src/Infrastructure/Estudaki.Infrastructure.Crosscutting/ConfigureExtensions.cs` (e a referência do projeto `AI.WorkerService` no `Estudaki.Infrastructure.Crosscutting.csproj`)

### Backoffice: base

- [X] T037 [P] Testes do `ApiErrorService` (tradução por `code` com a tabela de `contracts/http-api.md`; fallback genérico; os motivos `error` de revisão traduzidos) em `Backoffice/src/app/core/services/api-error.service.spec.ts`
- [X] T038 [P] Implementar `ApiErrorService` (lê `code` do Problem Details de `HttpErrorResponse`, mensagens em português, `reviewErrorLabel(error)`) em `Backoffice/src/app/core/services/api-error.service.ts`
- [X] T039 [P] Fazer o proxy `/api` repassar `text/event-stream` em streaming (status e headers, `flushHeaders`, `Readable.fromWeb(response.body).pipe(res)`, `AbortController` no `close` de `req`), mantendo o caminho atual para as outras respostas, em `Backoffice/src/server.ts` (`contracts/realtime-sse.md`)

**Checkpoint**: a consulta de IA roda ponta a ponta a partir de uma mensagem publicada à mão; marca, comparação e notificador existem. As user stories podem começar.

---

## Phase 3: User Story 1 - Revisar um edital inteiro com IA (Priority: P1) 🎯 MVP

**Goal**: botão "Revisar com IA" → modal com as questões do edital → "Revisar tudo" com confirmação → andamento em tempo real (SSE), com prazo de 30 min.

**Independent Test**: revisar um edital com N questões e ver o andamento sair de "aguardando IA" para "aguardando decisão", "decidida" ou "falhou", somando N menos as puladas, sem nenhuma questão alterada (quickstart, cenários 1–4, 12, 13, 15).

### Tests for User Story 1

- [X] T040 [P] [US1] Testes de `RequestPublicNoticeReviewCommandHandler` (enviadas, puladas em andamento, conflito no índice único contado como pulada, falha de publicação → marca `Failed` com `publish_failed` e contada, edital vazio → zeros, `dryRun` não cria nada, edital inexistente → not found, `Reference = publicNotice:{id}`) em `Backend/src/Tests/Estudaki.Modules.Questions.Tests/RequestPublicNoticeReviewCommandHandlerTests.cs`
- [X] T041 [P] [US1] Testes de `CompleteQuestionReviewCommandHandler` (com itens → `AwaitingDecision`; sem itens → `Decided`; `Failed` → `Failed` com o código; aviso repetido e marca já `Failed` por timeout → sem efeito; `Type` ≠ `QuestionReview` ignorado; S3 ilegível → lança; notificação emitida com os contadores) em `Backend/src/Tests/Estudaki.Modules.Questions.Tests/CompleteQuestionReviewCommandHandlerTests.cs`
- [X] T042 [P] [US1] Testes de `ExpirePendingQuestionReviewsCommandHandler` (só `Pending` vencidas viram `Failed` com `timeout`, uma notificação por expirada, prazo vindo da configuração) em `Backend/src/Tests/Estudaki.Modules.Questions.Tests/ExpirePendingQuestionReviewsCommandHandlerTests.cs`
- [X] T043 [P] [US1] Testes de `GetPublicNoticeReviewProgressQueryHandler` (revisão mais recente por questão, `None` para quem nunca teve, contadores de data-model.md "Andamento por edital") em `Backend/src/Tests/Estudaki.Modules.Questions.Tests/GetPublicNoticeReviewProgressQueryHandlerTests.cs`

### Implementation for User Story 1

- [X] T044 [US1] Implementar `RequestPublicNoticeReviewCommand` (+ validator, + handler; `RequestedBy`, `DryRun`; resultado `{ total, sent, skippedInProgress, failedToSend }`) conforme plan.md "Implementation notes" e `contracts/http-api.md` §1, em `Q.Application/Commands/Reviews/RequestPublicNoticeReview/`
- [X] T045 [US1] Implementar `CompleteQuestionReviewCommand` (+ handler: lê `AiConsultationRecord<ReviewQuestionInput,QuestionReview>` no S3, roda `QuestionReviewComparer`, atualiza `QuestionReviewRequest.Status`/`.Error`/`.CompletedAt` e notifica) em `Q.Application/Commands/Reviews/CompleteQuestionReview/`
- [X] T046 [US1] Implementar `ExpirePendingQuestionReviewsCommand` (+ handler, research R8) em `Q.Application/Commands/Reviews/ExpirePendingQuestionReviews/`
- [X] T047 [US1] Implementar `GetPublicNoticeReviewProgressQuery` (+ handler) em `Q.Application/Queries/Reviews/GetPublicNoticeReviewProgress/`
- [X] T048 [P] [US1] Implementar `QuestionReviewCompletionWorker` (`SubscribeAsync<AiConsultationCompleted>`, escopo por mensagem, despacha `CompleteQuestionReviewCommand`, retry de assinatura) em `Q.WorkerService/QuestionReviewCompletionWorker.cs`, e o teste de assinatura/despacho em `Backend/src/Tests/Estudaki.Modules.Questions.Tests/QuestionReviewCompletionWorkerTests.cs`
- [X] T049 [P] [US1] Implementar `QuestionReviewTimeoutWorker` (`BackgroundService` com `PeriodicTimer` de 1 min que despacha `ExpirePendingQuestionReviewsCommand` e registra erro sem parar) em `Q.WorkerService/QuestionReviewTimeoutWorker.cs`
- [X] T050 [US1] Registrar os dois workers com `AddHostedService` em `Q.WorkerService/QuestionReviewsExtensions.cs`
- [X] T051 [US1] Criar `QuestionReviewsController` (`[Authorize(Roles = "Admin,Backoffice")]`, `[Route("api/questions")]`) com `POST reviews`, `GET reviews?publicNoticeId=` e o SSE `GET reviews/events?publicNoticeId=` (`TypedResults.ServerSentEvents` a partir de `IQuestionReviewNotifier.Subscribe`, evento `review-updated` e `ping` a cada 25 s), com erros via `ApiProblem`, conforme `contracts/http-api.md` §1, §3 e `contracts/realtime-sse.md`, em `Backend/src/Web/Estudaki.Api/Controllers/Backoffice/QuestionReviewsController.cs`
- [X] T052 [P] [US1] Testes do controller (status e `code` de §1 e §3; `RequestedBy` vindo do claim; SSE exige autenticação) em `Backend/src/Tests/Estudaki.Modules.Questions.Tests/QuestionReviewsControllerTests.cs`
- [X] T053 [P] [US1] Criar os modelos (`ReviewStatus`, `ReviewProgress`, `RequestReviewResult`, `ReviewUpdatedEvent`) em `Backoffice/src/app/modules/exams/models/question-review.ts`
- [X] T054 [US1] Criar `QuestionReviewService` (`requestPublicNoticeReview(id, dryRun)`, `getProgress(id)`, `events(id)`: `Observable` sobre `EventSource` com `withCredentials`, emitindo `open` e `review-updated`, fechando no unsubscribe, só no navegador) e os testes (mapeamento HTTP e recarga a cada `open`) em `Backoffice/src/app/modules/exams/services/question-review.service.ts` e `.spec.ts`
- [X] T055 [US1] Criar o `QuestionReviewDialog` (standalone, signals): lista das questões com a situação, contadores, "Revisar tudo" com diálogo de confirmação ("N a enviar, M puladas" via `dryRun`) e assinatura de eventos atualizando a lista e os contadores, com recarga do andamento a cada `open`, em `Backoffice/src/app/modules/exams/views/components/question-review-dialog/` (`.ts`, `.html`, `.css`)
- [X] T056 [US1] Teste da lógica do modal (evento atualiza a questão certa e os contadores; reconexão recarrega; cancelar a confirmação não dispara) em `Backoffice/src/app/modules/exams/views/components/question-review-dialog/question-review-dialog.spec.ts`
- [X] T057 [US1] Adicionar o botão "Revisar com IA" na toolbar da aba Questões, abrindo `QuestionReviewDialog` com o `publicNoticeId` e a lista de questões do edital, em `Backoffice/src/app/modules/exams/views/components/questions-manager-component/questions-manager-component.html` e `.ts`

**Checkpoint**: US1 funcional e testável sozinha (o MVP do disparo e do acompanhamento).

---

## Phase 4: User Story 2 - Aceitar ou recusar cada correção sugerida (Priority: P1)

**Goal**: clicar numa questão do modal carrega a revisão mais recente, com itens antes/depois, defeitos e resumo; aceitar ou recusar item a item, com aplicação segura.

**Independent Test**: revisão com 3 campos alterados; aceitar 2 e recusar 1 → a questão tem exatamente os 2 valores aceitos e a revisão fica "decidida" (quickstart, cenários 5–10).

### Tests for User Story 2

- [X] T058 [P] [US2] Testes de `GetQuestionReviewDetailQueryHandler` (itens da comparação; `Outdated` quando a forma atual do campo ≠ original; `supportUsageCount`; estado `Accepted`/`Rejected` a partir das decisões; `Pending`/`Failed` sem itens; questão excluída → not found; S3 ilegível → `record_unavailable`) em `Backend/src/Tests/Estudaki.Modules.Questions.Tests/GetQuestionReviewDetailQueryHandlerTests.cs`
- [X] T059 [P] [US2] Testes de `DecideQuestionReviewItemCommandHandler` (aceite aplica com as imagens de volta; recusa não muda a questão; desatualizado → `item_outdated` e recusa permitida; já decidido e concorrência → `item_already_decided`; item inexistente; revisão fora de `AwaitingDecision`; texto de apoio aplicado no texto compartilhado; `mainArea`/`subAreas` inexistentes no cadastro → `invalid_classification` com o item pendente; último item → `Decided` + notificação) em `Backend/src/Tests/Estudaki.Modules.Questions.Tests/DecideQuestionReviewItemCommandHandlerTests.cs`

### Implementation for User Story 2

- [X] T060 [US2] Adicionar a escrita condicional (`ReplaceOne` filtrando por `Id` e pelo valor original do campo, devolvendo se alterou) em `Q.Domain/Repositories/IQuestionRepository.cs`, `IQuestionSupportRepository.cs` e nas implementações em `Q.Infrastructure/Data/Repositories/QuestionRepository.cs` e `QuestionSupportRepository.cs`, mais a contagem de questões por texto de apoio (FR-019)
- [X] T061 [US2] Implementar `GetQuestionReviewDetailQuery` (+ handler; regra de desatualização da research R4) em `Q.Application/Queries/Reviews/GetQuestionReviewDetail/`
- [X] T062 [US2] Implementar `DecideQuestionReviewItemCommand` (+ validator: `QuestionReviewDecision.Field` e `.Decision` conforme data-model.md; + handler: valida a classificação contra `IAreaRepository` (research R5; confirmar se a questão grava nome ou id da área), aplica pela mesma regra da edição normal sem tocar em `Type`/`Option`/`IsCorrect`, grava a decisão e fecha a revisão; ordem em falha parcial da research R4) em `Q.Application/Commands/Reviews/DecideQuestionReviewItem/`
- [X] T063 [US2] Adicionar `GET reviews/{reviewId}` e `POST reviews/{reviewId}/decisions` ao controller (§5 e §6 de `contracts/http-api.md`, `DecidedBy` vindo do claim) em `Backend/src/Web/Estudaki.Api/Controllers/Backoffice/QuestionReviewsController.cs`, com os casos de `code` em `QuestionReviewsControllerTests.cs`
- [X] T064 [P] [US2] Adicionar os modelos `ReviewDetail`, `ReviewItem` e `ReviewDecision` em `Backoffice/src/app/modules/exams/models/question-review.ts` e `getReview(id)`/`decide(id, field, decision)` (+ testes) em `question-review.service.ts`/`.spec.ts`
- [X] T065 [US2] Criar o painel da revisão no modal: ao selecionar uma questão, carrega a revisão mais recente (ou só a opção de revisar, se não houver); itens antes/depois renderizados com `app-content-render`; defeitos e resumo; Aceitar/Recusar por item; item desatualizado sem Aceitar; aviso "usado por K questões"; erros por `ApiErrorService`; recarga ao receber `review-updated` da questão aberta. Em `Backoffice/src/app/modules/exams/views/components/question-review-dialog/review-panel/` (`.ts`, `.html`, `.css`, `.spec.ts`)

**Checkpoint**: US1 + US2 entregam o fluxo completo de revisar e decidir.

---

## Phase 5: User Story 3 - Revisar uma questão avulsa e consultar o histórico (Priority: P2)

**Goal**: revisar só a questão selecionada; histórico de revisões e abertura de revisões anteriores.

**Independent Test**: pedir a revisão de uma questão, aguardar e vê-la no histórico (quickstart, cenário 11).

### Tests for User Story 3

- [X] T066 [P] [US3] Testes de `RequestQuestionReviewCommandHandler` (cria `Pending` e publica; em andamento → `already_in_progress`; após `Failed`/`Decided` permite; falha de publicação → `Failed`; questão inexistente) em `Backend/src/Tests/Estudaki.Modules.Questions.Tests/RequestQuestionReviewCommandHandlerTests.cs`
- [X] T067 [P] [US3] Testes de `GetQuestionReviewHistoryQueryHandler` (mais recente primeiro, contagens de aceitos/recusados) em `Backend/src/Tests/Estudaki.Modules.Questions.Tests/GetQuestionReviewHistoryQueryHandlerTests.cs`

### Implementation for User Story 3

- [X] T068 [US3] Implementar `RequestQuestionReviewCommand` (+ handler, reutilizando o mapeamento e o requester do pedido por edital) em `Q.Application/Commands/Reviews/RequestQuestionReview/`
- [X] T069 [US3] Implementar `GetQuestionReviewHistoryQuery` (+ handler) em `Q.Application/Queries/Reviews/GetQuestionReviewHistory/`
- [X] T070 [US3] Adicionar `POST {questionId}/reviews` e `GET {questionId}/reviews` ao controller (§2 e §4 de `contracts/http-api.md`), com testes de `code`, em `Backend/src/Web/Estudaki.Api/Controllers/Backoffice/QuestionReviewsController.cs`
- [X] T071 [US3] Adicionar `requestQuestionReview(id)` e `getHistory(id)` (+ testes) em `Backoffice/src/app/modules/exams/services/question-review.service.ts`, e no painel o botão "Revisar esta questão" e o histórico (desabilitado sem revisões; abre qualquer revisão anterior só para leitura) em `.../question-review-dialog/review-panel/`

**Checkpoint**: US1–US3 completas.

---

## Phase 6: User Story 4 - Acompanhar o gasto de tokens (Priority: P3)

**Goal**: menu lateral **IA → Uso de IA**, com totais por período, por dia (Brasília) e por modelo, e filtros por tipo, modelo e edital.

**Independent Test**: depois de revisar um edital, filtrar por ele e pelo período e conferir que o total de consultas bate com as revisões concluídas (quickstart, cenário 16).

### Tests for User Story 4

- [X] T072 [P] [US4] Testes de `AiUsageCalendar` (datas locais inclusivas → intervalo UTC; limite do dia em America/Sao_Paulo; período invertido ou > 366 dias inválido) e de `GetAiUsageQueryHandler` (filtros, agrupamento por dia e modelo, `failed` à parte) em `Backend/src/Tests/Estudaki.Modules.Ai.Tests/AiUsageTests.cs`

### Implementation for User Story 4

- [X] T073 [US4] Implementar `AiUsageCalendar` e `GetAiUsageQuery` (+ handler, agregação de `AiConsultation.InputTokens`/`.OutputTokens` por `AiConsultation.RequestedAt` local, `.Model`, `.Type` e `.Reference`, research R9) em `Backend/src/Modules/AI/Estudaki.Modules.Ai.Application/Usage/`, com a consulta no repositório em `AI.Infrastructure/Repository/AiConsultationRepository.cs`
- [X] T074 [US4] Criar `AiConsultationsController` (`[Authorize(Roles = "Admin,Backoffice")]`, `GET api/ai/consultations/usage`, `ai_usage.invalid_period` via `ApiProblem`, §7 de `contracts/http-api.md`) em `Backend/src/Web/Estudaki.Api/Controllers/Backoffice/AiConsultationsController.cs`
- [X] T075 [P] [US4] Criar os modelos e o `AiUsageService` (+ teste) em `Backoffice/src/app/modules/ai/models/ai-usage.ts` e `Backoffice/src/app/modules/ai/services/ai-usage.service.ts`/`.spec.ts`
- [X] T076 [US4] Criar a página `AiUsage` (standalone, signals: período, filtros de tipo, modelo e edital (este a partir de `GET /api/Exams`, enviando `publicNotice:{id}`), totais e tabelas por dia e por modelo, erros por `ApiErrorService`) em `Backoffice/src/app/modules/ai/views/ai-usage/`
- [X] T077 [US4] Adicionar a rota `ai/usage` com `backofficeGuard` em `Backoffice/src/app/app.routes.ts` e o item "IA" → "Uso de IA" no menu lateral em `Backoffice/src/app/shared/layouts/base.layout/base.layout.html`

**Checkpoint**: todas as user stories funcionais.

---

## Phase 7: Polish & Cross-Cutting Concerns

- [X] T078 Gerar os scripts idempotentes `dotnet ef migrations script --idempotent` para `AiDbContext` e `QuestionsDbContext` em `Backend/docs/015-correcao-de-questoes-por-ia/AiDbContext.sql` e `QuestionsDbContext.sql` (validar, se preciso, só em banco efêmero próprio)
- [X] T079 Completar `Backend/docs/015-correcao-de-questoes-por-ia/README.md` (endpoints, telas, SSE, filas `AiConsultationWorker`/`QuestionReviewCompletionWorker`, falhas parciais e reexecução pela fila de erro, configs `Ai:Consultations:MaxConcurrency` e `Questions:Reviews:PendingTimeoutMinutes`, ordem dos scripts) e registrar as novas configs e filas em `Backend/readme.md`
- [X] T080 [P] Revisar os logs estruturados do worker de IA e do consumidor (id da consulta, tipo, tentativa, status, tokens; sem prompt, conteúdo nem chave) em `AI.WorkerService/` e `AI.Application/Consultations/`
- [X] T081 Rodar os portões: `dotnet build Backend/src/EstudaKi.slnx`, `dotnet test Backend/src/EstudaKi.slnx` e, em `Backoffice/`, `npm run lint`, `npm test -- --watch=false`, `npm run build` (`npm run format` se o Prettier acusar)
- [ ] T082 Executar os cenários manuais de `specs/015-correcao-de-questoes-por-ia/quickstart.md` (principalmente 4 e 13, que validam a escolha do SSE, e 17–22, da Phase 8) e registrar o resultado no PR. Roda por último, depois da Phase 8

---

## Phase 8: Revisão de escopo de 2026-12-19 — decisão por mudança e observações (US2/US3)

**Goal**: cada correção dentro de um item é uma mudança decidida separadamente (aceitar, recusar, recusar com observação) e confirmada por item, sem "aceitar/recusar tudo"; observações vão para a IA nas revisões seguintes e escondem a repetição exata; diferenças sutis ficam destacadas (absorve a #44). Desenho: `design-revisao-por-mudanca.md`.

**Independent Test**: alternativa com 2 mudanças; aceitar uma e recusar a outra com observação → só a aceita é aplicada, item `PartiallyAccepted`, observação gravada; nova revisão com a IA repetindo a recusada → ela fica escondida (quickstart, cenários 17–22).

### Já feito nesta revisão de escopo

- [X] T083 [US2] Aceite de `mainArea`/`subAreas` cadastra no `Areas` os nomes que faltam (tipo `Area`/`SubArea`); só nome vazio ou com mais de `Area.NameMaxLength` é `invalid_classification` (FR-018, research R5 revista)
- [X] T084 [US2] Corrigir a escrita condicional da explicação da alternativa: `FirstMatchingElement()` no lugar de `Choices[-1]` (LINQ3 do driver 3.x), com teste que renderiza o update, em `Q.Infrastructure/Data/Repositories/QuestionRepository.cs` e `Tests/.../QuestionRepositoryUpdateTests.cs`

### Tests for Phase 8

- [X] T085 [P] [US2] Testes da divisão em mudanças (função pura): duas mudanças no exemplo da alternativa E; aplicar todas ⇒ depois, nenhuma ⇒ antes, subconjunto ⇒ só as escolhidas; ids estáveis no mesmo registro; `[imagem]` preservado; etiquetas de caracteres parecidos (aspas, traços, `&nbsp;`, espaço duplo, quebra de linha, NFC); `TypographyOnly`; área/subáreas com uma mudança só
- [X] T086 [P] [US2] Testes de esconder repetição: bate campo + removido + incluído + contexto de uma `ReviewNote` do input ⇒ escondida; mesmo trecho em outro contexto ⇒ visível; item sem mudanças visíveis ⇒ sem item; observação de texto de apoio vale para outra questão que usa o texto
- [X] T087 [P] [US2] Ajustar `DecideQuestionReviewItemCommandHandlerTests`: confirmação com todas as mudanças; parcial aplica só as aceitas numa gravação; todas recusadas ⇒ questão intacta e item `Rejected`; lista incompleta/id desconhecido/repetido ⇒ `changes_mismatch`; `note` vazia, > 500 ou em aceita ⇒ validação; recusa com observação grava `QuestionReviewNote` (alvo = texto de apoio quando `support:{id}`) e as `QuestionReviewChangeDecision`
- [X] T088 [P] [US3] Testes do pedido de revisão levando `ReviewNotes` (questão + textos de apoio) no input, e da consulta de observações (`GET /api/questions/{questionId}/review-notes`)

### Implementation for Phase 8

- [X] T089 [US2] Adicionar `DiffPlex` 1.9.0 ao `Q.Domain` (`dotnet add package`) e implementar `QuestionReviewChange` e a divisão por token com etiquetas e `TypographyOnly` em `Q.Domain/Reviews/`; integrar ao `QuestionReviewComparer` (`Changes`, `HiddenChanges`)
- [X] T090 [US2] Adicionar `ReviewNote` e `ReviewQuestionInput.ReviewNotes` no Core (`Estudaki.Commons.Core/AI/Consultations/QuestionReview/`)
- [X] T091 [US2] Entidades `QuestionReviewChangeDecision` e `QuestionReviewNote`, `QuestionReviewDecision.Decision` com `PartiallyAccepted` (varchar 20), configuração no `QuestionsDbContext` e migration via `dotnet ef migrations add` (data-model.md); repositórios
- [X] T092 [US2] Reescrever `DecideQuestionReviewItemCommand` (+ validator) para `field` + `changes[]`: aplica só as aceitas sobre o original com as imagens de volta, numa gravação condicional; grava decisões por mudança e observações na mesma transação da decisão do item; ordem em falha parcial da research R4
- [X] T093 [US3] Incluir as observações da questão e dos seus textos de apoio no `ReviewQuestionInput` ao pedir revisão (avulsa e por edital) e criar `GetQuestionReviewNotesQuery`
- [X] T094 [US2] Atualizar controller e respostas (§4a, §5 e §6 de `contracts/http-api.md`; `code` `question_review.changes_mismatch`) com testes em `QuestionReviewsControllerTests.cs`/`QuestionReviewItemEndpointsTests.cs`
- [X] T095 [P] [US2] Backoffice: modelos (`changes`, `hiddenChanges`, `typographyOnly`, `labels`, `PartiallyAccepted`), `decide(id, field, changes)`, tradução das etiquetas e de `changes_mismatch` em `api-error.service.ts` (+ testes)
- [X] T096 [US2] Backoffice: painel com destaque por mudança (removido/incluído sem depender só da cor, espaços visíveis), aceitar/recusar/recusar com observação por mudança, "Confirmar" do item habilitado só com todas decididas, sem "aceitar/recusar tudo", aviso "N sugestões repetidas escondidas" (+ `.spec.ts`)
- [X] T097 [US3] Backoffice: observações no histórico da questão (+ `.spec.ts`)
- [X] T098 Atualizar o README da feature (incluindo o passo manual de implantação: texto do prompt `review-question` explicando `ReviewNotes`), regerar o script idempotente do `QuestionsDbContext` e rodar os portões (como T078, T079 e T081)

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: sem dependências.
- **Foundational (Phase 2)**: depende do Setup e bloqueia todas as stories.
- **US1 (Phase 3)**: depende da Foundational. É o MVP.
- **US2 (Phase 4)**: depende da Foundational. O painel (T065) usa o modal da US1 (T055); o backend da US2 é independente da US1.
- **US3 (Phase 5)**: depende da Foundational. O pedido avulso é independente; a UI (T071) usa o painel da US2 (T065).
- **US4 (Phase 6)**: depende só da Foundational (consultas no `Ai.Consultations`). Pode ser feita em paralelo com US1–US3.
- **Polish (Phase 7)**: depois das stories desejadas.
- **Phase 8** (revisão de escopo de 2026-12-19): depende da US2 e da US3 já implementadas; T082 roda depois dela.

### Within Foundational

- T007–T010 (Core) → T011–T022 (AI) e T023–T036 (Questions).
- T013 → T014 → T015 → T016 → T017 → T018; T019 → T020; T021 → T022.
- T023 → T024 → T025 → T026 → T027; T028/T029 → T030 → T031.
- T032 → T034/T035 → T036.
- T037–T039 (Backoffice) só dependem do Setup.

### Within Each User Story

- Testes antes (e falhando), depois command/query, depois controller, depois UI.

## Parallel Example: Foundational

```text
T007, T008, T009, T010   # contratos do Core em arquivos separados
T011, T013, T019, T021   # testes do módulo AI
T023, T028, T029, T033   # testes do módulo Questions
T037, T038, T039         # base do Backoffice
```

## Parallel Example: User Story 1

```text
T040, T041, T042, T043   # testes dos handlers
T048, T049               # workers (arquivos distintos)
T052, T053               # teste do controller e modelos do Backoffice
```

## Parallel Example: User Story 4 (em paralelo com US2/US3)

```text
T072 → T073 → T074       # backend de uso
T075 → T076 → T077       # Backoffice de uso
```

## Implementation Strategy

### MVP First (User Story 1)

1. Phase 1 + Phase 2.
2. Phase 3 (US1): disparo, andamento e SSE. Validar os cenários 1–4, 12, 13 e 15 do quickstart, com atenção ao SSE.
3. **Parar e validar**: se o SSE não atender (cenários 4 e 13), reavaliar WebSocket/SignalR antes de seguir (plan.md, "Decisões confirmadas").

### Incremental Delivery

1. US1 → disparo e acompanhamento (nenhuma questão muda).
2. US2 → aceite item a item (o valor da feature).
3. US3 → revisão avulsa e histórico.
4. US4 → página Uso de IA (pode entrar a qualquer momento depois da Foundational).
5. Polish → scripts SQL, README e portões antes do PR (`Closes #15`).
