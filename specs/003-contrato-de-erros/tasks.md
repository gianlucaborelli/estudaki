# Tasks: Contrato de erros localizados na API e exibição no Frontend e Backoffice

**Input**: Design documents from `specs/003-contrato-de-erros/`

**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/ (http-errors.md, clients-ui.md), quickstart.md, design.md (`Dispensado`)

**Issue**: #3

**Tests**: incluídos; a spec os exige (FR-015, FR-028) e a constituição também (princípio IV). Em cada fase, os testes vêm antes da implementação e devem falhar primeiro.

**Organization**: tarefas agrupadas por user story, para implementar e testar cada uma de forma independente.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: pode rodar em paralelo (arquivos diferentes, sem dependência de tarefa incompleta)
- **[Story]**: user story da tarefa (US1–US6)
- T063–T067 entraram após o `/speckit-analyze`; vale a posição na lista, não o número.

## Path Conventions

- `Core/` = `Backend/src/Core/Estudaki.Commons.Core/`
- `CC/` = `Backend/src/Infrastructure/Estudaki.Infrastructure.Crosscutting/`
- `Q.`, `AI.`, `AN.`, `CO.`, `ID.` = `Backend/src/Modules/<Módulo>/Estudaki.Modules.<Módulo>.`, com os módulos `Questions`, `AI` (projetos `Ai`), `Analytics`, `Comunications` e `Identity`
- `API/` = `Backend/src/Web/Estudaki.Api/`
- `IdTests/`, `CCTests/`, `QTests/`, `AiTests/`, `AnTests/` = `Backend/src/Tests/Estudaki.Modules.Identity.Tests/`, `…/Estudaki.Infrastructure.Crosscutting.Tests/`, `…/Estudaki.Modules.Questions.Tests/`, `…/Estudaki.Modules.Ai.Tests/`, `…/Estudaki.Modules.Analytics.Tests/`
- `BO/` = `Backoffice/src/app/`; `EX/` = `BO/modules/exams/views/components/`
- `FE/` = `Frontend/src/`

## Regras para quem implementa

- Nenhum projeto .NET novo, nada a mudar no `.slnx`, nenhuma biblioteca nova, nenhuma migration.
- Os `code` existentes e o JSON das respostas de sucesso não mudam. Códigos, status e `title`: `contracts/http-errors.md`.
- Código, logs e `title` em inglês. Textos dos `.resx` em português, próprios para o usuário: sem nomes internos de campos e com o valor dos limites (FR-012).
- A solução compila ao fim de cada tarefa. As sobrecargas antigas de `AddError` e o `ApiProblem` só saem na US4.
- Nenhum componente `.svelte` muda. Se precisar mudar, a dispensa de design cai (ver `design.md`).
- Se a API do usuário estiver rodando, compilar com `--artifacts-path` fora do repositório.

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: partir de um estado verde.

- [X] T001 Confirmar que os portões do `CLAUDE.md` passam em `Backend/src/EstudaKi.slnx`, `Frontend/` e `Backoffice/` antes de qualquer mudança; trocar a label da issue #3 para `status:in-progress`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: definir erros por módulo, montar a resposta em um só lugar e ler essa resposta nos clientes.

**⚠️ CRITICAL**: nenhuma user story começa antes do fim desta fase.

### Testes

- [X] T002 [P] Testar o pipeline com `TestHost` em `IdTests/ApiErrorPipelineTests.cs`, com endpoints de teste: erro de negócio, validação com `errors` em camelCase (`question.examId`), extensão extra, exceção → 500 sem detalhe interno e com `LogError`, `BadHttpRequestException`, rota inexistente, 401 e 403 sem `Location`, `Accept` `text/html` e `text/event-stream`, `traceId` igual ao `Activity.TraceId`, `Content-Language`, 405 com o status original, erro de negócio junto com validação (vale o de negócio) e exceção após o início da resposta (registrada, sem reescrita)
- [X] T003 [P] Testar os catálogos em `CCTests/ErrorCatalogTests.cs`: `code` repetido é recusado, `code` desconhecido lança exceção, formato de `ErrorDefinition.Code` conforme `data-model.md`, e toda definição e toda chave de validação de todos os módulos têm texto no recurso neutro (FR-015)

