# Tasks: Gestão de prompts de IA no Backoffice

**Input**: Design documents from `specs/042-gestao-de-prompts-de-ia/`

**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/ (http-api.md, backoffice-ui.md), quickstart.md

**Issue**: #42

**Tests**: incluídos. A constituição (princípio IV) exige testes de domínio e de command handlers que alteram estado; o Backoffice tem lógica pura (Markdown, diff, editor) que justifica testes Vitest. Em cada fase, os testes vêm antes da implementação e devem falhar primeiro.

**Organization**: tarefas agrupadas por user story, para implementar e testar cada uma de forma independente.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: pode rodar em paralelo (arquivos diferentes, sem dependência de tarefa incompleta)
- **[Story]**: user story da tarefa (US1–US3)

## Path Conventions

- Backend: `Backend/src/` (`Core/`, `Modules/AI/`, `Web/Estudaki.Api/`, `Tests/`)
- Backoffice: `Backoffice/src/app/` (`core`, `shared`, `modules/ai`)
- Abreviações nos caminhos: `AI.` = `Backend/src/Modules/AI/Estudaki.Modules.Ai.`, `AiTests/` = `Backend/src/Tests/Estudaki.Modules.Ai.Tests/`, `BO/` = `Backoffice/src/app/`

## Regras para quem implementa

- Nenhum projeto .NET novo e nada a mudar no `.slnx`.
- Nenhuma migration: o Postgres não muda; o Mongo é ampliado sob demanda (research R1, R4).
- Nenhuma biblioteca nova (npm ou NuGet). Markdown e diff são código próprio (research R9, R10).
- Código, logs e `title` de erro em inglês; textos do Backoffice em português; erros com `code` via `ApiProblem` (`contracts/http-api.md`).
- Logs de save/revert: só `{PromptName}`, `{FromHash}`, `{ToHash}`, `{Outcome}`; nunca o texto do prompt nem a autoria (princípio VII).

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: limpeza do CRUD antigo e referências do projeto de testes.

- [X] T001 Remover o CRUD antigo de prompts (research R11): `AI.Application/Commands/{AIPromptCommandResult,CreateAIPromptCommand,CreateAIPromptCommandHandler,UpdateAIPromptCommand,UpdateAIPromptCommandHandler,DeleteAIPromptCommand,DeleteAIPromptCommandHandler}.cs`, `AI.Application/Queries/GetAllAIPromptsQuery*.cs`, `AI.Application/DTOs/AIPromptDto.cs`; trocar as âncoras de `AddValidatorsFromAssembly`/`AddCQRSHandlers` em `AI.Infrastructure/ServiceCollectionExtensions.cs` por um tipo que continua existindo (ex.: `RunAiConsultationCommand`); remover os testes de prompt (`CreatingAPromptWithAnExistingNameFails`, `CreatingANewPromptStoresIt`, `UpdatingAPromptChangesItsContent`, `DeletingAPromptRemovesIt` e o de update/delete de prompt inexistente) e o `FakeAiRepository` sem uso em `Backend/src/Tests/Estudaki.Modules.Questions.Tests/StateChangingHandlersTests.cs`; confirmar com `dotnet build Backend/src/EstudaKi.slnx`
- [X] T002 Adicionar ao projeto `AiTests/Estudaki.Modules.Ai.Tests.csproj` a referência a `AI.Infrastructure` com `dotnet add reference` (necessária para T005; os testes do controller ficam em `Questions.Tests`, onde já estão os dos outros controllers)

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: hash único, modelo de versões com início preguiçoso do histórico, catálogo, repositórios, códigos de erro, controller, e no Backoffice o model, o service, o Markdown, o diff e a navegação. Tudo isso é usado pelas três stories.

**⚠️ CRITICAL**: nenhuma user story começa antes do fim desta fase.

### Testes (escrever primeiro, devem falhar)

