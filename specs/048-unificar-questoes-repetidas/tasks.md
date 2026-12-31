# Tasks: Detectar e unificar questões repetidas entre as provas de um edital

**Input**: Design documents from `specs/048-unificar-questoes-repetidas/`

**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/ (api.md, backoffice-ui.md), quickstart.md

**Issue**: #48

**Tests**: incluídos, por exigência do princípio IV da constituição. Em cada fase, os testes vêm antes da implementação e devem falhar primeiro.

**Organization**: tarefas agrupadas por user story, para implementar e testar cada uma de forma independente.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: pode rodar em paralelo (arquivos diferentes, sem dependência de tarefa incompleta)
- **[Story]**: user story da tarefa (US1–US5)

## Path Conventions

- `Q.` = `Backend/src/Modules/Questions/Estudaki.Modules.Questions.`
- `T/` = `Backend/src/Tests/Estudaki.Modules.Questions.Tests/`
- `API/` = `Backend/src/Web/Estudaki.Api/`
- `BO/` = `Backoffice/src/app/`
- `EX/` = `Backoffice/src/app/modules/exams/`

## Regras para quem implementa

- Nenhuma regra específica de banca ou edital: os da issue são só exemplos.
- Nenhuma biblioteca nova, projeto novo ou migration.
- Código, logs e `title` de erro em inglês; textos do Backoffice em português; erros com `code` via `ApiProblem`.
- Componentes novos com signals; componentes alterados migram só o estado que a tarefa mexer.
- **Não unificar** os editais de São José do Rio Preto 01/2025 e Vunesp 146-2025. Neles, só leitura.

---

## Phase 1: Setup (Shared Infrastructure)

- [X] T001 Trocar `status:spec` por `status:in-progress` na issue #48 e confirmar que `dotnet test Backend/src/EstudaKi.slnx` e `npm test -- --watch=false` (em `Backoffice/`) passam antes das mudanças

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: regras usadas pela análise e pela unificação.

- [X] T002 [P] Testes do texto comparável em `T/QuestionTextNormalizerTests.cs`: acentos, maiúsculas, pontuação, espaços, HTML, entidades, imagens, e símbolos matemáticos mantidos (research R1); e do rodapé em `T/BookletFooterDetectorTests.cs`: três formatos de bancas diferentes, em qualquer posição, frase comum a várias provas preservada e questão já unificada contada só na origem (research R2)
- [X] T003 [P] Testes do conflito de prova em `T/QuestionExamConflictTests.cs`: mesma prova com números diferentes conflita; mesmo número maior que zero não conflita; número zero conflita (research R4)
- [X] T004 [P] Implementar `Q.Domain/Duplicates/QuestionTextNormalizer.cs` e `Q.Domain/Duplicates/BookletFooterDetector.cs`, sem regra por banca (research R1 e R2)
- [X] T005 [P] Implementar a regra de conflito de prova em `Q.Domain/Duplicates/QuestionUnification.cs`, usando `QuestionExam.ExamId` e `QuestionExam.QuestionNumber` (data-model.md, "Regras da análise")

**Checkpoint**: regras comuns prontas.

---

## Phase 3: User Story 1 - Ver as prováveis repetidas do edital já agrupadas (Priority: P1) 🎯 MVP

**Goal**: o botão do edital abre um modal com os grupos em 90%, sem alterar nada.

**Independent Test**: abrir a análise em um edital com repetidas conhecidas e conferir os grupos, a similaridade, as provas e os números.

### Tests for User Story 1

