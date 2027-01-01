# Tasks: Prompts complementares por categoria de prova na revisão por IA

**Input**: Design documents from `specs/049-prompts-complementares-por-categoria/`

**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/ (http-api.md, backoffice-ui.md), quickstart.md

**Issue**: #49

**Tests**: incluídos. A constituição (princípio IV) exige testes de domínio, de command handlers e de consumidores. Em cada fase, os testes vêm antes da implementação e devem falhar primeiro.

**Organization**: tarefas agrupadas por user story, para implementar e testar cada uma de forma independente.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: pode rodar em paralelo (arquivos diferentes, sem dependência de tarefa incompleta)
- **[Story]**: user story da tarefa (US1–US3)

## Path Conventions

- `Core/` = `Backend/src/Core/Estudaki.Commons.Core/AI/Consultations/`
- `AI.` = `Backend/src/Modules/AI/Estudaki.Modules.Ai.`
- `Q.` = `Backend/src/Modules/Questions/Estudaki.Modules.Questions.`
- `API/` = `Backend/src/Web/Estudaki.Api/Controllers/Backoffice/`
- `AiTests/` = `Backend/src/Tests/Estudaki.Modules.Ai.Tests/`; `QTests/` = `Backend/src/Tests/Estudaki.Modules.Questions.Tests/`
- `BO/` = `Backoffice/src/app/`

## Regras para quem implementa

- Nenhum projeto .NET novo, nada a mudar no `.slnx`, nenhuma biblioteca nova (research R18).
- Migration só por `dotnet ef`, nunca editada à mão nem aplicada em banco do projeto; só em Postgres efêmero.
- Código, logs e `title` de erro em inglês; textos do Backoffice em português; erros com `code` via `ApiProblem`.
- Logs com nome do prompt, categoria, hashes e resultado; nunca texto, título ou autoria (princípio VII).
- Compilar com `--artifacts-path` fora do repositório quando a API do usuário estiver rodando.

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: partir de um estado verde.

- [X] T001 Confirmar que `dotnet test Backend/src/EstudaKi.slnx` e, em `Backoffice/`, `npm run lint` e `npm test -- --watch=false` passam antes de qualquer mudança; trocar a label da issue #49 para `status:in-progress`

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: contratos neutros, modelo do complemento, ordem, tabela de uso, repositórios e montador do texto. As três stories dependem disto.

**⚠️ CRITICAL**: nenhuma user story começa antes do fim desta fase.

### Testes (escrever primeiro, devem falhar)

- [X] T002 [P] Testes do complemento em `AiTests/AIPromptComplementTests.cs`: `CreateComplement` gera o nome, a primeira versão, a troca `NewVersion`, `Revision = 1` e respeita `active`; título vazio, só com espaços ou longo demais e categoria fora da lista são recusados; título é gravado sem espaços nas pontas; `Revert` em complemento inativo o mantém inativo; `Save` da #42 em complemento lança `InvalidOperationException`; num padrão, `Save` e `Revert` continuam reativando
- [X] T003 [P] Testes da ordem em `AiTests/AIPromptComplementOrderTests.cs`: `Sort` põe primeiro os de `Names`, depois os demais por `CreatedAt` e `Name`; nomes desconhecidos são ignorados; sem documento, vale a ordem de criação (research R3)
- [X] T004 [P] Testes de `UsePrompt(hash, complements)` em `AiTests/AiConsultationTests.cs`: posições a partir de 1; uma segunda chamada substitui a lista; fora de `Processing` lança (data-model.md, `AiConsultation`)
- [X] T005 [P] Testes de persistência em `AiTests/AIPromptPersistenceTests.cs`, sem servidor: documento sem `Complement` é lido com `null`; complemento vai e volta com `ConsultationType` em texto; `AIPromptComplementOrder` usa o texto de `Id` como `_id`; o filtro de exclusão exige `Id` e `Revision`; o filtro de complementos por tipo e categoria não traz padrões
- [X] T006 [P] Testes do montador em `AiTests/AIPromptAssemblerTests.cs` (research R6, R7): sem complemento ativo, `Instructions` é idêntico ao texto do padrão, inclusive `\r\n` e espaços no fim; categoria `null` ou desconhecida idem; com dois ativos e um inativo, o texto é exatamente o formato da R6, na ordem, sem o inativo e sem títulos; padrão ausente ou inativo → `null`; `DefaultHash` é o hash só do padrão
- [X] T007 [P] Teste em `QTests/AiConsultationCategoriesTests.cs`: `AiConsultationPrompts.Categories(QuestionReview)` tem exatamente os valores de `ExamCategories`, lidos por reflexão (research R5)

