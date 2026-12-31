# Tasks: Marcar questões como revisadas e mostrar a situação na lista

**Input**: documentos de `specs/051-marcar-questoes-revisadas/`

**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/, quickstart.md

**Tests**: incluídos, exigidos pelo princípio IV da constituição e pelo quickstart. Em cada fase, os testes
são escritos antes e vistos falhar.

**Organization**: por história, em ordem de prioridade (US1 P1; US2, US3 e US5 P2; US4 P3).

## Format: `[ID] [P?] [Story] Description`

- **[P]**: pode ser feita em paralelo (arquivos diferentes, sem dependência pendente)
- **[Story]**: história da spec

**Atalhos de caminho**

- `QA/` = `Backend/src/Modules/Questions/Estudaki.Modules.Questions.Application/`
- `QD/` = `Backend/src/Modules/Questions/Estudaki.Modules.Questions.Domain/`
- `QT/` = `Backend/src/Tests/Estudaki.Modules.Questions.Tests/`
- `API/` = `Backend/src/Web/Estudaki.Api/Controllers/Backoffice/`
- `BO/` = `Backoffice/src/app/`
- `EDITOR/` = `BO/modules/exams/views/components/question-editor/`
- `TABLE/` = `BO/modules/exams/views/components/questions-manager-component/`

## Phase 1: Setup

- [X] T001 Rodar os testes de base com a API fechada (`dotnet test Backend/src/EstudaKi.slnx`; `npm run lint` e `npm test -- --watch=false` em `Backoffice/`) e anotar os totais, para comparar no fim

---

## Phase 2: Foundational (bloqueia as histórias)

**Purpose**: gravação recusada vira erro de verdade, o modal trata esse erro e a tabela reage a mudanças.

### Testes

- [X] T002 [P] Criar `QT/ExamsControllerTests.cs`: `PATCH` e `POST` de questão devolvem cada erro da tabela de `contracts/api.md` em Problem Details, com `code` e `traceId`, e `200` no sucesso
- [X] T003 [P] Em `QT/StateChangingHandlersTests.cs`: criar e editar devolvem o código de cada falha (`data-model.md`, "Códigos de erro") e não gravam nada
- [X] T004 [P] Em `EDITOR/question-editor-dialog.spec.ts`: em edição e criação, falha ao salvar mantém o modal aberto com o que foi digitado, mostra a mensagem do `ApiErrorService` e reativa o botão; durante o salvamento, o botão fica desativado e um segundo clique não envia de novo
- [X] T005 [P] Em `TABLE/questions-manager-component.spec.ts`: depois de editar, a seleção passa a ser a questão de mesmo id vinda da lista recarregada; depois de criar, nenhuma questão fica selecionada; adaptar os testes atuais a `selectedQuestion` como signal

### Implementação

- [X] T006 Adicionar a sobrecarga `AddError(string message, string code)`, que preenche o `ErrorCode` da falha, em `Backend/src/Core/Estudaki.Commons.Core/CQRS/CommandHandler.cs`
- [X] T007 Criar `QA/Commands/QuestionErrorCodes.cs` com os códigos de `data-model.md` e usá-los em `QA/Commands/UpdateQuestionCommandHandler.cs` e `QA/Commands/CreateQuestionCommandHandler.cs`
- [X] T008 Em `API/ExamsController.cs`, traduzir a falha de `UpdateQuestion` e `CreateQuestion` para Problem Details com `ApiProblem`, conforme `contracts/api.md`; documentar os status com `ProducesResponseType`
- [X] T009 [P] Traduzir `exam.not_found` com o texto de `contracts/backoffice-ui.md` em `BO/core/services/api-error.service.ts`, com caso em `BO/core/services/api-error.service.spec.ts`
- [X] T010 Em `EDITOR/question-editor-dialog.ts` e `EDITOR/question-editor-dialog.html`, criar os signals `isSaving` e `error`, unir os dois caminhos de `save()` no tratamento de sucesso e erro, trocar `console.error` pela mensagem do `ApiErrorService` e mostrá-la junto ao rodapé com `role="alert"`
- [X] T011 Em `TABLE/questions-manager-component.ts` e `TABLE/questions-manager-component.html`, migrar `selectedQuestion` e `isLoading` para signals, religar a seleção por id após recarregar e limpar a seleção após criar (research R6)

**Checkpoint**: T002–T005 passam; a tela funciona como antes, agora mostrando os erros ao salvar.

---

## Phase 3: User Story 1 - Marcar como revisada e ver na lista (P1) 🎯 MVP

**Goal**: "Salvar como Revisado" grava conteúdo e marcação juntos, e a coluna "Rev." mostra a situação em todas as provas.

**Independent Test**: marcar uma questão que está em duas provas e ver o ícone verde na lista das duas.

### Testes