- [X] T006 [P] [US1] Testes da similaridade em `T/QuestionSimilarityTests.cs`: 100% com alternativas reordenadas e com rodapé em uma das versões; trigramas não atravessam campos; questões sem alternativa correta e com gabaritos diferentes têm a mesma nota; tipos diferentes e questões sem texto não são comparados
- [X] T007 [P] [US1] Testes do agrupamento em `T/DuplicateQuestionGrouperTests.cs`: A≈B e B≈C sem A≈C não juntam as três; mesma prova nunca agrupa; sobra com mesmo número agrupa; similaridade é a menor do grupo; cada questão em um só grupo; resultado independe da ordem de entrada
- [X] T008 [P] [US1] Testes da query em `T/GetDuplicateQuestionGroupsQueryHandlerTests.cs`: edital inexistente, sem questões, sem repetidas, só provas do edital na resposta e nenhuma gravação no repositório
- [X] T009 [P] [US1] Testes do GET em `T/DuplicateQuestionsControllerTests.cs`: 200 no formato do contrato, 404 `public_notice.not_found` e papéis `Admin,Backoffice` exigidos
- [X] T010 [P] [US1] Testes Vitest do modal em `EX/views/components/question-unify-dialog/question-unify-dialog.spec.ts`: carregando, vazio, sem o que comparar, falha com "Tentar de novo" e cabeçalho dos grupos

### Implementation for User Story 1

- [X] T011 [US1] Implementar trigramas e Dice em `Q.Domain/Duplicates/QuestionSimilarity.cs`, com descarte por tamanho e comparação só entre tipos iguais (data-model.md, `Question.Type`, `Question.Statement`, `Choice.Explanation` e `Choice.IsCorrect`; research R3; depende de T004)
- [X] T012 [US1] Implementar `Q.Domain/Duplicates/DuplicateQuestionGrouper.cs`, que produz `DuplicateQuestionGroup.Similarity` e `DuplicateQuestionGroup.Questions` conforme data-model.md (research R4; depende de T005 e T011)
- [X] T013 [US1] Criar query, handler e DTOs em `Q.Application/Queries/GetDuplicateQuestionGroups/`, com nível fixo de 90%, nota arredondada para baixo, `contentHash` de `Q.Domain/Duplicates/QuestionContentHash.cs` (research R11, com teste em `T/QuestionContentHashTests.cs`) e log com edital, quantidade de questões, de grupos e duração, sem conteúdo; conferir o registro em `Q.Infrastructure/Extensions/ServiceCollectionExtensions.cs`
- [X] T014 [US1] Criar `API/Controllers/Backoffice/DuplicateQuestionsController.cs` com o GET de `contracts/api.md`
- [X] T015 [P] [US1] Criar `EX/models/duplicate-question.ts` e `EX/services/duplicate-question.service.ts` com a busca dos grupos
- [X] T016 [US1] Criar o modal em `EX/views/components/question-unify-dialog/` (`.ts`, `.html`, `.css`, `question-unify-dialog-data.ts`) com os estados e o cabeçalho dos grupos de `contracts/backoffice-ui.md` (depende de T015)
- [X] T017 [US1] Adicionar o botão "Unificar Questões" em `EX/views/components/public-notice.component/public-notice.component.html` e `.ts`, abrindo o modal com `import()`, e testar em `public-notice.component.spec.ts`
- [X] T018 [P] [US1] Remover o botão e o método `openQuestionUnifyDialog` de `EX/views/components/exam-detail-component/exam-detail-component.html` e `.ts`, com teste da ausência em `exam-detail-component.spec.ts`

**Checkpoint**: análise utilizável, sem nenhuma escrita. Pode ser entregue sozinha.

---

## Phase 4: User Story 2 - Unificar um grupo com confirmação (Priority: P1)

**Goal**: escolher a versão, retirar questões, confirmar e ficar com uma questão vinculada a todas as provas.

**Independent Test**: unificar um grupo de três questões locais e conferir que resta uma, com as três provas, os números corretos e a origem registrada.

### Tests for User Story 2

- [X] T019 [P] [US2] Testes das regras em `T/QuestionUnificationTests.cs`: vínculos finais sem repetição, números preservados, vínculos com outros editais preservados e os três casos de origem do research R7
- [X] T020 [P] [US2] Reescrever os testes do comando em `T/UnifyQuestionCommandHandlerTests.cs` e retirar o antigo de `T/StateChangingHandlersTests.cs`: caminho feliz; cada erro de `contracts/api.md` sem nenhuma gravação; conteúdo e ordem das alternativas da mantida intactos; texto alterado depois da conferência; falha em uma de várias exclusões seguida de repetição só com as restantes; cópia já excluída por outra pessoa; duas unificações simultâneas mantendo versões diferentes
- [X] T021 [P] [US2] Testes do POST `/unification` em `T/DuplicateQuestionsControllerTests.cs`: 200 e status e `code` de cada erro, com `questionIds` na extensão de `published_not_confirmed`, `content_changed` e `incomplete`
- [X] T022 [P] [US2] Testes Vitest do grupo em `EX/views/components/question-unify-dialog/duplicate-group/duplicate-group.spec.ts`: nada pré-selecionado, "Unificar" desabilitado sem versão ou com uma questão, retirada da escolhida desfaz a escolha e cancelar não chama a API