### Implementação

- [X] T008 [P] Em `Core/AiConsultationPrompts.cs`, criar `Categories(type)` e `ComplementRule(type)`, com a regra de precedência em português da research R7 (cita `MainArea`, `SubAreas`, o mínimo de subáreas e a regra de não remover nem renomear; mantém o limite de 120 caracteres, `ReviewNotes`, a estrutura do texto e o formato da resposta)
- [X] T009 [P] Em `Core/AiConsultationRequested.cs`, adicionar `Category` (data-model.md `AiConsultationRequested.Category`); em `Core/AiConsultationRecord.cs`, adicionar `Instructions` e `Complements` (data-model.md `AiConsultationRecord.Instructions`, `AiConsultationRecord.Complements`) e a classe `AiConsultationRecordComplement`
- [X] T010 Criar `AI.Domain/Entities/AIPromptComplement.cs` (data-model.md `AIPromptComplement.ConsultationType`, `AIPromptComplement.Category`, `AIPromptComplement.Title`) e ampliar `AI.Domain/Entities/AIPrompt.cs`: `Complement`, `CreateComplement` e reativação só no padrão (data-model.md `AIPrompt.Complement`, `AIPrompt.Name`, `AIPrompt.Description`, `AIPrompt.IsActive`; research R2). Depende de T008
- [X] T011 [P] Criar `AI.Domain/Entities/AIPromptComplementOrder.cs` na coleção `ai_prompt_complement_orders`, com `Sort` (data-model.md `AIPromptComplementOrder.Id`, `AIPromptComplementOrder.Names`, `AIPromptComplementOrder.Revision`); não herda de `Entity`, que exige ObjectId
- [X] T012 [P] Criar `AI.Domain/Entities/AiConsultationComplement.cs` (data-model.md `AiConsultationComplement.ConsultationId`, `AiConsultationComplement.Position`, `AiConsultationComplement.PromptName`, `AiConsultationComplement.Title`, `AiConsultationComplement.PromptHash`) e ampliar `UsePrompt` em `AI.Domain/Entities/AiConsultation.cs` (data-model.md `AiConsultation.PromptHash`: continua sendo o do padrão)
- [X] T013 Mapear `AIPromptComplement` e `AIPromptComplementOrder` em `AI.Infrastructure/Data/Mappings/AiMongoMappings.cs`, com enum em texto e campos desconhecidos ignorados
- [X] T014 Mapear `Ai.ConsultationComplements` em `AI.Infrastructure/Data/AiDbContext.cs` (chaves, cascata, tamanhos e índice do data-model.md) e gerar a migration `AddConsultationComplements` com `dotnet ef migrations add`; conferir que ela só cria a tabela e o índice
- [X] T015 Em `AI.Application/Interfaces/IAiRepository.cs` e `AI.Infrastructure/Repository/AIRepository.cs`, criar `GetComplementsAsync(type, category?)` e `TryDeleteAsync(id, expectedRevision)`; criar `AI.Application/Interfaces/IAIPromptComplementOrderRepository.cs` e `AI.Infrastructure/Repository/AIPromptComplementOrderRepository.cs` com `GetAsync` e `TrySaveAsync(order, expectedRevision)`, em que chave duplicada na primeira gravação devolve `false`; registrar em `AI.Infrastructure/ServiceCollectionExtensions.cs`
- [X] T016 Em `AI.Application/Interfaces/IAiConsultationRepository.cs` e `AI.Infrastructure/Repository/AiConsultationRepository.cs`, carregar os complementos em `GetAsync`, gravar a substituição deles em `UpdateAsync` e criar `CountComplementByPromptHashAsync(name)` (qualquer situação da consulta); ao terminar, conferir a substituição numa retomada em Postgres efêmero (quickstart 14)
- [X] T017 Criar `AI.Application/Prompts/AIPromptAssembler.cs` (data-model.md, "Montagem"; research R6) e registrá-lo em `AI.Infrastructure/ServiceCollectionExtensions.cs`
- [X] T018 Atualizar os fakes `AiTests/Fakes/FakePromptRepository.cs` e `AiTests/Fakes/AiFakes.cs` com os métodos novos e um repositório de ordem em memória; T002–T007 passam