### Backend

- [X] T004 Criar `Core/Errors/ErrorDefinition.cs`, `ErrorKind.cs`, `ErrorCatalog.cs` e `LocalizedValidationExtensions.cs` (`WithLocalizedMessage`), seguindo `ErrorDefinition.Code`, `ErrorDefinition.Kind` e `ErrorDefinition.Title` de `data-model.md` (research R2–R4)
- [X] T005 Acrescentar `AddError(ErrorDefinition)` em `Core/CQRS/CommandHandler.cs` e o campo `CommandResult.Error`, conforme `CommandResult.Error` de `data-model.md`, com o `ErrorCode` na falha de negócio conforme `CommandResult.ValidationResult` de `data-model.md`; manter por ora as sobrecargas antigas
- [X] T006 [P] Declarar em `Q.Application/Errors/` as definições (`QuestionErrors.cs`), as chaves de validação e `Errors.resx`; criar `ToError()` ao lado de `QuestionUnificationError`, `DecideQuestionReviewItemError`, `RequestQuestionReviewError` e `QuestionReviewDetailError`; registrar o catálogo em `Q.Infrastructure/Extensions/ServiceCollectionExtensions.cs`
- [X] T007 [P] Fazer o mesmo no módulo de IA: `AI.Application/Errors/` (a partir de `AIPromptErrors`, `AIPromptComplementErrors` e `ai_usage.invalid_period`), com registro em `AI.Infrastructure/ServiceCollectionExtensions.cs`
- [X] T008 [P] Fazer o mesmo em `ID.Application/Errors/` (a partir de `AuthErrorCodes`, mais `auth.registration_failed`), com registro em `ID.Infrastructure/IdentityExtensions.cs`
- [X] T009 [P] Fazer o mesmo em `AN.Application/Errors/` e `CO.Application/Errors/`, com registro nos respectivos `Infrastructure/Extensions/ServiceCollectionExtensions.cs`
- [X] T010 Criar em `CC/Errors/` os erros comuns e o seu `Errors.resx` (`validation.failed`, `auth.required`, `auth.forbidden`, `rate_limit.exceeded`, `route.not_found`, `request.*`, `server.error`), o registro central dos catálogos e a conversão de `ErrorKind` em status (tabela de `data-model.md`); os `request.*` usam `Invalid` e mantêm o status original
- [X] T011 Criar em `CC/Errors/` o `IProblemDetailsWriter` único, o `IExceptionHandler`, os status code pages e o `ApiErrorResult` com `Failure`, `Error` e `ValidationError`, seguindo `ApiErrorResult.FieldErrors` e `ApiErrorResult.Extensions` de `data-model.md` (research R1, R6, R7, R11, R12)
- [X] T012 Criar em `CC/Errors/` a localização da requisição, com `ApiErrorLanguages.Supported` e `CurrentCulture` invariante (research R10), e os eventos de cookie para 401 e 403 (research R9)
- [X] T013 Expor `AddApiErrors` e `UseApiErrors` em `CC/ConfigureExtensions.cs` e ajustar a ordem do pipeline em `API/Program.cs`: localização, exception handler, status code pages e só então o restante; conferir T002 e T003 verdes

### Clientes

- [X] T014 [P] Testar em `BO/core/services/api-error.service.spec.ts` a leitura do Problem Details, o corpo inválido (HTML, sem `code`, sem `detail`, status 0), `fieldErrors`, e `notify` com `detail`, com campos desconhecidos e com a mensagem genérica
- [X] T015 Reescrever `BO/core/services/api-error.service.ts` com `code`, `message`, `fieldErrors` e `notify` por `MatSnackBar` (8 s, "Fechar", `politeness: assertive`), conforme `ApiProblem.code` e `ApiProblem.detail` de `data-model.md` e research R13; remover os dicionários `MESSAGES` e `VALIDATION_MESSAGES` e manter `reviewErrorLabel`
- [X] T016 [P] Fixar `accept-language: pt-BR` no proxy `/api` de `Backoffice/src/server.ts` (research R15)

