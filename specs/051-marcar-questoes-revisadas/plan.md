# Implementation Plan: Marcar questões como revisadas e mostrar a situação na lista

**Branch**: `feat/51-marcar-questoes-revisadas` | **Date**: 2026-12-31 | **Spec**: [spec.md](./spec.md)

**Issue**: #51

## Summary

A questão ganha o campo `IsReviewed`, único para todas as provas em que ela está. Criar e editar passam a
aceitar uma intenção explícita de marcar ou desmarcar, gravada junto com o conteúdo; sem intenção, a
marcação atual é mantida. O campo só é devolvido na listagem do Backoffice. No Backoffice, a tabela de
questões corrige "C. Alt" e ganha as colunas de publicação e revisão, e o modal ganha o botão "Salvar como
Revisado", o aviso de questão revisada e a remoção da marcação. Criar e editar
passam a gravar "Questão anulada", hoje ignorada. Os dois endpoints de gravação passam a devolver erro quando a gravação é recusada; hoje respondem `200`.

## Technical Context

**Language/Version**: C# / .NET 10 (backend); TypeScript ~6.0 / Angular 22 zoneless (Backoffice)

**Primary Dependencies**: ASP.NET Core, MongoDB.Driver, FluentValidation; Angular Material.
**Nenhuma biblioteca nova.**

**Storage**: MongoDB, coleção `questions`: campo novo `IsReviewed`; ausente vale `false`. Sem script de
dados, sem PostgreSQL e sem migration.

**Testing**: xUnit com fakes escritos à mão (`Estudaki.Modules.Questions.Tests`); Vitest no Backoffice.

**Target Platform**: container Linux único (API em loopback, Backoffice SSR).

**Project Type**: aplicação web (API + Backoffice). O `Frontend/` não muda.

**Performance Goals**: nenhuma consulta nova; a listagem continua com a mesma leitura paginada.

**Constraints**: a marcação não pode aparecer no site público (FR-015); conteúdo e marcação gravados na
mesma operação (FR-008).

**Scale/Scope**: cerca de 9 mil questões; 2 endpoints alterados, 1 leitura, 2 componentes do Backoffice.

## Constitution Check

| Princípio | Situação |
|---|---|
| I. Monólito modular | OK. Tudo no módulo Questions. |
| II. Camadas, DDD e CQRS | OK. Reaproveita os commands de criar e editar; a regra da marcação fica na entidade; o controller só traduz o resultado. |
| III. Comunicação assíncrona | Não se aplica. |
| IV. Testes pragmáticos | OK. Testes da regra, dos handlers (o da anulação escrito antes da correção), do contrato HTTP e da lógica dos dois componentes. |
| V. Conteúdo público e SEO | OK. Nenhuma URL ou página muda; a marcação não sai nos endpoints públicos (research R3). |
| VI. Segurança | OK. Continua em `ExamsController`, restrito a `Admin,Backoffice`. |
| VII. Observabilidade | OK. Nenhum fluxo novo; nenhum conteúdo de questão em log. |
| VIII. Simplicidade | OK. Sem endpoint, projeto ou biblioteca nova. |
| IX. Idioma | OK. Códigos e títulos de erro em inglês; mensagens em português pelo `ApiErrorService`. |
| X. Interface (Frontend) | Não se aplica: o `Frontend/` não é tocado. |
| Erros da API | Os dois endpoints alterados passam a usar Problem Details com `code` (research R4). |
| Signals no Backoffice | O estado alterado nos dois componentes migra para signals (research R6). |

**Portão**: aprovado antes da Fase 0 e reavaliado depois da Fase 1, sem violações.

## Project Structure

### Documentation (this feature)

```text
specs/051-marcar-questoes-revisadas/
├── spec.md
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   ├── api.md
│   └── backoffice-ui.md
├── checklists/requirements.md
└── tasks.md             # gerado pelo /speckit-tasks
```

### Source Code (repository root)

```text
Backend/
├── docs/051-marcar-questoes-revisadas/README.md                 # novo
└── src/
    ├── Core/Estudaki.Commons.Core/CQRS/CommandHandler.cs         # AddError com código
    ├── Modules/Questions/
    │   ├── Estudaki.Modules.Questions.Domain/Entities/Question.cs
    │   └── Estudaki.Modules.Questions.Application/
    │       ├── Commands/{Create,Update}QuestionCommand.cs
    │       ├── Commands/{Create,Update}QuestionCommandHandler.cs
    │       ├── Commands/QuestionErrorCodes.cs                    # novo
    │       ├── DTOs/QuestionDto.cs
    │       └── Queries/GetQuestionsByExamId/GetQuestionsByExamIdQueryHandler.cs
    ├── Web/Estudaki.Api/Controllers/Backoffice/ExamsController.cs
    └── Tests/Estudaki.Modules.Questions.Tests/

Backoffice/src/app/
├── core/services/api-error.service.ts                            # exam.not_found
├── modules/exams/
│   ├── models/question.ts
│   ├── services/exam.service.ts
│   └── views/components/
│       ├── question-editor/question-editor-dialog.{ts,html,css}
│       └── questions-manager-component/questions-manager-component.{ts,html,css}
└── shared/testing/question.fixture.ts
```

**Structure Decision**: a feature estende arquivos existentes; os únicos arquivos novos de código são
`QuestionErrorCodes.cs` e os testes.

## Complexity Tracking

Sem violações a justificar.