### Implementation for User Story 2

- [X] T023 [US2] Completar `Q.Domain/Duplicates/QuestionUnification.cs` com as validações e os vínculos finais (data-model.md, `Question.Exams`, `QuestionExam.PublicNoticeId` e `QuestionExam.SourceExamId`; depende de T005)
- [X] T024 [US2] Adicionar as duas escritas condicionais em `Q.Domain/Repositories/IQuestionRepository.cs`, `Q.Infrastructure/Data/Repositories/QuestionRepository.cs` e `T/Fakes/FakeRepositories.cs`, com teste dos filtros em `T/QuestionRepositoryUpdateTests.cs` (data-model.md, "Escritas novas no repositório")
- [X] T025 [US2] Reescrever `Q.Application/Commands/UnifyQuestionCommand.cs` e `UnifyQuestionCommandHandler.cs`: validador conforme data-model.md, "Regras da unificação"; todas as validações antes de gravar, incluindo o `contentHash`; texto da mantida intacto (data-model.md, `Question.Statement`, `Question.Choices` e `Choice.Explanation`); bloqueio de publicada não confirmada (data-model.md, `Question.IsPublished`), ordem do research R6 e log com edital, mantida, excluídas e id de quem fez (depende de T023 e T024)
- [X] T026 [US2] Adicionar o POST `/unification` em `API/Controllers/Backoffice/DuplicateQuestionsController.cs`
- [X] T027 [P] [US2] Adicionar as mensagens `question_unification.*` de `contracts/backoffice-ui.md` em `BO/core/services/api-error.service.ts`, com teste em `api-error.service.spec.ts`
- [X] T028 [US2] Adicionar a unificação em `EX/services/duplicate-question.service.ts` e `EX/models/duplicate-question.ts`
- [X] T029 [US2] Criar o componente do grupo em `EX/views/components/question-unify-dialog/duplicate-group/` (`.ts`, `.html`, `.css`) com escolha, retirada (sem recalcular similaridade nem avisos) e "Unificar", e a confirmação em `EX/views/components/question-unify-dialog/unify-confirmation-dialog.ts`
- [X] T030 [US2] Integrar em `question-unify-dialog.ts` e `.html`: retirar da lista o grupo unificado, manter os ajustes dos demais, mostrar o erro no próprio grupo e tratar `content_changed` e `incomplete` como em `contracts/backoffice-ui.md`, com testes
- [X] T031 [US2] Recarregar a lista e limpar a questão selecionada após unificar, ligando `public-notice.component.ts`, `EX/views/exam-details/exam-details.ts` e `.html` e `EX/views/components/questions-manager-component/questions-manager-component.ts`, com testes
- [X] T032 [P] [US2] Expor `SourceExamId` em `Q.Application/DTOs/QuestionDto.cs` e `Q.Application/Mappers/QuestionMapper.cs` (data-model.md, `QuestionExam.SourceExamId`), com teste em `T/QuestionMapperTests.cs`
- [X] T033 [US2] Mostrar a prova de origem em `questions-manager-component.html` e em `EX/views/components/question-editor/question-editor-dialog.html` (com `question-editor-dialog-data.ts` e `EX/models/question.ts`), com testes (depende de T032)

**Checkpoint**: fluxo completo em base local. **Não publicar sem a US3 e a US5**: a exclusão não pode ser desfeita e a conferência ainda não existe.

---

## Phase 5: User Story 3 - Conferir as diferenças antes de decidir (Priority: P1)