**Checkpoint**: qualquer falha da API pode sair no contrato, e o Backoffice sabe lê-la.

---

## Phase 3: User Story 1 - Saber que a operação falhou e por quê (Priority: P1) 🎯 MVP

**Goal**: nenhuma falha do Backoffice passa como sucesso ou fica sem aviso.

**Independent Test**: provocar uma falha em cada operação do Backoffice e conferir o aviso com a mensagem da API.

### Testes

- [X] T017 [P] [US1] Atualizar `QTests/ExamsControllerTests.cs` e `QTests/StateChangingHandlersTests.cs`: apoio inexistente → 404 `question_support.not_found`; edital inexistente em apoio, imagem e prova → 404; falha do armazenamento → 502 `storage.upload_failed`; reenvio ao IndexNow → 404, 409 e 503 com os códigos do contrato; sucesso com o mesmo JSON de hoje
- [X] T018 [P] [US1] Criar `EX/question-support-editor/question-support-editor-dialog.spec.ts`: falha avisa, mantém o diálogo aberto com o conteúdo e reabilita "Salvar"; sucesso fecha
- [X] T019 [P] [US1] Atualizar os specs das telas de T023 a T026: ação com falha chama `notify`, conflito decidido pelo `code`, carregamento com falha mostra aviso; criar `EX/upload-exam-files/upload-exam-files-dialog.spec.ts`
- [X] T066 [P] [US1] Atualizar para `ApiErrorResult` os testes de controllers em `QTests/`: `AiConsultations`, `AiPrompts`, `AiPromptComplements`, `DuplicateQuestions`, `QuestionReviews`, `QuestionReviewItemEndpoints` e o painel em `AnalyticsControllerTests.cs` (`analytics.invalid_period`)

### Backend

- [X] T020 [US1] Trocar os textos fixos por definições nos handlers de `Q.Application/Commands/` usados pelo Backoffice: `CreateQuestion`, `UpdateQuestion`, `CreateQuestionSupport`, `UpdateQuestionSupport`, `UploadExamFiles` e `UploadQuestionImages` (inclusive a exceção de tipo de imagem, com texto fixo)
- [X] T021 [US1] Fazer `API/Controllers/Backoffice/ExamsController.cs` devolver `ApiErrorResult` em todas as falhas, com `[ApiController]`, e atualizar os `ProducesResponseType`; configurar em `CC/Errors/` as opções de `[ApiController]` da research R8 (texto localizado por campo, `request.invalid`, sem obrigatoriedade implícita)
- [X] T047 [P] [US1] Converter `API/Controllers/Backoffice/AiPromptsController.cs`, `AiPromptComplementsController.cs`, `AiPromptHttp.cs`, `AiConsultationsController.cs` e `AnalyticsController.cs`, sem `try/catch` de validação
- [X] T048 [P] [US1] Converter `API/Controllers/Backoffice/QuestionReviewsController.cs` e `DuplicateQuestionsController.cs`, mantendo `questionIds` e o SSE

### Backoffice