- [X] T003 [P] Testes de `PromptHash.Compute` em `AiTests/PromptHashTests.cs`: SHA-256 de UTF-8 em hex minúsculo (64 caracteres) para um texto conhecido; o `RunAiConsultationCommandHandler` grava em `AiConsultation.PromptHash` o mesmo valor de `PromptHash.Compute(prompt)` (estender `AiTests/RunAiConsultationCommandHandlerTests.cs`)
- [X] T004 [P] Testes do início do histórico em `AiTests/AIPromptTests.cs` (data-model.md, "Documento legado" e `AIPrompt.Versions`, `AIPrompt.CurrentHash`, `AIPrompt.Revision`): documento legado sem `Versions` expõe uma versão virtual com `Hash = PromptHash.Compute(Content)`, `Text` idêntico a `Content` (sem normalizar `\r\n`, research R3), `CreatedBy = null`, `CreatedAt = UpdatedAt ?? CreatedAt` e uma troca `HistoryStart`; `Revision` = 0
- [X] T005 [P] Testes de persistência em `AiTests/AIPromptPersistenceTests.cs`, sem servidor, no modelo de `Backend/src/Tests/Estudaki.Modules.Questions.Tests/QuestionRepositoryUpdateTests.cs`: o filtro da escrita condicional renderizado com `expectedRevision = 0` aceita `Revision` igual a 0 ou ausente, e com 4 exige exatamente 4 (research R5); documento BSON legado, sem os campos novos, é lido com `Revision = 0` e histórico virtual; campo desconhecido não impede a leitura (research R16)
- [X] T006 [P] Testes de `parsePromptMarkdown` em `BO/modules/ai/services/prompt-markdown.spec.ts` (research R9): títulos `#`–`######`, listas `-`/`*`/`1.`, `**negrito**`, `*itálico*`, `` `código` ``, bloco cercado ```` ``` ```` com linguagem opcional, parágrafos; HTML no texto continua texto (nenhum nó HTML gerado); bloco sem fechamento vira bloco de código até o fim e gera o aviso `unclosedCodeBlock`
- [X] T007 [P] Testes de `diffLines` em `BO/modules/ai/services/text-diff.spec.ts` (research R10): textos iguais → só `equal`; linha incluída, removida e trocada; prefixo/sufixo comuns preservados; texto vazio de um lado; 2.000 linhas diferentes em menos de 500 ms

### Backend: domínio e catálogo

- [X] T008 [P] Criar `PromptHash` (static `Compute(string text)`: SHA-256 de UTF-8, `Convert.ToHexStringLower`) e `ShortLength = 12` em `AI.Domain/Entities/PromptHash.cs`; em `AI.Application/Consultations/RunAiConsultationCommandHandler.cs` remover o `Sha256` privado e usar `PromptHash.Compute` (research R2)
- [X] T009 [P] Criar `AIPromptVersion` (data-model.md `AIPromptVersion.Hash`, `.Text`, `.CreatedAt`, `.CreatedBy`; setters privados, construtor para o driver) em `AI.Domain/Entities/AIPromptVersion.cs` e `AIPromptChange` + enum `AIPromptChangeReason` (data-model.md `AIPromptChange.FromHash`, `.ToHash`, `.Reason`, `.ChangedAt`, `.ChangedBy`) em `AI.Domain/Entities/AIPromptChange.cs`
- [X] T010 Ampliar `AIPrompt` em `AI.Domain/Entities/AIPrompt.cs` (depende de T008, T009): campos data-model.md `AIPrompt.CurrentHash`, `AIPrompt.Revision`, `AIPrompt.Versions`, `AIPrompt.Changes` (listas só de leitura para fora); constantes `MaxContentLength = 50_000` e `MaxDescriptionLength = 500` (data-model.md `AIPromptVersion.Text`, `AIPrompt.Description`); propriedades de leitura `History`/`EffectiveCurrentHash` que devolvem a versão e a troca virtuais de início para documento legado (research R4); método privado `EnsureHistory(now)` que materializa a versão e a troca `HistoryStart`; manter o construtor público atual (representa o documento legado, usado pelos testes) e `Deactivate()` (simula a situação "inativo" herdada); remover `UpdateContent` e `Activate` (substituídos por `Save`/`Revert` nas stories) e os testes deles em `Backend/src/Tests/Estudaki.Modules.Questions.Tests/DomainRulesTests.cs` (os testes de `AIPrompt` passam a viver em `AiTests/AIPromptTests.cs`). Nenhum atributo do MongoDB nas entidades (princípio II). Leitura `InUseSince`/`InUseBy`, da última troca (data-model.md "Entrada em uso")
- [X] T011 Criar `AiMongoMappings.RegisterMappings()` em `AI.Infrastructure/Data/Mappings/AiMongoMappings.cs`, no modelo de `Backend/src/Modules/Questions/Estudaki.Modules.Questions.Infrastructure/Data/Mappings/MongoDbMappings.cs` (registro único e seguro entre threads): `AIPrompt` ignora campos desconhecidos (research R16) e `AIPromptChange.Reason` é gravado como texto (data-model.md `AIPromptChange.Reason`, research R14); chamar em `AI.Infrastructure/ServiceCollectionExtensions.cs`. Depende de T010; faz passar os casos de leitura de T005
- [X] T012 [P] Adicionar `KnownPrompts` (`IReadOnlyList<(string PromptName, AiConsultationType Type)>`, um item por valor de `AiConsultationType` via `PromptName(type)`; nomes conforme data-model.md `AIPrompt.Name`) e `IsKnown(string name)` em `Backend/src/Core/Estudaki.Commons.Core/AI/Consultations/AiConsultationPrompts.cs` (research R6)

### Backend: Application e repositórios

- [X] T013 Criar a pasta `AI.Application/Prompts/` com: `AIPromptStatus` (`InUse | Inactive | NotRegistered | NotUsed`, data-model.md "Catálogo e situação"), `AIPromptErrors` (constantes `ai_prompt.not_found`, `ai_prompt.version_not_found`, `ai_prompt.read_only`, `ai_prompt.already_current`, `ai_prompt.conflict`), `AIPromptCatalog` (resolve situação e `editable` a partir de `AiConsultationPrompts.KnownPrompts` + documento) e os DTOs de resposta `AIPromptSummaryDto` e `AIPromptDetailDto` (campos de `contracts/http-api.md` §1 e §2; `status` e `consultationType` como `string`, preenchidos com `ToString()`, research R14) em `AI.Application/Prompts/AIPromptModels.cs`
- [X] T014 Ampliar `IAiRepository` em `AI.Application/Interfaces/IAiRepository.cs`: `FindByNameAsync(name)` (inclui inativos; primeiro por nome, research R5), `AddAsync(prompt)` e `TryReplaceAsync(prompt, expectedRevision) → bool` (`ReplaceOne` filtrado por `Id` + `Revision`; com `expectedRevision = 0`, o filtro aceita também o campo ausente, research R5; expor o filtro como método `internal`/`public static` para T005); manter `GetByNameAsync` (só ativos) para o fluxo da #15; implementar em `AI.Infrastructure/Repository/AIRepository.cs` e no fake `AiTests/Fakes/FakePromptRepository.cs` (faz passar os casos de filtro de T005)
- [X] T015 [P] Adicionar `CountByPromptHashAsync(string promptName, CancellationToken)` → `IReadOnlyDictionary<string, long>` em `AI.Application/Interfaces/IAiConsultationRepository.cs` (data-model.md "Consulta de IA"; `GROUP BY PromptHash`, `PromptHash` não nulo, todos os status; research R7), implementar em `AI.Infrastructure/Repository/AiConsultationRepository.cs` e no fake `InMemoryAiConsultationRepository` de `AiTests/Fakes/AiFakes.cs`

### Backend: API

- [X] T016 Criar `AiPromptsController` fino em `Backend/src/Web/Estudaki.Api/Controllers/Backoffice/AiPromptsController.cs`: `[ApiController]`, `[Route("api/ai/prompts")]`, `[Authorize(Roles = "Admin,Backoffice")]` (FR-002); helpers privados `CurrentUser()` (`User.Identity?.Name ?? NameIdentifier ?? "unknown"`, research R8), validação de `{name}` (`^[a-z0-9-]{1,80}$`) e `{hash}` (`^[0-9a-f]{64}$`) com `ApiProblem.Validation`, e mapeamento de `AIPromptErrors` → status (404/409) com `ApiProblem.Result` (`contracts/http-api.md`). As actions entram nas stories

### Backoffice: base

- [X] T017 [P] Criar os tipos de `contracts/http-api.md` (`AiPromptSummary`, `AiPromptDetail`, `AiPromptStatus`, `AiPromptSaveRequest`, `AiPromptSaveResult`, `AiPromptHistory`, `AiPromptVersion`, `AiPromptChange`, `AiPromptRevertRequest`) e os rótulos em português de `status`, `consultationType` e `reason` (`contracts/backoffice-ui.md`, "Rótulos") em `BO/modules/ai/models/ai-prompt.ts`; `shortHash(hash)` com 12 caracteres
- [X] T018 [P] Implementar `parsePromptMarkdown(text) → { blocks, warnings }` em `BO/modules/ai/services/prompt-markdown.ts` (faz T006 passar)
- [X] T019 [P] Implementar `diffLines(before, after)` em `BO/modules/ai/services/text-diff.ts` (LCS por linha com corte de prefixo/sufixo; faz T007 passar)
- [X] T020 Criar o componente standalone `PromptMarkdownView` (`input` `text`, alternância "Formatado / Texto puro", renderização dos blocos por `@for`/`@switch`, sem `innerHTML`) em `BO/modules/ai/views/components/prompt-markdown-view/` (depende de T018)
- [X] T021 Criar o componente standalone `TextDiffView` (`input` `before`/`after`, `computed` com `diffLines`, linhas `+` verdes e `-` vermelhas, mensagem "Sem diferenças no texto" quando tudo `equal`) em `BO/modules/ai/views/components/text-diff-view/` (depende de T019)
- [X] T022 Criar `AiPromptService` em `BO/modules/ai/services/ai-prompt.service.ts` com `list()`, `get(name)`, `save(name, request)`, `history(name)`, `version(name, hash)`, `revert(name, request)` (rotas de `contracts/http-api.md`, base de URL igual à de `ai-usage.service.ts`) e testes de URL/método/corpo em `ai-prompt.service.spec.ts`, seguindo `ai-usage.service.spec.ts` (depende de T017)
- [X] T023 [P] Adicionar as traduções `ai_prompt.*` e as mensagens de validação por campo (`content`, `description`) de `contracts/http-api.md` ("Traduções no Backoffice") em `BO/core/services/api-error.service.ts`: hoje `message()` só lê `code`, então `validation.failed` precisa ler também as chaves de `errors` (`content`, `description`; research R15), sem mudar o resultado dos outros códigos; casos em `api-error.service.spec.ts`
- [X] T024 [P] Criar o diálogo standalone `ConfirmDialog` (título, texto e rótulo do botão por `MAT_DIALOG_DATA`; fecha com `true` ou `false`) em `BO/modules/ai/views/components/confirm-dialog/`, usado na reativação (T043), no descarte (T044) e na volta de versão (T053)

**Checkpoint**: base pronta; `dotnet build`, `dotnet test` e `npm test -- --watch=false` verdes.

---

## Phase 3: User Story 1 - Ver os prompts e o texto em uso (Priority: P1) 🎯 MVP

**Goal**: IA → Prompts lista todos os prompts com situação e versão em uso, e mostra o texto em uso formatado ou puro.

**Independent Test**: com `review-question` cadastrado, abrir a página Prompts e conferir que ele aparece "Em uso", com versão curta igual ao início do `PromptHash` das consultas, e que o texto exibido é idêntico ao do banco (quickstart cenários 1, 2, 11).

### Testes (escrever primeiro, devem falhar)

- [X] T025 [P] [US1] Testes de `GetAIPromptsQueryHandler` e `GetAIPromptQueryHandler` em `AiTests/AIPromptQueriesTests.cs`: catálogo sem documento → `NotRegistered` com campos nulos; documento ativo → `InUse` com `currentHash`, `inUseSince` e `inUseBy` da última troca (autoria nula na versão de início), sem mudar quando só a descrição é editada; documento inativo → `Inactive`; documento fora do catálogo → `NotUsed` e `editable = false`; ordem catálogo primeiro e depois `NotUsed`, por nome; detalhe de nome inexistente → `null`; detalhe `NotRegistered` → `content = null`, `revision = 0`, `maxLength = 50000`
- [X] T026 [P] [US1] Criar `Backend/src/Tests/Estudaki.Modules.Questions.Tests/AiPromptsControllerTests.cs`, com dispatcher falso: classe exige `Admin,Backoffice`; lista e detalhe respondem 200, com `status` e `consultationType` como texto no JSON; nome mal formado → 400 `validation.failed`; prompt inexistente → 404 `ai_prompt.not_found` com `traceId`
- [X] T027 [P] [US1] Testes de `AiPromptList` em `BO/modules/ai/views/ai-prompt-list/ai-prompt-list.spec.ts`: renderiza rótulos de situação e versão curta; aviso "as consultas de IA que dependem dele falham até ele ser cadastrado" para `NotRegistered`/`Inactive`; erro da API vira mensagem traduzida

### Implementação

- [X] T028 [US1] Criar `GetAIPromptsQuery` + handler (lista, `contracts/http-api.md` §1) e `GetAIPromptQuery` + handler (detalhe, §2) em `AI.Application/Prompts/GetAIPromptsQuery.cs` e `AI.Application/Prompts/GetAIPromptQuery.cs`, usando `AIPromptCatalog` e `AIPrompt.History`/`EffectiveCurrentHash`
- [X] T029 [US1] Adicionar `GET /api/ai/prompts` e `GET /api/ai/prompts/{name}` (404 `ai_prompt.not_found`) em `AiPromptsController.cs`
- [X] T030 [P] [US1] Criar `AiPromptList` em `BO/modules/ai/views/ai-prompt-list/` (tabela de `contracts/backoffice-ui.md`, linhas clicáveis para `/ai/prompts/:name`, signals para estado/carregamento/erro, visual alinhado ao `ai-usage`)
- [X] T031 [P] [US1] Criar `AiPromptDetail` em `BO/modules/ai/views/ai-prompt-detail/` com cabeçalho (nome, descrição, para que serve, situação, versão, quando e por quem entrou em uso), `PromptMarkdownView` do texto em uso e botão "Editar" (oculto quando `editable = false`; leva a `/ai/prompts/:name/edit`); para `NotRegistered`, mensagem e botão "Cadastrar primeira versão"
- [X] T032 [US1] Registrar as rotas lazy `ai/prompts` e `ai/prompts/:name` com `backofficeGuard` em `BO/app.routes.ts` e o item **Prompts** abaixo de **Uso de IA** na seção IA de `BO/shared/layouts/base.layout/base.layout.html` (FR-001)

**Checkpoint**: US1 funcional e testável sozinha.

---

## Phase 4: User Story 2 - Editar um prompt com validação e pré-visualização (Priority: P1)

**Goal**: editar texto e descrição com pré-visualização, ver o diff e salvar como nova versão, com recusa de texto inválido e de edição concorrente.

**Independent Test**: editar o `review-question`, salvar, disparar uma revisão por IA e conferir que a consulta nova aponta para o hash novo e as antigas para o anterior (quickstart cenários 3–7, 9, 10, 12).

### Testes (escrever primeiro, devem falhar)

- [X] T033 [P] [US2] Testes de `AIPrompt.Create` e `AIPrompt.Save` em `AiTests/AIPromptTests.cs` (data-model.md "Regras do domínio"): texto novo → `Created`, versão + troca `NewVersion`, `Content`/`CurrentHash` atualizados, `Revision + 1`; texto igual ao em uso → `Unchanged` sem escrita; só descrição → `DescriptionUpdated`; igual ao em uso estando inativo → `Reactivated`, sem versão nem troca nova, também quando o texto legado tem `\r\n` (research R18); igual a versão antiga → `Reused` sem duplicar e troca `ReusedText`; `\r\n` normalizado para `\n` antes do hash; documento legado grava `HistoryStart` antes da nova versão; versões anteriores ficam intactas; `Create` gera versão + troca `NewVersion` com `FromHash = null` e `IsActive = true`
- [X] T034 [P] [US2] Testes em `AiTests/AIPromptPersistenceTests.cs`: prompt com versões e trocas criadas por `Create`/`Save` é gravado em BSON e lido sem perda, com `Reason` como texto (research R14)
- [X] T035 [P] [US2] Testes de `SaveAIPromptCommandHandler` e do validator em `AiTests/SaveAIPromptCommandHandlerTests.cs`: vazio/só espaços e > 50.000 caracteres → falha de validação no campo `content`; descrição > 500 → falha em `description`; `expectedRevision` < 0 → falha em `expectedRevision` (nomes do JSON, research R15); nome fora do catálogo e sem documento → `not_found`; `NotUsed` → `read_only`; `expectedRevision` diferente → `conflict` sem escrita; `TryReplaceAsync` devolvendo `false` (corrida) → `conflict`; `NotRegistered` com `expectedRevision = 0` → cria (`AddAsync`); `Unchanged` não chama o repositório; autoria gravada em `CreatedBy`/`ChangedBy`
- [X] T036 [US2] Em `Backend/src/Tests/Estudaki.Modules.Questions.Tests/AiPromptsControllerTests.cs`: `PUT` com sucesso devolve `outcome` como texto; texto vazio e corpo sem `content` → 400 `validation.failed` com `errors.content`; cada erro de `contracts/http-api.md` §3 → status e `code`; a autoria enviada ao command é o nome da pessoa autenticada (research R8)
- [X] T037 [P] [US2] Testes de `AiPromptEditor` em `BO/modules/ai/views/ai-prompt-editor/ai-prompt-editor.spec.ts`: pré-visualização acompanha a digitação; Salvar desabilitado com vazio ou > 50.000 e aviso não bloqueante de bloco sem fechamento; sem mudança → aviso "O texto não mudou" sem chamar a API; prompt `NotRegistered` abre vazio e envia `expectedRevision = 0`; `409 ai_prompt.conflict` mantém o texto digitado e "Carregar versão nova" atualiza só `revision`/versão em uso; erro de rede mantém o texto; `canDeactivate` pede confirmação com alterações pendentes
- [X] T038 [P] [US2] Testes do botão "Reativar" em `BO/modules/ai/views/ai-prompt-detail/ai-prompt-detail.spec.ts`: aparece só em `Inactive`; pede confirmação; envia texto, descrição e `revision` carregados; em sucesso mostra "Prompt reativado" e recarrega; conflito mostra a mensagem traduzida

### Implementação

- [X] T039 [US2] Implementar `static Create(name, text, description, by, now)` e `Save(text, description, by, now) → AIPromptSaveOutcome` (`Created | Reused | DescriptionUpdated | Unchanged | Reactivated`) em `AI.Domain/Entities/AIPrompt.cs` conforme data-model.md "Regras do domínio" (normalização de quebras de linha, research R3; `AIPromptVersion.Text`, `AIPrompt.Description`, `AIPrompt.Revision`, `AIPrompt.IsActive`, `AIPrompt.Content`, `AIPrompt.CreatedAt`, `AIPrompt.UpdatedAt`)
- [X] T040 [US2] Criar `SaveAIPromptCommand(Name, Content, Description, ExpectedRevision, By)`, o validator (limites de data-model.md `AIPromptVersion.Text` e `AIPrompt.Description`; `ExpectedRevision >= 0`; `OverridePropertyName` com os nomes do JSON, research R15; mensagens em inglês de `contracts/http-api.md` §3) e o handler (catálogo, `read_only`, `conflict`, `Create`/`Save`, `AddAsync`/`TryReplaceAsync`, log estruturado) em `AI.Application/Prompts/SaveAIPromptCommand.cs`; resultado com `outcome` (`string`, research R14) e `AIPromptDetailDto`
- [X] T041 [US2] Adicionar `PUT /api/ai/prompts/{name}` (corpo `content`, `description`, `expectedRevision`, com propriedades anuláveis no request, research R15; `ValidationException` → `ApiProblem.Validation`; erros → 404/409) em `AiPromptsController.cs`
- [X] T042 [US2] Criar `AiPromptEditor` em `BO/modules/ai/views/ai-prompt-editor/` (`contracts/backoffice-ui.md`, "Editor"): `<textarea>` + `PromptMarkdownView` lado a lado, descrição, contador `n / 50.000`, avisos, diálogo de confirmação com `TextDiffView` contra a versão em uso (`MatDialog`), mensagens por `outcome`, tratamento do conflito, estado em signals, `beforeunload` enquanto houver alteração
- [X] T043 [US2] Adicionar o botão "Reativar" ao `AiPromptDetail` em `BO/modules/ai/views/ai-prompt-detail/` (`contracts/backoffice-ui.md`; research R18), com `ConfirmDialog` e `AiPromptService.save`
- [X] T044 [US2] Criar o guard `unsavedChangesGuard` (`CanDeactivateFn` que consulta `hasUnsavedChanges()` do componente e pede confirmação com `ConfirmDialog`) em `BO/modules/ai/views/ai-prompt-editor/unsaved-changes.guard.ts` e registrar a rota lazy `ai/prompts/:name/edit` com `backofficeGuard` e `canDeactivate` em `BO/app.routes.ts`

**Checkpoint**: US1 e US2 funcionam; editar e salvar já valem para a próxima consulta de IA.

---

## Phase 5: User Story 3 - Histórico de versões e volta a uma versão anterior (Priority: P2)

**Goal**: ver todas as versões com uso por consulta, abrir e comparar qualquer uma e voltar para ela.

**Independent Test**: salvar duas versões, voltar para a primeira e conferir que a próxima consulta de IA usa a primeira e que o histórico mostra as duas versões e a troca "Voltar versão" (quickstart cenário 8).

### Testes (escrever primeiro, devem falhar)

- [X] T045 [P] [US3] Testes de `AIPrompt.Revert` em `AiTests/AIPromptTests.cs`: hash inexistente → erro `version_not_found`; hash em uso → `already_current`; hash antigo → passa a ser o em uso, troca `Revert` com autoria, `Content` e `UpdatedAt` atualizados, `IsActive = true`, `Revision + 1`, `InUseSince`/`InUseBy` da volta, nenhuma versão removida; em documento legado, o hash de início é aceito como em uso
- [X] T046 [P] [US3] Testes de `GetAIPromptHistoryQueryHandler`, `GetAIPromptVersionQueryHandler` e `RevertAIPromptCommandHandler` em `AiTests/AIPromptHistoryTests.cs`: versões e trocas da mais recente para a mais antiga; `isCurrent` e `consultations` por hash (fake de `CountByPromptHashAsync`); hashes das consultas fora do histórico em `preHistory`; versão inexistente → `version_not_found`; revert com `expectedRevision` diferente → `conflict`; `NotUsed` → `read_only`
- [X] T047 [US3] Em `Backend/src/Tests/Estudaki.Modules.Questions.Tests/AiPromptsControllerTests.cs`: histórico com `reason` como texto; hash mal formado ou ausente no corpo → 400 `validation.failed` com `errors.hash`; cada erro de `contracts/http-api.md` §4–§6 → status e `code`
- [X] T048 [P] [US3] Testes do histórico no `AiPromptDetail` em `BO/modules/ai/views/ai-prompt-detail/ai-prompt-detail.spec.ts`: lista com selo "Em uso" e contagem; linha "Versões anteriores ao histórico"; "Voltar para esta versão" ausente na em uso; confirmação antes de chamar `revert`; após sucesso recarrega detalhe e histórico

### Implementação

- [X] T049 [US3] Implementar `Revert(hash, by, now)` em `AI.Domain/Entities/AIPrompt.cs` (data-model.md "Regras do domínio"; `AIPromptChange.Reason = Revert`)
- [X] T050 [US3] Criar `GetAIPromptHistoryQuery` + handler (`contracts/http-api.md` §4, cruzando `AIPrompt.History` com `CountByPromptHashAsync`; `reason` como `string`, research R14) em `AI.Application/Prompts/GetAIPromptHistoryQuery.cs` e `GetAIPromptVersionQuery` + handler (§5) em `AI.Application/Prompts/GetAIPromptVersionQuery.cs`
- [X] T051 [US3] Criar `RevertAIPromptCommand(Name, Hash, ExpectedRevision, By)` + validator (nomes do JSON, research R15) + handler (`TryReplaceAsync`, log estruturado) em `AI.Application/Prompts/RevertAIPromptCommand.cs`; resultado com `AIPromptDetailDto`
- [X] T052 [US3] Adicionar `GET /api/ai/prompts/{name}/versions`, `GET /api/ai/prompts/{name}/versions/{hash}` e `POST /api/ai/prompts/{name}/revert` em `AiPromptsController.cs` (erros de `contracts/http-api.md` §4–§6)
- [X] T053 [US3] Adicionar o painel **Histórico** ao `AiPromptDetail` em `BO/modules/ai/views/ai-prompt-detail/` (`contracts/backoffice-ui.md`, "Histórico"): lista de versões, `preHistory`, lista de trocas com rótulos, abrir versão (`PromptMarkdownView` + `TextDiffView` contra a em uso) e "Voltar para esta versão" com `ConfirmDialog` e tratamento de `conflict`/`already_current`

**Checkpoint**: as três stories funcionam de forma independente.

---

## Phase 6: Polish & Cross-Cutting Concerns

- [X] T054 [P] Criar `Backend/docs/042-gestao-de-prompts-de-ia/README.md`, no modelo de `Backend/docs/015-correcao-de-questoes-por-ia/README.md`: endpoints de `contracts/http-api.md`, telas, início preguiçoso do histórico, conflito, normalização de quebras de linha, limite de cadastro simultâneo (research R5), sem configuração nem migration, passo a passo para voltar a imagem da aplicação (research R16) e aviso de que os prompts deixam de ser editados direto no banco (research R17); acrescentar o link em `Backend/readme.md`, junto ao da #15
- [X] T055 [P] Rodar `npm run format` e conferir acessibilidade básica (rótulos `aria-label` nos botões de ícone, foco no diálogo) nas telas novas de `BO/modules/ai/views/`
- [X] T056 Rodar os portões: `dotnet build Backend/src/EstudaKi.slnx`, `dotnet test Backend/src/EstudaKi.slnx`; em `Backoffice/`: `npm run lint`, `npm test -- --watch=false`, `npm run build`
- [X] T057 Validar os cenários de `quickstart.md` em Mongo e Postgres efêmeros próprios (Docker), descartados ao final. O cenário 5 parte de um documento legado sem `Revision` e confirma que a primeira gravação não dá conflito, e compara a contagem por versão com um `GROUP BY` direto no Postgres. Nada é gravado nos bancos do projeto
- [X] T058 Revisar o diff: nada em `Frontend/`, no `Backend/src/EstudaKi.slnx` nem em migrations, nenhuma biblioteca nova e nenhum texto de prompt em logs

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: sem dependências; T001 antes de T002.
- **Foundational (Phase 2)**: depende da Phase 1. Bloqueia todas as stories.
- **US1 (Phase 3)**: depende da Phase 2.
- **US2 (Phase 4)**: depende da Phase 2; a rota de edição parte do `AiPromptDetail` (T031), mas o editor pode ser testado sozinho pela URL.
- **US3 (Phase 5)**: depende da Phase 2; o painel de histórico fica no `AiPromptDetail` (T031). Para o teste independente, precisa de pelo menos duas versões (criadas pela US2 ou inseridas no banco efêmero).
- **Polish (Phase 6)**: depois das stories desejadas.

### Dentro de cada fase

- Testes antes da implementação, falhando primeiro.
- Domínio (`AIPrompt.cs`) → command/query → controller → Backoffice.
- T039 e T049 mexem no mesmo arquivo (`AIPrompt.cs`): não paralelizar entre si nem com T010.
- T029, T041 e T052 mexem no mesmo controller, e T026, T036 e T047 no mesmo arquivo de testes: sequenciais.
- T032 e T044 mexem em `app.routes.ts`: sequenciais.

### Parallel Opportunities

- Phase 2: T003, T004, T005, T006 e T007 juntos; T008, T009, T012 e T015 juntos (T010 e T011 depois); no Backoffice, T017, T018, T019, T023 e T024 juntos.
- US1: T025, T026 e T027 juntos; T030 e T031 juntos.
- US2: T033, T034, T035, T037 e T038 juntos.
- US3: T045, T046 e T048 juntos.
- Backend e Backoffice de uma mesma story podem andar em paralelo depois do contrato (`contracts/http-api.md`).

---

## Parallel Example: User Story 2

```bash
# Testes da US2 juntos:
Task: "T033 Testes de AIPrompt.Create e AIPrompt.Save em AiTests/AIPromptTests.cs"
Task: "T035 Testes de SaveAIPromptCommandHandler em AiTests/SaveAIPromptCommandHandlerTests.cs"
Task: "T037 Testes de AiPromptEditor em BO/modules/ai/views/ai-prompt-editor/ai-prompt-editor.spec.ts"

# Depois, backend e Backoffice em paralelo:
Task: "T039–T041 domínio, command e PUT"
Task: "T042–T044 editor, botão Reativar e guard"
```

---

## Implementation Strategy

### MVP First (User Story 1 Only)

1. Phase 1 + Phase 2.
2. Phase 3 (US1): ver os prompts e o texto em uso sem acessar o banco.
3. **Parar e validar**: quickstart cenários 1, 2 e 11.

### Incremental Delivery

1. Setup + Foundational → base pronta.
2. US1 → leitura (MVP).
3. US2 → edição com versão; já cumpre o objetivo da issue.
4. US3 → histórico e volta de versão.
5. Polish → docs, portões e quickstart; abrir o PR com `Closes #42`.

---

## Notes

- [P] = arquivos diferentes, sem dependência de tarefa incompleta.
- Commits em Conventional Commits em português (`feat(ai): ...`, `feat(backoffice): ...`, `test(ai): ...`).
- No início do `/speckit-implement`, trocar a label `status:spec` por `status:in-progress` na issue #42.