**Goal**: texto com diferenças destacadas, alerta de sentido invertido, informação de ordem e imagens.

**Independent Test**: abrir um grupo com "correta"/"incorreta" e outro só com alternativas reordenadas.

### Tests for User Story 3

- [X] T034 [P] [US3] Testes em `T/AlternativeMatcherTests.cs`: alternativas reordenadas, com OCR ruim, em quantidade diferente e sem correspondente
- [X] T035 [P] [US3] Testes em `T/MeaningInversionDetectorTests.cs`: correta × incorreta alerta; mesma palavra em todas não; plural e gênero; diferença só em uma alternativa
- [X] T036 [P] [US3] Testes em `T/CompareDuplicateQuestionsQueryHandlerTests.cs`: partes iguais, removidas e incluídas; referência só com partes iguais; imagens; erros do contrato; nenhuma gravação
- [X] T037 [P] [US3] Testes do POST `/comparison` em `T/DuplicateQuestionsControllerTests.cs`

### Implementation for User Story 3

- [X] T038 [P] [US3] Implementar `Q.Domain/Duplicates/AlternativeMatcher.cs` (research R5)
- [X] T039 [US3] Implementar `Q.Domain/Duplicates/MeaningInversionDetector.cs` (research R5; depende de T038)
- [X] T040 [US3] Preencher `DuplicateQuestionGroup.AlternativeOrderDiffers` e `DuplicateQuestionGroup.InvertedMeaningWords` (data-model.md) em `Q.Application/Queries/GetDuplicateQuestionGroups/`
- [X] T041 [US3] Criar `Q.Application/Queries/CompareDuplicateQuestions/` com validador, reaproveitando `QuestionReviewChanges.Split` sobre o texto sem HTML (data-model.md, "QuestionComparison"; depende de T038)
- [X] T042 [US3] Adicionar o POST `/comparison` em `API/Controllers/Backoffice/DuplicateQuestionsController.cs` e a chamada em `EX/services/duplicate-question.service.ts` e `EX/models/duplicate-question.ts`
- [X] T043 [US3] Mostrar em `duplicate-group/` o texto com `<del>`/`<ins>` e rótulos para leitor de tela, imagens, alerta e informação de ordem; carregar ao abrir o grupo e ao trocar a referência, guardando o `contentHash` recebido, com testes em `duplicate-group.spec.ts`

**Checkpoint**: conferência completa.

---

## Phase 6: User Story 4 - Ajustar o nível de similaridade (Priority: P2)

**Goal**: escolher entre 75%, 80%, 85%, 90% e 95%.

**Independent Test**: um par de 77% não aparece em 90% e aparece em 75%.

### Tests for User Story 4

- [X] T044 [P] [US4] Testes do nível em `T/GetDuplicateQuestionGroupsQueryHandlerTests.cs` e `T/DuplicateQuestionsControllerTests.cs`: padrão 90, os cinco valores aceitos, outro valor recusado e par de 77%
- [X] T045 [P] [US4] Testes do seletor em `question-unify-dialog.spec.ts`: inicia em 90%, refaz a análise, descarta ajustes e ignora a resposta atrasada do nível anterior

### Implementation for User Story 4

- [X] T046 [US4] Aceitar `minimumSimilarity` com validador em `Q.Application/Queries/GetDuplicateQuestionGroups/` e no `DuplicateQuestionsController.cs` (data-model.md, "Regras da análise")
- [X] T047 [US4] Adicionar o seletor em `question-unify-dialog.ts` e `.html` e o parâmetro em `duplicate-question.service.ts`

**Checkpoint**: níveis funcionando.

---

## Phase 7: User Story 5 - Ser avisado ao excluir questões publicadas (Priority: P2)

**Goal**: listar as publicadas que serão excluídas e pedir confirmação. O bloqueio no servidor já veio na T025.

**Independent Test**: unificar um grupo com uma publicada a excluir; conferir o aviso, o cancelamento e a exclusão.

### Tests for User Story 5