- [X] T012 [P] [US1] Em `QT/DomainRulesTests.cs`: as seis combinações da tabela de `Question.IsReviewed` em `data-model.md`
- [X] T013 [P] [US1] Criar `QT/QuestionReviewedMarkTests.cs`: editar com `Reviewed` `null` e `true`; `question.isReviewed` no DTO não muda nada; documento BSON sem o campo é lido como não revisada; incluir em outra prova e unificar mantêm a marcação da questão
- [X] T014 [P] [US1] Em `QT/QuestionReviewedMarkTests.cs` e `QT/QuestionMapperTests.cs` (mapper usado pela busca pública): a listagem por prova devolve `isReviewed` nas duas provas da questão; o JSON de `GetQuestionByIdQuery` e da busca pública não contém o campo
- [X] T015 [P] [US1] Em `EDITOR/question-editor-dialog.spec.ts`: rodapé na ordem "Cancelar", "Salvar como Revisado", "Salvar"; "Salvar" envia `reviewed: null`; "Salvar como Revisado" envia `true`; os dois ficam desativados ao salvar; "Cancelar" não chama a API
- [X] T016 [P] [US1] Em `TABLE/questions-manager-component.spec.ts`: ícone e texto "Revisada" e "Não revisada", com `isReviewed` ausente tratado como não revisada

### Implementação

- [X] T017 [US1] Adicionar `IsReviewed` e `ApplyReview(bool? reviewed)` em `QD/Entities/Question.cs`, conforme `Question.IsReviewed` em `data-model.md`
- [X] T018 [US1] Adicionar o parâmetro `Reviewed` em `QA/Commands/UpdateQuestionCommand.cs`, conforme `UpdateQuestionCommand.Reviewed` em `data-model.md`, e aplicá-lo antes da gravação única em `QA/Commands/UpdateQuestionCommandHandler.cs`
- [X] T019 [US1] Adicionar `IsReviewed` em `QA/DTOs/QuestionDto.cs`, conforme `QuestionDto.IsReviewed` em `data-model.md`, e preenchê-lo só em `QA/Queries/GetQuestionsByExamId/GetQuestionsByExamIdQueryHandler.cs`, nunca em `QA/Mappers/QuestionMapper.cs` (research R3)
- [X] T020 [P] [US1] Adicionar `isReviewed?` em `BO/modules/exams/models/question.ts` e enviar `reviewed` em `updateQuestion` de `BO/modules/exams/services/exam.service.ts`, com caso em `BO/modules/exams/services/exam.service.spec.ts`
- [X] T021 [US1] Adicionar "Salvar como Revisado" entre os outros dois botões, na edição, em `EDITOR/question-editor-dialog.html` e `EDITOR/question-editor-dialog.ts`, usando o mesmo caminho de salvamento
- [X] T022 [US1] Adicionar a coluna "Rev." em `TABLE/questions-manager-component.html`, `TABLE/questions-manager-component.ts` e `TABLE/questions-manager-component.css`, com ícones, cores e textos de research R5, dica e texto para leitor de tela, células mais compactas, que cabem na largura atual da lista (18rem)

**Checkpoint**: a história 1 funciona sozinha.

---

## Phase 4: User Story 2 - Situação de cada questão na tabela (P2)

**Goal**: "C. Alt" correta e coluna de publicação.

**Independent Test**: abrir uma prova com questões com e sem gabarito, publicadas e não publicadas, e conferir as colunas.

### Testes

- [X] T023 [P] [US2] Em `TABLE/questions-manager-component.spec.ts`: "C. Alt" com 0, 1 e 2 corretas e sem alternativas; ícone e texto "Publicada" e "Não publicada"; "Republicar" muda a linha, inclusive logo depois de editar a questão

### Implementação

- [X] T024 [US2] Contar em "C. Alt" só as alternativas corretas e adicionar a coluna "Publ." (research R5) em `TABLE/questions-manager-component.html` e `TABLE/questions-manager-component.ts`
- [X] T025 [US2] Em `resubmitToIndexNow` de `TABLE/questions-manager-component.ts`, atualizar a questão por id na lista e na seleção, sem alterar o objeto no lugar (research R6)

**Checkpoint**: as cinco colunas de `contracts/backoffice-ui.md` estão corretas.

---

## Phase 5: User Story 3 - Saber no modal e desfazer um engano (P2)

**Goal**: aviso de questão revisada e remoção da marcação, aplicada só ao salvar.

**Independent Test**: abrir uma questão revisada, remover a marcação, salvar e ver o ícone vermelho em todas as provas.

### Testes

- [X] T026 [P] [US3] Em `EDITOR/question-editor-dialog.spec.ts`: aviso só em questão revisada; após "Remover marcação", "Salvar" envia `false`, "Salvar como Revisado" envia `true` e "Cancelar" não envia nada; "Desfazer" volta a enviar `null`
- [X] T027 [P] [US3] Em `QT/QuestionReviewedMarkTests.cs`: editar com `Reviewed = false` desmarca a questão, e a listagem das duas provas a mostra como não revisada