- [X] T022 [US1] Fazer `EX/question-support-editor/question-support-editor-dialog.ts` e `.html` avisar a falha, bloquear envio repetido e continuar aberto
- [X] T023 [P] [US1] Passar as falhas de ação para `notify` em `EX/question-editor/question-editor-dialog.ts` e `.html`, `EX/upload-exam-files/upload-exam-files-dialog.ts` e `EX/image-picker-dialog/image-picker-dialog.ts`, sem textos por status
- [X] T024 [P] [US1] Passar as falhas de ação para `notify` em `EX/question-review-dialog/question-review-dialog.ts`, `EX/question-review-dialog/review-panel/review-panel.ts`, `EX/question-unify-dialog/question-unify-dialog.ts` e `EX/question-unify-dialog/duplicate-group/duplicate-group.ts`, mantendo os avisos de sucesso e os fluxos por `code`
- [X] T025 [P] [US1] Passar as falhas de ação para `notify` em `BO/modules/ai/views/ai-prompt-editor/ai-prompt-editor.ts`, `ai-prompt-detail/ai-prompt-detail.ts` e `components/prompt-complements/prompt-complements.ts`; o cartão de conflito com "Carregar versão nova" continua
- [X] T026 [P] [US1] Avisar falhas de carregamento em `BO/modules/exams/views/exam-list/exam-list.ts`, `BO/modules/exams/views/exam-details/exam-details.ts`, `EX/questions-manager-component/questions-manager-component.ts` e `BO/modules/analytics/views/analytics-dashboard/analytics-dashboard.ts`, e de publicação e reenvio em `EX/public-notice.component/public-notice.component.ts` e no mesmo `questions-manager-component.ts` (503 decidido por `index_now.queue_unavailable`)
- [X] T027 [US1] Procurar em `BO/` todo `subscribe` de chamada HTTP sem `error` e tratar os que faltarem, exceto verificação de sessão e logout

**Checkpoint**: MVP; o falso sucesso dos textos de apoio acabou. As mensagens por campo só ficam em português na US2 (T031, T032).

---

## Phase 4: User Story 2 - Corrigir o formulário sem perder o que foi digitado (Priority: P1)

**Goal**: cada campo inválido fica destacado com a sua mensagem, e só a sessão expirada descarta o conteúdo.

**Independent Test**: enviar dados recusados só pela API em cada diálogo, corrigir e enviar de novo; apagar o cookie e salvar.

### Testes

- [X] T028 [P] [US2] Testar as mensagens em português dos validators de Questions e de IA em `QTests/ValidationMessagesTests.cs` e `AiTests/ValidationMessagesTests.cs`, com limites preenchidos; ajustar os testes que comparam textos em inglês
- [X] T029 [P] [US2] Testar em `BO/core/interceptors/session-expired.interceptor.spec.ts`: `auth.required` limpa o usuário, fecha diálogos, avisa uma vez e navega com `returnUrl`; 401 de login e `/api/identity/me` são ignorados; nada no servidor; a trava é liberada após a navegação, mesmo cancelada
- [X] T030 [P] [US2] Testar o destaque de campo, o campo fora da tela no snackbar e a limpeza após novo envio nos specs de `EX/question-editor/`, `EX/question-support-editor/`, `EX/image-picker-dialog/` e `BO/modules/ai/views/ai-prompt-editor/`, e em `EX/upload-exam-files/`
- [X] T063 [P] [US2] Testar a FR-030 em `QTests/QuestionContentValidationTests.cs`: número zero, enunciado, alternativa e texto de apoio vazios ou só com marcação; só imagem e só fórmula aceitos; alternativas nulas aceitas; corpo `{}` em questão e apoio → `validation.failed`, não 500; chaves `question.choices[0].explanation`, `questionSupportDto.content` e `questionSupport.content`

### Backend

- [X] T031 [P] [US2] Trocar `WithMessage` por `WithLocalizedMessage` nos validators de `Q.Application/Commands/` e `Q.Application/Queries/`, exceto `CreateQuestionIssueCommand` (US3); dar mensagem às regras encadeadas que hoje usam o texto padrão (`RequestPublicNoticeReview`, `GetDuplicateQuestionGroups` e as demais que T044 apontar)
- [X] T032 [P] [US2] Fazer o mesmo nos validators de `AI.Application/Prompts/`, inclusive as regras compartilhadas `PromptContent` e `ExpectedRevision`; `RunAiConsultationCommandValidator` continua em inglês (research R4)
- [X] T064 [US2] Validar o conteúdo essencial em `CreateQuestionCommand`, `UpdateQuestionCommand`, `CreateQuestionSupportCommand` e `UpdateQuestionSupportCommand` de `Q.Application/Commands/`, conforme `QuestionDto.QuestionNumber`, `QuestionDto.Statement`, `Choice.Explanation` e `QuestionSupportDto.Content` de `data-model.md` e research R20, sem exceção quando o objeto é nulo; completar os dados dos testes existentes que criam questões sem conteúdo