- [X] T048 [P] [US5] Testes em `T/UnifyQuestionCommandHandlerTests.cs`: publicada confirmada é excluída; só a mantida publicada não exige confirmação; publicada depois da análise bloqueia; a mantida conserva `IsPublished`
- [X] T049 [P] [US5] Testes Vitest em `unify-confirmation-dialog.spec.ts` e `duplicate-group.spec.ts`: aviso com prova e número, sem aviso quando só a mantida é publicada e reabertura em `published_not_confirmed`

### Implementation for User Story 5

- [X] T050 [US5] Listar as publicadas e avisar sobre a URL em `EX/views/components/question-unify-dialog/unify-confirmation-dialog.ts`
- [X] T051 [US5] Enviar os ids confirmados e reabrir a confirmação em `published_not_confirmed`, marcando as questões da resposta como publicadas, em `duplicate-group/duplicate-group.ts`

**Checkpoint**: feature completa e segura para publicar.

---

## Phase 8: Polish & Cross-Cutting Concerns

- [ ] T052 Fazer o novo levantamento de referência, só leitura, com script fora do produto e método independente (research R10), nos editais da issue e em um de controle; salvar ids e notas em `specs/048-unificar-questoes-repetidas/calibration/` e pedir ao usuário que confira uma amostra
- [X] T053 Rodar a calibração só leitura do `quickstart.md` (seção 2) nos três editais da issue: acerto, tempo, grupos divididos e indevidos (depende de T052)
- [ ] T054 Ajustar com base na T053, com teste para cada caso: rodapés em `BookletFooterDetector.cs`, coeficiente ou paralelismo em `QuestionSimilarity.cs` e palavras em `MeaningInversionDetector.cs`; sem regra específica de banca ou edital; repetir a T053 se algo mudar e, no fim, medir o edital de controle (SC-008)
- [X] T055 [P] Criar `Backend/docs/048-unificar-questoes-repetidas/README.md` com resumo, uso, falha parcial, ausência de configuração e migration, e resultados da calibração; citar a operação não transacional em `Backend/readme.md`
- [X] T056 Validar o fluxo na tela em base local, conforme o `quickstart.md` (seção 3), medindo o SC-006
- [X] T057 Rodar os portões: `dotnet build` e `dotnet test` em `Backend/src/EstudaKi.slnx`; `npm run lint`, `npm test -- --watch=false` e `npm run build` em `Backoffice/`

---

## Dependencies & Execution Order

```text
Setup → Foundational → US1 ─┬→ US2 → US5 ─┐
                            ├→ US3 ───────┼→ Polish
                            └→ US4 ───────┘
```

- **US1** depende só da fase 2.
- **US2, US3 e US4** dependem da US1 (modal e controller). No servidor são independentes entre si.
- **US3 na tela** (T043) usa o componente de grupo da T029; sem a US2, criar antes o componente só com a leitura.
- **US5** depende da US2.
- **T052** não depende de código e pode ser feita a qualquer momento.
- **T053** precisa da T052, da US1 e da US4 e pode ser antecipada; quanto antes, menor o risco de rever a fórmula.
- Em cada fase: testes → Domain → Application → API → Backoffice.

`DuplicateQuestionsController.cs`, `DuplicateQuestionsControllerTests.cs`, `duplicate-question.service.ts` e os arquivos do modal são alterados por várias histórias: não trabalhar neles em paralelo entre histórias.

## Parallel Example

```text
Foundational: T002 + T003, depois T004 + T005
US1: T006 + T007 + T008 + T009 + T010; T015 + T018 enquanto o backend avança
US2: T019 + T020 + T021 + T022; T027 + T032 com o comando em andamento
US3: T034 + T035 + T036 + T037
US4: T044 + T045
US5: T048 + T049
```

## Implementation Strategy

1. **MVP**: fases 1 a 3. A pessoa já vê as repetidas, sem risco para os dados.
2. **Calibração antecipada**: US4, T052 e T053 logo depois, para confirmar a fórmula antes da unificação.
3. **Unificação**: US2, US3 e US5 entram juntas em produção.
4. **Fechamento**: ajustes, documentação e portões. O PR registra a exceção ao princípio V, leva `Closes #48` e troca a label para `status:review`.