### Implementação

- [X] T028 [US3] Adicionar o signal `removeReviewed` e o aviso com "Remover marcação" e "Desfazer", com os textos de `contracts/backoffice-ui.md`, em `EDITOR/question-editor-dialog.ts`, `EDITOR/question-editor-dialog.html` e `EDITOR/question-editor-dialog.css`

**Checkpoint**: todas as ações da tabela do modal em `contracts/backoffice-ui.md` funcionam na edição.

---

## Phase 6: User Story 5 - Gravar "Questão anulada" (P2)

**Goal**: a caixa do modal passa a ser gravada.

**Independent Test**: marcar a caixa, salvar e reabrir a questão por outra prova.

### Testes

- [X] T029 [US5] Em `QT/StateChangingHandlersTests.cs`, reproduzir o defeito e ver falhar: editar e criar gravam a anulação marcada e desmarcada; `null` mantém na edição e vira `false` na criação; mudar a anulação não altera `IsReviewed`, nem o contrário

### Implementação

- [X] T030 [US5] Gravar a anulação em `QA/Commands/UpdateQuestionCommandHandler.cs` e `QA/Commands/CreateQuestionCommandHandler.cs`, conforme `Question.IsNullified` e `QuestionDto.IsNullified` em `data-model.md`

**Checkpoint**: T029 passa; o Backoffice não precisa de mudança, porque já envia o campo.

---

## Phase 7: User Story 4 - Criar já revisada (P3)

**Goal**: "Salvar como Revisado" também na criação.

**Independent Test**: criar uma questão com cada botão de salvar e comparar as linhas.

### Testes

- [X] T031 [P] [US4] Em `QT/QuestionReviewedMarkTests.cs`: criar com `Reviewed` `true` grava revisada; com `null` ou `false`, não revisada
- [X] T032 [P] [US4] Em `EDITOR/question-editor-dialog.spec.ts`: no modal de criação, os três botões aparecem e enviam a intenção correta, sem o aviso de questão revisada

### Implementação

- [X] T033 [US4] Adicionar o parâmetro `Reviewed` em `QA/Commands/CreateQuestionCommand.cs`, conforme `CreateQuestionCommand.Reviewed` em `data-model.md`, e aplicá-lo em `QA/Commands/CreateQuestionCommandHandler.cs`
- [X] T034 [US4] Enviar `reviewed` em `createQuestion` de `BO/modules/exams/services/exam.service.ts` (com caso em `exam.service.spec.ts`) e mostrar "Salvar como Revisado" também na criação em `EDITOR/question-editor-dialog.html`

---

## Phase 8: Polish

- [X] T035 [P] Criar `Backend/docs/051-marcar-questoes-revisadas/README.md`: resumo, uso, mudança nos erros de `PATCH` e `POST`, comportamento em falha, sem configuração nem script de banco, e o aviso de que anulações marcadas antes não foram gravadas
- [X] T036 Rodar os portões da seção 1 de `specs/051-marcar-questoes-revisadas/quickstart.md` e comparar com T001
- [X] T037 Executar a seção 2 de `specs/051-marcar-questoes-revisadas/quickstart.md` na base de teste, com dados temporários apagados no fim, e conferir por captura a tabela em tela larga e estreita e o modal
- [X] T038 Revisar o diff: nada em `Frontend/`, nenhum nome de base alterado em `Backend/src/Core/Estudaki.Commons.Core/Data/Context/MongoContext.cs`, nenhuma biblioteca nova

---

## Dependencies & Execution Order

- **Setup → Foundational → histórias → Polish**.
- **US1**: depende só da fase 2.
- **US2**: depende só da fase 2; mexe nos mesmos arquivos de tabela que T022, então vem depois dela.
- **US3**: depende da US1 (marcação e intenção de salvar).
- **US5**: T030 depende só da fase 2; o caso de independência em T029 usa `IsReviewed`, da US1.
- **US4**: depende da US1 e da US3 (o caso "sem aviso" em T032); em `CreateQuestionCommandHandler.cs`, vem depois de T030.
- Dentro de cada fase: testes, depois domínio e aplicação, API e, por fim, Backoffice.

## Parallel Example

```text
Fase 2: T002, T003, T004 e T005 juntas (arquivos diferentes); T009 junto com T006–T008
US1:    T012 a T016 juntas; T020 junto com T017–T019
US3:    T026 e T027 juntas
US4:    T031 e T032 juntas
```

## Implementation Strategy

1. **MVP**: fases 1 a 3. Já resolve o problema da issue: saber o que foi revisado em qualquer prova.
2. **Incrementos**: US2, US3, US5 e US4, cada uma validada no seu checkpoint.
3. **Entrega**: um único PR com `Closes #51`, com commits separados para backend, Backoffice e documentação.
