# Implementation Plan: Gestão de prompts de IA no Backoffice

**Issue**: #42 — [Feature] Gestão de prompts de IA no Backoffice

**Branch**: `feat/42-gestao-de-prompts-de-ia` | **Date**: 2026-12-20 (revisto em 2026-12-31) | **Spec**: [spec.md](./spec.md)

## Summary

Página **IA → Prompts** no Backoffice para listar, ver formatado, editar com pré-visualização
e diff, e voltar versões dos prompts do módulo AI. No backend, o documento `AIPrompt`
(MongoDB) ganha versões imutáveis identificadas pelo SHA-256 do texto (o mesmo hash já
gravado nas consultas pela #15), um registro de trocas e um `Revision` para recusar edições
concorrentes. O `Content` continua sendo o texto em uso, então o fluxo de consultas da #15
não muda — só passa a calcular o hash pelo mesmo método do domínio. O histórico começa de
forma preguiçosa a partir do texto atual, e a contagem de consultas por versão vem de um
`GROUP BY` em `Ai.Consultations`. No Backoffice, Markdown e diff são funções puras próprias,
renderizadas por template, sem dependências novas.

## Technical Context

**Language/Version**: C# / .NET 10 (backend); TypeScript 6 / Angular 22 (Backoffice)

**Primary Dependencies**: ASP.NET Core, FluentValidation, MongoDB.Driver, EF Core/Npgsql
(só leitura nova); Angular Material/CDK. Nenhuma biblioteca nova (R9, R10).

**Storage**: MongoDB `ai_prompts` (ampliado, sem migração de dados — R1, R4); Postgres
`Ai.Consultations` só leitura (sem migration — R7)

**Testing**: xUnit em `Backend/src/Tests/Estudaki.Modules.Ai.Tests`; Vitest no Backoffice

**Target Platform**: imagem Docker única (API em loopback, Backoffice SSR)

**Project Type**: web (monólito modular + painel Angular)

**Performance Goals**: telas interativas; diff e pré-visualização instantâneos para textos
de até 50.000 caracteres

**Constraints**: hash idêntico ao das consultas (FR-008); histórico só de inclusão
(FR-010); nenhuma escrita perdida em concorrência (FR-012)

**Scale/Scope**: 1 prompt em uso hoje (`review-question`), dezenas de versões, poucas
pessoas editando

Sem NEEDS CLARIFICATION: as decisões abertas estão em [research.md](./research.md).

## Constitution Check

*GATE: avaliado antes da Phase 0 e revisto após a Phase 1.*

| Princípio | Situação | Como |
|---|---|---|
| I. Monólito modular | ✅ | Tudo no módulo AI; a contagem por hash lê `Ai.Consultations`, do próprio módulo. Catálogo vem de `Estudaki.Commons.Core.AI.Consultations.AiConsultationPrompts` (já neutro). |
| II. Camadas, DDD, CQRS | ✅ | Regras de versão em `AIPrompt` (Domain), sem atributos do MongoDB: o mapeamento fica em `AI.Infrastructure` (R14); `SaveAIPromptCommand`, `RevertAIPromptCommand`, queries `GetAIPrompts`, `GetAIPrompt`, `GetAIPromptHistory`, `GetAIPromptVersion`; validação FluentValidation; `AiPromptsController` fino. |
| III. Assíncrono confiável | ✅ n/a | Sem eventos novos. Escrita é um único `ReplaceOne` condicional (sem falha parcial). |
| IV. Testes | ✅ | Unitários do domínio (`Save`, `Revert`, início do histórico, normalização, hash); handlers (caminho feliz, conflito, read-only, not found); leitura do documento e filtro de escrita renderizados pelo driver; `CountByPromptHashAsync` conferido em Postgres efêmero no quickstart (sem biblioteca nova); Vitest para `prompt-markdown`, `text-diff`, service e editor. |
| V. SEO / Frontend | ✅ n/a | Frontend público não muda. |
| VI. Segurança | ✅ | `[Authorize(Roles = "Admin,Backoffice")]` + `backofficeGuard`, iguais às telas da #15 (FR-002). Markdown renderizado por template, sem `innerHTML` (sem vetor de XSS). |
| VII. Observabilidade | ✅ | Logs estruturados em save/revert (`{PromptName}`, `{FromHash}`, `{ToHash}`, `{Outcome}`), sem o texto do prompt nem a autoria. |
| VIII. Simplicidade | ✅ | Sem projeto, banco, fila ou biblioteca nova. Código de CRUD sem uso é removido (R11). |
| IX. Idioma | ✅ | Identificadores e erros da API em inglês; textos e traduções por `code` em português no `ApiErrorService`. |
| X. Interface calma (Frontend) | ✅ n/a | Nada muda em `Frontend/`; sem etapa de design no Penpot. |
| Stack — Problem Details | ✅ | Erros via `ApiProblem` com `code` estável (`ai_prompt.*`, `validation.failed`); chaves de `errors` com o nome do campo no JSON (R15). |
| Stack — Migrations | ✅ n/a | Nenhuma migration. |
| Documentação da feature | ✅ | `Backend/docs/042-gestao-de-prompts-de-ia/README.md` (endpoints, telas, início preguiçoso do histórico, volta da imagem, fim da edição direta no banco, sem configuração nova). |
| Dependências | ✅ | Nenhuma nova. Alternativas com biblioteca (`marked`+`DOMPurify`, `diff`) registradas na R9/R10, não adotadas. |

**Pós-design**: sem violações; Complexity Tracking vazio.

**Revisão de 2026-12-31** (código da `main` após a #51): o módulo de IA não mudou desde 20/12. A
conferência com o código acrescentou à pesquisa o filtro para documentos sem `Revision` (R5), enums
como texto (R14), nomes dos campos nos erros de validação (R15), volta da imagem (R16) e edição
direta no banco (R17). Nenhuma decisão muda o escopo da issue.

## Riscos

| Risco | Tratamento |
|---|---|
| Voltar a imagem depois da primeira edição de um prompt para as revisões por IA | Passo de recuperação no README; próximas versões protegidas (R16) |
| Primeira edição do prompt legado recusada como conflito | Filtro aceita `Revision` ausente, com teste do filtro renderizado (R5) |
| Contagem por versão sem índice | Volume baixo; índice só quando o volume pedir (R7) |

## Project Structure

### Documentation (this feature)

```text
specs/042-gestao-de-prompts-de-ia/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   ├── http-api.md
│   └── backoffice-ui.md
└── tasks.md             # /speckit-tasks
```

### Source Code (repository root)

```text
Backend/src/
├── Core/Estudaki.Commons.Core/AI/Consultations/
│   └── AiConsultationPrompts.cs            # + KnownPrompts (catálogo, R6)
├── Modules/AI/
│   ├── Estudaki.Modules.Ai.Domain/Entities/
│   │   ├── AIPrompt.cs                     # versões, trocas, Revision, Save/Revert/Create
│   │   ├── AIPromptVersion.cs              # novo
│   │   ├── AIPromptChange.cs               # novo
│   │   └── PromptHash.cs                   # novo: SHA-256 único (R2)
│   ├── Estudaki.Modules.Ai.Application/
│   │   ├── Prompts/                        # novo: commands, queries, validators, DTOs, erros
│   │   ├── Commands/ , Queries/ , DTOs/    # CRUD antigo removido (R11)
│   │   ├── Interfaces/IAiRepository.cs     # + FindByNameAsync, AddAsync, TryReplaceAsync
│   │   ├── Interfaces/IAiConsultationRepository.cs  # + CountByPromptHashAsync
│   │   └── Consultations/RunAiConsultationCommandHandler.cs  # usa PromptHash.Compute
│   └── Estudaki.Modules.Ai.Infrastructure/
│       ├── Data/Mappings/AiMongoMappings.cs       # novo: mapeamento do Mongo (R14, R16)
│       ├── Repository/AIRepository.cs             # escrita condicional por Revision (0 = campo ausente)
│       └── Repository/AiConsultationRepository.cs # GROUP BY PromptHash
├── Web/Estudaki.Api/Controllers/Backoffice/
│   └── AiPromptsController.cs              # novo
└── Tests/Estudaki.Modules.Ai.Tests/        # + domínio, persistência, queries, commands e histórico (controller em Estudaki.Modules.Questions.Tests)
    # (remover os testes do CRUD antigo em Estudaki.Modules.Questions.Tests/StateChangingHandlersTests.cs)

Backend/docs/042-gestao-de-prompts-de-ia/README.md

Backoffice/src/app/
├── app.routes.ts                           # rotas /ai/prompts, /:name, /:name/edit
├── core/services/api-error.service.ts      # traduções ai_prompt.*
├── shared/layouts/base.layout/             # item "Prompts" no menu IA
└── modules/ai/
    ├── models/ai-prompt.ts
    ├── services/ai-prompt.service.ts (+ .spec)
    ├── services/prompt-markdown.ts (+ .spec)
    ├── services/text-diff.ts (+ .spec)
    └── views/
        ├── ai-prompt-list/
        ├── ai-prompt-detail/               # texto em uso + histórico + volta de versão
        ├── ai-prompt-editor/               # editor, pré-visualização, diff, canDeactivate
        └── components/
            ├── confirm-dialog/
            ├── prompt-markdown-view/
            └── text-diff-view/
```

**Structure Decision**: segue a estrutura existente do módulo AI (backend) e de
`modules/ai` (Backoffice, criado na #15). Nenhum projeto novo; nada a registrar no `.slnx`.

## Complexity Tracking

Sem violações a justificar.