### Backoffice

- [X] T033 [US2] Criar `BO/shared/forms/field-error-state-matcher.ts` e aplicar o destaque em `EX/question-editor/question-editor-dialog.ts` e `.html`, inclusive nos editores de conteúdo; indicar a aba que tem erro
- [X] T034 [P] [US2] Destacar os campos em `EX/question-support-editor/`, `EX/upload-exam-files/` e `EX/image-picker-dialog/`, conforme `contracts/clients-ui.md`
- [X] T035 [P] [US2] Destacar `content`, `description`, `title` e `category` em `BO/modules/ai/views/ai-prompt-editor/ai-prompt-editor.ts` e `.html`
- [X] T036 [US2] Criar `BO/core/interceptors/session-expired.interceptor.ts`, registrá-lo em `BO/app.config.ts`, expor a limpeza do usuário em `BO/modules/login/auth.service.ts` e fazer `notify` ignorar `auth.required` (FR-029, research R14)

**Checkpoint**: as duas histórias P1 estão completas.

---

## Phase 5: User Story 3 - Estudante entende por que o envio não foi aceito (Priority: P2)

**Goal**: contato e sinalização mostram as mensagens da API.

**Independent Test**: enviar cada formulário com dados que só a API recusa e conferir a mensagem no campo, com os valores preservados.

### Testes

- [X] T037 [P] [US3] Testar em `FE/lib/api/api-request-error.test.ts` a leitura do Problem Details, o corpo inválido, `toFormErrors` (campo conhecido, desconhecido, várias mensagens, falha de rede) e a ausência de `traceId`; testar em `FE/lib/server/api.test.ts` que `apiFetch` envia `Accept-Language: pt-BR` e preserva os demais cabeçalhos
- [X] T038 [P] [US3] Testar contato e sinalização no pipeline em `IdTests/PublicFormErrorsTests.cs` e atualizar `QTests/CreateQuestionIssueCommandHandlerTests.cs`: mensagem curta, questão inexistente → 404, sem descrição → aceita, descrição acima de 500 → recusada, `QuestionId` só na rota, JSON inválido → `request.invalid`

### Backend

- [X] T039 [US3] Localizar os validators de `CO.Application/Commands/CreateContactMessage/CreateContactMessageCommand.cs` e `Q.Application/Commands/CreateQuestionIssue/CreateQuestionIssueCommand.cs`, tornar a descrição opcional com até 500 caracteres (research R17) e usar `question.not_found` no handler
- [X] T040 [US3] Fazer `API/Controllers/ContactsController.cs` e `API/Controllers/QuestionsController.cs` devolverem `ApiErrorResult`, com `[ApiController]`

### Frontend

- [X] T041 [US3] Criar `FE/lib/server/api.ts` (`apiFetch` com `API_URL` e `Accept-Language: pt-BR`) e usá-lo em `FE/lib/contact/service/contact.service.ts`, `FE/lib/questions/service/question.service.ts`, `FE/lib/server/analytics-proxy.ts` e `FE/routes/sitemap.xml/+server.ts`
- [X] T042 [US3] Ampliar `FE/lib/api/api-request-error.ts` conforme `ApiRequestError.code` e `ApiRequestError.detail` de `data-model.md`, com `toFormErrors`; o `traceId` vai só para o log do servidor
- [X] T043 [US3] Usar `toFormErrors` nas actions de `FE/routes/contact/+page.server.ts` e `FE/routes/questions/[id]/+page.server.ts`, com o status da API, e remover `TOO_MANY_REQUESTS_MESSAGE`

**Checkpoint**: os formulários públicos explicam a recusa.

---

## Phase 6: User Story 4 - Todo erro da API chega no mesmo formato (Priority: P2)

**Goal**: nenhuma resposta de erro fora do contrato.

