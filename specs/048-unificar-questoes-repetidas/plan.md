# Implementation Plan: Detectar e unificar questões repetidas entre as provas de um edital

**Branch**: `feat/48-unificar-questoes-repetidas` | **Date**: 2026-12-31 | **Spec**: [spec.md](./spec.md)

**Issue**: #48

## Summary

No bloco do edital, o Backoffice abre um modal que pede à API os grupos de prováveis repetidas. O
módulo **Questions** normaliza enunciado e alternativas, mede a similaridade por trigramas de
caracteres (Dice) e forma grupos em que todas as questões atingem o nível entre si. Ao abrir um
grupo, outra consulta devolve as diferenças em relação à versão de referência, com o DiffPlex já
usado na revisão por IA. A unificação reescreve o `UnifyQuestionCommand`: valida tudo antes de
gravar, vincula primeiro a questão mantida a todas as provas e só depois exclui as demais.
Nada da análise é guardado.

## Technical Context

**Language/Version**: C# / .NET 10 (backend); TypeScript ~6.0 / Angular 22 (Backoffice)

**Primary Dependencies**: ASP.NET Core, MongoDB.Driver, FluentValidation e DiffPlex 1.9.0 (já no
Domain do Questions); Angular Material. **Nenhuma biblioteca nova.**

**Storage**: MongoDB, coleção `questions`, sem mudança de schema. PostgreSQL não é tocado; não há
migration.

**Testing**: xUnit com fakes escritos à mão (`Estudaki.Modules.Questions.Tests`); Vitest no
Backoffice; calibração manual, só leitura, nos editais da issue ([quickstart.md](./quickstart.md)).

**Target Platform**: container Linux único (API em loopback, Backoffice SSR).

**Project Type**: web (backend modular + Backoffice Angular).

**Performance Goals**: grupos em até 30 s no maior edital, na abertura e na troca de nível (SC-004).

**Constraints**: nenhuma regra específica de banca ou edital; nada é gravado sem confirmação nem com
texto diferente do conferido; nenhuma prova fica sem a questão em falha parcial,
sem depender de transação do MongoDB; o gabarito não entra na comparação.

**Scale/Scope**: até 53 provas e 1.853 questões por edital (cerca de 1,7 milhão de pares); poucas
pessoas administradoras simultâneas.

## Constitution Check

*GATE: verificado antes da fase 0 e de novo depois da fase 1.*

| Princípio | Como o plano cumpre | Status |
|---|---|---|
| I. Fronteiras rígidas | Tudo dentro do módulo Questions; nenhum evento novo. | ✅ |
| II. Camadas/CQRS | Duas queries e um command com validador. Similaridade, agrupamento, alertas e regras da unificação são código puro no Domain. Controller fino. | ✅ |
| III. Assíncrono confiável | Sem mensageria. A falha parcial entre vincular e excluir está documentada, com repetição segura (R6). | ✅ |
| IV. Testes | Domínio, handlers e controller cobertos; componentes com lógica têm testes Vitest. | ✅ |
| V. SEO | O Frontend não muda. Excluir questão publicada elimina uma URL sem 301. | ⚠️ justificado abaixo |
| VI. Segurança | Endpoints com `Admin,Backoffice`; ids validados; o texto das diferenças é exibido como texto, não como HTML. | ✅ |
| VII. Observabilidade | Log estruturado da unificação (edital, mantida, excluídas, id de quem fez) e da análise (quantidade e duração), sem conteúdo das questões. | ✅ |
| VIII. Simplicidade | Sem biblioteca, tabela, fila ou cache novos. | ✅ |
| IX. Idioma | Código e erros em inglês; `code` traduzido no `ApiErrorService`. | ✅ |
| X. Interface (Frontend) | Sem mudança no Frontend. | n/a |

**Resultado**: aprovado antes da fase 0 e reavaliado depois da fase 1, com uma exceção justificada.

## Project Structure

### Documentation (this feature)

```text
specs/048-unificar-questoes-repetidas/
├── spec.md
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   ├── api.md
│   └── backoffice-ui.md
├── checklists/requirements.md
└── tasks.md             # criado por /speckit-tasks
```

### Source Code (repository root)

```text
Backend/src/Modules/Questions/
├── Estudaki.Modules.Questions.Domain/
│   ├── Duplicates/                              # novo
│   │   ├── QuestionTextNormalizer.cs            # texto comparável
│   │   ├── BookletFooterDetector.cs             # rodapés, sem regra por banca
│   │   ├── QuestionContentHash.cs               # detecta texto editado
│   │   ├── QuestionSimilarity.cs                # trigramas e Dice
│   │   ├── AlternativeMatcher.cs                # alternativa ↔ correspondente
│   │   ├── MeaningInversionDetector.cs          # alerta correta/incorreta etc.
│   │   ├── DuplicateQuestionGrouper.cs          # grupos
│   │   └── QuestionUnification.cs               # regras e vínculos finais
│   └── Repositories/IQuestionRepository.cs      # + 2 escritas condicionais
├── Estudaki.Modules.Questions.Application/
│   ├── Queries/GetDuplicateQuestionGroups/      # novo
│   ├── Queries/CompareDuplicateQuestions/       # novo
│   ├── Commands/UnifyQuestionCommand*.cs        # reescrito
│   ├── DTOs/QuestionDto.cs                      # + SourceExamId
│   └── Mappers/QuestionMapper.cs
└── Estudaki.Modules.Questions.Infrastructure/
    ├── Data/Repositories/QuestionRepository.cs
    └── Extensions/ServiceCollectionExtensions.cs

Backend/src/Web/Estudaki.Api/Controllers/Backoffice/DuplicateQuestionsController.cs   # novo
Backend/src/Tests/Estudaki.Modules.Questions.Tests/                                   # testes e fakes
Backend/docs/048-unificar-questoes-repetidas/README.md                                # novo

Backoffice/src/app/
├── core/services/api-error.service.ts                       # novos codes
└── modules/exams/
    ├── models/{duplicate-question.ts, question.ts}
    ├── services/duplicate-question.service.ts               # novo
    └── views/
        ├── exam-details/                                    # recarrega a lista após unificar
        └── components/
            ├── public-notice.component/                     # recebe o botão
            ├── exam-detail-component/                       # perde o botão
            ├── questions-manager-component/                 # mostra a prova de origem
            ├── question-editor/                             # mostra a prova de origem
            └── question-unify-dialog/                       # novo modal
```

**Structure Decision**: módulo Questions e módulo `exams` já existentes. Um controller próprio evita
aumentar o `ExamsController`, que ainda não segue o Problem Details.

## Complexity Tracking

| Violation | Why Needed | Simpler Alternative Rejected Because |
|---|---|---|
| Princípio V: a URL de uma questão publicada e excluída deixa de existir sem 301 | Decisão registrada na issue #48 e confirmada pelo responsável em 2026-12-31; deve constar no PR. O uso previsto é antes da publicação e casos assim são esporádicos. | Redirecionar exige guardar o destino de cada questão excluída e mudar o Frontend. Bloquear a unificação contraria o critério de aceite. Mitigação: o servidor só exclui questões publicadas que a pessoa confirmou uma a uma no aviso. |