**Checkpoint**: modelo, tabela e montador prontos; nada muda ainda para quem usa.

---

## Phase 3: User Story 1 - Cadastrar um complemento e vê-lo valer na revisão (Priority: P1) 🎯 MVP

**Goal**: criar um complemento por categoria e a revisão por IA usá-lo depois do prompt padrão, com a categoria do edital.

**Independent Test**: criar um complemento para Exame da Ordem, revisar uma questão da OAB e uma de concurso público, e conferir nos registros que só a primeira recebeu o complemento, depois do texto do padrão (quickstart 1 a 5).

### Testes (escrever primeiro, devem falhar)

- [X] T019 [P] [US1] Testes de `RunAiConsultationCommandHandler` em `AiTests/RunAiConsultationCommandHandlerTests.cs`: com categoria e complementos ativos, a IA recebe `Instructions` do montador; o uso é gravado antes da chamada ao provedor; `PromptHash` e `PromptText` são os do padrão; o registro traz `Instructions` e `Complements`; sem complementos, o texto enviado não muda e `Instructions` fica nulo; padrão ausente ou inativo → `prompt_not_found` mesmo com complementos; a retomada troca os complementos gravados; falha do provedor mantém o uso gravado; categoria nula ou não reconhecida → só o padrão, sem falhar
- [X] T020 [P] [US1] Testes de criação e listagem em `AiTests/CreateAIPromptComplementCommandHandlerTests.cs` e `AiTests/GetAIPromptComplementsQueryHandlerTests.cs`: caminho feliz; título repetido com outra caixa na mesma categoria → `title_taken`, em outra categoria → aceito; `prompt` desconhecido → `not_found`; campos inválidos por nome do JSON; permitido com o padrão ausente; a lista traz as cinco categorias na ordem do catálogo, inclusive vazias, com ativos e inativos na ordem efetiva
- [X] T021 [P] [US1] Testes em `AiTests/AIPromptQueriesTests.cs` e `AiTests/AIPromptHistoryTests.cs`: a lista de prompts não traz complementos; o detalhe de um complemento traz `complement`, `editable` verdadeiro e situação `InUse` ou `Inactive`; `canDelete` é falso com qualquer uso; o histórico e o texto de versão de um complemento funcionam e contam os usos dele; `SaveAIPromptCommand` em complemento → `read_only`
- [X] T022 [P] [US1] Testes em `QTests/RequestQuestionReviewCommandHandlerTests.cs`: o pedido leva a categoria do edital da questão, inclusive quando ela está em vários cadernos dele; edital não encontrado → `Category` nula e a revisão é enviada (research R11)
- [X] T023 [P] [US1] Teste em `QTests/RequestPublicNoticeReviewCommandHandlerTests.cs`: todos os pedidos levam a categoria do edital
- [X] T024 [P] [US1] Testes do controller em `QTests/AiPromptComplementsControllerTests.cs`: listar e criar (`200`, `201`, `400`, `404`, `409`), e a autorização exigida no controller inteiro, sem ação anônima (FR-022)
- [X] T025 [P] [US1] Testes do Backoffice em `BO/modules/ai/services/ai-prompt-complement.service.spec.ts`, `BO/modules/ai/views/components/prompt-complements/prompt-complements.spec.ts`, `BO/modules/ai/views/ai-prompt-editor/ai-prompt-editor.spec.ts` (criação) e `BO/modules/ai/views/ai-prompt-detail/ai-prompt-detail.spec.ts` (variação do complemento), conforme contracts/backoffice-ui.md

### Backend