**Independent Test**: provocar cada tipo de erro em toda a API e conferir formato, `code`, `traceId` e status.

### Testes

- [X] T044 [P] [US4] Criar as varreduras em `CCTests/ErrorContractTests.cs`: nenhum erro montado à mão em `API/Controllers/` (lista da research R6), todo controller com `[ApiController]`, nenhum `WithMessage(`, `AddError("`, `new ValidationFailure(` ou `new ValidationException("` em `*.Application`, e nenhuma regra de validator sem mensagem localizada, fora a exceção da research R4 (research R19)
- [X] T045 [P] [US4] Testar em `CCTests/ErrorCodesTests.cs` que os códigos existentes de `contracts/http-errors.md` continuam com o mesmo status e título
- [X] T046 [P] [US4] Atualizar para `ApiErrorResult` os testes de controllers em `QTests/` (`Analytics`, na parte pública, e `Questions`) e `IdTests/IdentityControllerTests.cs` e `RateLimitingTests.cs`
- [X] T065 [P] [US4] Testar caminho feliz e principais falhas, com o `code` em `CommandResult.Error`, dos handlers sem teste: `UpdatePublicNotice`, `DeleteQuestionSupport` e as falhas de `UnifyPublicNotice` em `QTests/UnexposedHandlersTests.cs`, e `RegisterUser` em `IdTests/RegisterUserCommandHandlerTests.cs`; conferir também o `code` nas falhas já testadas de `AddExistingQuestionIntoExam`, `UpdateArea`, `UpdateExam` e `DeleteQuestion`

### Implementação

- [X] T049 [P] [US4] Converter `API/Controllers/AnalyticsController.cs` e os handlers de `AN.Application/Commands/`
- [X] T050 [US4] Converter `API/Controllers/IdentityController.cs` com `[ApiController]`, localizar os validators de `ID.Application/Commands/` e usar definições em `LoginCommandHandler.cs` (sem `new ValidationFailure`) e `RegisterUserCommandHandler.cs`; 401, 403 e 423 do login não mudam
- [X] T051 [US4] Fazer `API/Security/RateLimiting.cs` responder pelo escritor central, mantendo `Retry-After`
- [X] T052 [US4] Trocar os textos fixos nos handlers sem endpoint de `Q.Application/Commands/` (`AddExistingQuestionIntoExam`, `UpdateArea`, `UpdateExam`, `UpdatePublicNotice`, `DeleteQuestion`, `DeleteQuestionSupport`, `UnifyPublicNotice`)
- [X] T053 [US4] Remover `API/Http/ApiProblem.cs` e as sobrecargas de `AddError` com texto em `Core/CQRS/CommandHandler.cs`
- [X] T054 [US4] Fazer `BO/modules/login/view/sign-in.component/sign-in.component.ts`, `.html` e o seu spec exibirem a mensagem da API no lugar dos textos por status, com os erros de validação de `email` e `password` destacados no campo (usa o matcher de T033)

**Checkpoint**: contrato único, garantido por teste.

---

## Phase 7: User Story 5 - Informar o erro interno ao suporte (Priority: P3)

**Goal**: o aviso de erro 500 traz um `traceId` que pode ser copiado.

**Independent Test**: provocar um 500, copiar o código e achar o erro no log da API.

- [X] T055 [P] [US5] Testar em `BO/shared/component/error-snackbar/error-snackbar.spec.ts` e em `BO/core/services/api-error.service.spec.ts`: 500 mostra o código, copia e só fecha pela ação; 4xx, 502 e 503 não mostram o código; aviso que chega com o de 500 aberto espera o fechamento, e só o mais recente aparece
- [X] T056 [US5] Criar `BO/shared/component/error-snackbar/error-snackbar.ts` e `.css` ("Copiar código", "Fechar", `Clipboard` do CDK) e usá-lo em `notify` para status 500, sem tempo limite e sem ser substituído por outro aviso (FR-020); nas áreas de carregamento, mostrar o código junto da mensagem

**Checkpoint**: o suporte recebe um código que leva ao log.

---

## Phase 8: User Story 6 - Preparar os erros para outros idiomas (Priority: P3)

**Goal**: um idioma novo entra só com recursos e registro.

**Independent Test**: pedir idiomas suportado, não suportado e nenhum; em teste, registrar um segundo idioma.

- [X] T057 [US6] Testar em `IdTests/ApiErrorLanguageTests.cs`: `pt-BR`, ausente, inválido, não suportado, `pt-PT`, vários com pesos, e um segundo idioma registrado só no teste, para erro e para validação; `CurrentCulture` continua invariante
- [X] T058 [US6] Corrigir em `CC/Errors/` o que T057 revelar, sem tocar em handlers, validators ou controllers

**Checkpoint**: todas as histórias completas.

---

## Phase 9: Polish & Cross-Cutting Concerns

- [X] T059 [P] Escrever `Backend/docs/003-contrato-de-erros/README.md`: formato, códigos, como criar um erro, como incluir um idioma, mudanças de status e "nenhuma configuração nova"; apontar para ele em `Backend/readme.md`
- [X] T060 [P] Revisar os textos de todos os `Errors.resx` contra FR-012: clareza, tom único, limites com valor, nenhum nome interno
- [X] T061 Propor ao usuário a emenda PATCH de `.specify/memory/constitution.md` por `/speckit-constitution`: retirar o "Status: ainda não implementado" e o parágrafo "Migração (emenda 2.0.0)"
- [X] T062 Rodar os portões do `CLAUDE.md` nas três aplicações e os cenários de `specs/003-contrato-de-erros/quickstart.md`; registrar o que não puder ser executado
- [X] T067 Quando o usuário pedir, abrir o PR com `Closes #3`, o que muda, como foi testado e os princípios afetados; trocar `status:in-progress` por `status:review`

---

## Dependencies & Execution Order

### Entre fases

- **Setup → Foundational → histórias → Polish**.
- **US1**, **US3** e **US4** dependem só da Foundational, com uma exceção: as opções de `[ApiController]` (T021) vêm antes de T040 e T050.
- **T047 e T048** vêm antes de T024–T026: sem o `detail` da API, essas telas mostrariam só a mensagem genérica. **T066** vem antes das duas.
- **T064** vem depois de T031 (mesmos arquivos) e antes do teste manual de T033 e T034. **T065** vem antes de T050 e T052. **T054** vem depois de T033 e T050.
- **US2** vem depois da US1: altera os mesmos diálogos.
- **US5** depende de T015; **US6**, de T012.
- **T053** exige T020, T039 e T047–T052; as varreduras de T044 só ficam verdes depois dela e de T031, T032 e T064.

```text
Setup → Foundational ─┬─ US1 ─── US2 ─┐
                      ├─ US3 ─────────┼─ T053 (US4) → Polish
                      ├─ US4 ─────────┤
                      ├─ US5 ─────────┤
                      └─ US6 ─────────┘
```

### Dentro da Foundational

T004 → T005 e T006–T009 → T010 → T011 → T012 → T013. T014 → T015. T016 é independente.

## Parallel Example

```text
Foundational: T006, T007, T008 e T009 (um módulo cada); T014–T016 junto com o backend
US1:          T017, T018, T019 e T066; T047 e T048; depois T023, T024, T025 e T026
US2:          T028, T029, T030 e T063; depois T031 e T032; T064 após T031; T034 e T035 após T033
US3:          T037 e T038
US4:          T044, T045, T046 e T065; depois T049
US5:          independente das demais após T015
```

## Implementation Strategy

1. **MVP**: Setup, Foundational e US1. Já elimina as falhas apresentadas como sucesso.
2. **Incrementos**: US2, US3, US4, US5 e US6, cada um validado no seu checkpoint.
3. **Entrega**: um único PR com tudo, como pede a issue; os checkpoints servem para commits e validação, não para publicar em partes.
4. **Commits**: um por etapa coesa (núcleo, módulos, controllers, Backoffice, Frontend), só quando o usuário pedir.