- [X] T026 [US1] Adicionar `Category` a `AI.Application/Consultations/RunAiConsultationCommand.cs` (sem validação, research R4) e usar `AIPromptAssembler` em `AI.Application/Consultations/RunAiConsultationCommandHandler.cs`, gravando o uso antes da IA e os campos novos do registro (research R8, R9); remover `GetPromptAsync` e `GetPromptOrDefaultAsync` de `Backend/src/Core/Estudaki.Commons.Core/AI/IAIService.cs` e `AI.Adapter/Services/OpenAIChatService.cs`, com os testes em `AiTests/OpenAIChatServiceTests.cs` e os fakes (research R17)
- [X] T027 [US1] Criar em `AI.Application/Prompts/Complements/` os modelos e erros (`AIPromptComplementModels.cs`), `CreateAIPromptComplementCommand.cs` (título e texto conforme data-model.md `AIPromptComplement.Title` e as regras da #42; unicidade da research R15) e `GetAIPromptComplementsQuery.cs`
- [X] T028 [US1] Fazer `GetAIPromptsQuery.cs`, `GetAIPromptQuery.cs`, `GetAIPromptHistoryQuery.cs`, `GetAIPromptVersionQuery.cs`, `SaveAIPromptCommand.cs` e `AIPromptModels.cs`, em `AI.Application/Prompts/`, reconhecerem complementos (contracts/http-api.md, item 8 e "Demais")
- [X] T029 [US1] Criar `API/AiPromptComplementsController.cs` com listar e criar (contracts/http-api.md, itens 1 e 2)
- [X] T030 [US1] Em `Q.Application/Reviews/QuestionReviewProgress.cs`, `Request` recebe a categoria; enviá-la em `Q.Application/Commands/Reviews/RequestPublicNoticeReview/RequestPublicNoticeReviewCommandHandler.cs` e, lendo o edital da questão, em `Q.Application/Commands/Reviews/RequestQuestionReview/RequestQuestionReviewCommandHandler.cs` (research R11)

### Backoffice

- [X] T031 [P] [US1] Criar `BO/modules/ai/models/ai-prompt-complement.ts` e `BO/modules/ai/services/ai-prompt-complement.service.ts` (listar e criar); acrescentar `complement` em `BO/modules/ai/models/ai-prompt.ts`, sem o aviso de consultas que falham para complemento inativo; fixtures em `BO/shared/testing/ai-prompt.fixture.ts`
- [X] T032 [P] [US1] Adicionar as traduções de contracts/http-api.md em `BO/core/services/api-error.service.ts`, com teste em `BO/core/services/api-error.service.spec.ts`
- [X] T033 [US1] Criar `BO/modules/ai/views/components/prompt-complements/` com os blocos por categoria, título, situação, versão, data e autoria de quando ela entrou em uso, "Adicionar complemento" e o aviso de padrão não cadastrado ou inativo; usá-lo em `BO/modules/ai/views/ai-prompt-detail/` nos prompts padrão. Na mesma tela, a variação do complemento (voltar, título, categoria, fatos), sem "Editar" nem "Voltar para esta versão", que chegam na US2
- [X] T034 [US1] Modo criação em `BO/modules/ai/views/ai-prompt-editor/` (categoria, título, "Ativar ao salvar", texto) e rota `ai/prompts/:name/complements/new` em `BO/app.routes.ts`, com `backofficeGuard` e `unsavedChangesGuard`

**Checkpoint**: um complemento da OAB já melhora a classificação. Entregável sozinho.

---

## Phase 4: User Story 2 - Manter os complementos: editar, ativar, desativar e ordenar (Priority: P2)

**Goal**: editar com histórico, ligar e desligar, ordenar, apagar os nunca usados e ver o texto final.

**Independent Test**: com dois complementos ativos, inverter a ordem e conferir o texto enviado; desativar um, revisar e conferir que só o outro foi enviado (quickstart 6 a 11).

### Testes (escrever primeiro, devem falhar)

- [X] T035 [P] [US2] Testes de domínio em `AiTests/AIPromptComplementTests.cs` e `AiTests/AIPromptComplementOrderTests.cs`: `SaveComplement` devolve `Created`, `Reused`, `TitleUpdated` ou `Unchanged` e nunca muda `IsActive`; `SetActive` incrementa `Revision` sem versão nem troca e devolve `false` se nada muda; reordenar incrementa `Revision` e recusa nomes repetidos
- [X] T036 [P] [US2] Testes de handlers em `AiTests/AIPromptComplementCommandsTests.cs`: editar (feliz, conflito, título repetido, título igual ao próprio aceito); ativar e desativar (feliz, sem mudança, conflito); apagar (nunca usado, usado em cada situação da consulta, conflito, padrão → `not_found`); ordenar (feliz, faltando ou sobrando nome, `Revision` diferente, primeira gravação disputada → `order_conflict`); voltar versão de complemento inativo
- [X] T037 [P] [US2] Testes da prévia em `AiTests/PreviewAIPromptQueryHandlerTests.cs`: mesmo texto que a consulta envia; padrão ausente ou inativo → `available` falso; categoria ou prompt inválido é recusado
- [X] T038 [P] [US2] Testes em `QTests/AiPromptComplementsControllerTests.cs` para editar, ativar, apagar, ordenar e prévia, com cada `code` do contrato; `PUT /order` não cai na rota `/{name}`
- [X] T039 [P] [US2] Testes do Backoffice em `BO/modules/ai/views/components/prompt-complements/prompt-complements.spec.ts` (mover, pontas desabilitadas, erro recarrega, ativar e desativar com confirmação), `BO/modules/ai/views/components/final-text-dialog/final-text-dialog.spec.ts`, `BO/modules/ai/views/ai-prompt-detail/ai-prompt-detail.spec.ts` (apagar, `canDelete` falso) e `BO/modules/ai/views/ai-prompt-editor/ai-prompt-editor.spec.ts` (título, `TitleUpdated`, inativo continua inativo)

### Backend

- [X] T040 [US2] `SaveComplement`, `SetActive` e o resultado `TitleUpdated` em `AI.Domain/Entities/AIPrompt.cs` (data-model.md `AIPrompt.IsActive`, `AIPromptComplement.Title`); reordenação em `AI.Domain/Entities/AIPromptComplementOrder.cs` (data-model.md `AIPromptComplementOrder.Names`, `AIPromptComplementOrder.Revision`)
- [X] T041 [US2] Criar em `AI.Application/Prompts/Complements/` `SaveAIPromptComplementCommand.cs`, `SetAIPromptComplementActiveCommand.cs`, `DeleteAIPromptComplementCommand.cs` (research R12), `ReorderAIPromptComplementsCommand.cs` e `PreviewAIPromptQuery.cs` (usa `AIPromptAssembler`)
- [X] T042 [US2] Aceitar complementos em `AI.Application/Prompts/RevertAIPromptCommand.cs`, sem mudar se estão ativos
- [X] T043 [US2] Completar `API/AiPromptComplementsController.cs` (contracts/http-api.md, itens 3 a 7)

### Backoffice

- [X] T044 [US2] Completar `BO/modules/ai/services/ai-prompt-complement.service.ts` e os modelos em `BO/modules/ai/models/ai-prompt-complement.ts` (editar, ativar, apagar, ordenar, prévia)
- [X] T045 [US2] Em `BO/modules/ai/views/components/prompt-complements/`, "Ativar"/"Desativar", "Mover para cima"/"Mover para baixo" e "Ver texto final"; criar `BO/modules/ai/views/components/final-text-dialog/`
- [X] T046 [US2] Em `BO/modules/ai/views/ai-prompt-detail/`, mostrar no complemento "Editar", "Voltar para esta versão", "Ativar"/"Desativar", "Apagar" ou o aviso de já usado, e a confirmação da volta em complemento inativo
- [X] T047 [US2] Em `BO/modules/ai/views/ai-prompt-editor/`, edição do complemento: título com contador, categoria só para leitura, comparação, conflito e mensagens do contrato

**Checkpoint**: complementos mantidos só pelo Backoffice.

---

## Phase 5: User Story 3 - Saber quais complementos uma revisão usou (Priority: P3)

**Goal**: mostrar em cada revisão concluída o prompt padrão e os complementos, com versão.

**Independent Test**: revisar com dois complementos, editar e renomear um deles e conferir que a revisão mostra o título e a versão que usou (quickstart 12 e 13).

### Testes (escrever primeiro, devem falhar)

- [X] T048 [P] [US3] Testes em `QTests/GetQuestionReviewDetailQueryHandlerTests.cs` e `QTests/QuestionReviewsControllerTests.cs`: `prompts` traz padrão e complementos na ordem; registro JSON anterior à #49 → lista vazia; pendente ou falha → `null`; a resposta da decisão traz o mesmo campo
- [X] T049 [P] [US3] Testes em `BO/modules/exams/views/components/question-review-dialog/review-panel/review-panel.spec.ts`: lista com versão curta; "Só o prompt padrão foi usado."; nada com `prompts` nulo; vale para revisão do histórico

### Implementação

- [X] T050 [US3] Acrescentar `Prompts` em `Q.Application/Reviews/QuestionReviewDetailService.cs` e em `ReviewDetailResponse`, em `API/QuestionReviewsController.cs` (contracts/http-api.md, item 9; research R10)
- [X] T051 [US3] Mostrar "Prompts usados" em `BO/modules/exams/views/components/question-review-dialog/review-panel/` e o tipo em `BO/modules/exams/models/question-review.ts`

**Checkpoint**: as três stories funcionam.

---

## Phase 6: Polish & Cross-Cutting Concerns

- [X] T052 Gerar `Backend/docs/049-prompts-complementares-por-categoria/AiDbContext.sql` com `dotnet ef migrations script --idempotent` e conferir em Postgres efêmero: roda duas vezes, sobre um banco com dados da #15, sem alterar linhas existentes
- [X] T053 [P] Escrever `Backend/docs/049-prompts-complementares-por-categoria/README.md` (uso, endpoints, **script antes do merge**, janela da exclusão, volta da versão sem passos); em `Backend/readme.md`, além do link, o campo `Category` do evento `AiConsultationRequested` e a exclusão não transacional entre Mongo e Postgres, como exige a constituição; atualizar em `Backend/docs/042-gestao-de-prompts-de-ia/README.md` a frase que diz que não há criação nem exclusão
- [X] T054 Rodar os portões: `dotnet build` e `dotnet test` em `Backend/src/EstudaKi.slnx`; `npm run lint`, `npm test -- --watch=false` e `npm run build` em `Backoffice/`
- [X] T055 Executar os cenários 1 a 16 de `specs/049-prompts-complementares-por-categoria/quickstart.md` em bancos efêmeros, com provedor de IA simulado e as telas abertas no navegador; remover os contêineres e registrar o que não pôde ser validado
- [X] T056 Revisar o diff: sem segredos, sem texto, título ou autoria em logs, `MongoContext.cs` intacto, migration sem edição manual

---

## Dependencies & Execution Order

- **Phase 1 → Phase 2 → stories → Phase 6**.
- **Phase 2**: T008 antes de T010 e T017; T010 a T012 antes de T013 e T014; T015 e T016 depois deles; T017 depois de T015.
- **US1**: só depende da Phase 2.
- **US2**: depende da US1 (controller, seção e editor).
- **US3**: depende de T026 (registro com complementos); independe da US2.
- Em cada story: testes → backend → Backoffice.

```text
Phase 1 ─▶ Phase 2 ─▶ US1 ─┬─▶ US2 ─┬─▶ Phase 6
                           └─▶ US3 ─┘
```

## Parallel Opportunities

- **Phase 2**: T002 a T007 juntos; depois T008 e T009; depois T011 e T012.
- **US1**: T019 a T025 juntos; no backend, T026 a T029 (módulo de IA) em paralelo com T030 (Questions); T031 e T032 juntos.
- **US2**: T035 a T039 juntos.
- **US3**: T048 e T049 juntos; a story inteira em paralelo com a US2.

```text
# Exemplo, US1
T019 RunAiConsultationCommandHandlerTests.cs
T020 CreateAIPromptComplementCommandHandlerTests.cs
T022 RequestQuestionReviewCommandHandlerTests.cs
T025 specs do módulo ai no Backoffice
```

## Implementation Strategy

1. **MVP**: Phases 1 a 3. Já resolve o caso da OAB com um complemento; para corrigir um texto antes da US2, seria preciso criar outro.
2. **Incremento 2**: US2, que torna os complementos mantíveis no dia a dia.
3. **Incremento 3**: US3, a informação na tela de revisão.

Como o merge publica automaticamente, o recomendado é um único PR com as três stories, e o script de T052 aplicado **antes** do merge.
