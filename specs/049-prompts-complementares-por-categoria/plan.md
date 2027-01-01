# Implementation Plan: Prompts complementares por categoria de prova na revisão por IA

**Issue**: #49 — [Feature] Prompts complementares por categoria de prova na revisão por IA

**Branch**: `feat/49-prompts-complementares-por-categoria` | **Date**: 2027-01-01 | **Spec**: [spec.md](./spec.md)

## Summary

Cada prompt padrão passa a aceitar complementos por categoria de prova. O complemento é um `AIPrompt` com um campo `Complement`, na mesma coleção, e por isso herda versões, histórico e volta da #42. O pedido de consulta ganha `Category`, preenchida com a categoria do edital; um montador único no módulo de IA junta padrão, regra de precedência e complementos ativos na ordem, e serve tanto à consulta quanto ao "Ver texto final". Os complementos usados são gravados numa tabela nova do Postgres e no registro do bucket, de onde o modal de revisão os lê.

## Technical Context

**Language/Version**: C# / .NET 10 (backend); TypeScript 6 / Angular 22 (Backoffice)

**Primary Dependencies**: ASP.NET Core, FluentValidation, MongoDB.Driver, EF Core/Npgsql; Angular Material/CDK. Nenhuma biblioteca nova

**Storage**: MongoDB `ai_prompts` (ampliada) e `ai_prompt_complement_orders` (nova); Postgres `Ai.ConsultationComplements` (nova, migration aditiva); bucket: registro ampliado

**Testing**: xUnit em `Estudaki.Modules.Ai.Tests` e `Estudaki.Modules.Questions.Tests`; Vitest no Backoffice; validação em bancos efêmeros

**Target Platform**: imagem Docker única (API em loopback, Backoffice SSR)

**Project Type**: web (monólito modular + painel Angular)

**Performance Goals**: até duas leituras pequenas no Mongo e um `UPDATE` a mais por consulta, irrelevantes perto do tempo da IA

**Constraints**: texto idêntico ao atual sem complementos (SC-003); hash por prompt, nunca do texto combinado (FR-018); prévia igual ao enviado (FR-021a)

**Scale/Scope**: 1 tipo de consulta, 5 categorias, poucos complementos por categoria; 1.360 questões da OAB

Sem NEEDS CLARIFICATION: decisões em [research.md](./research.md).

## Constitution Check

*GATE: avaliado antes da Phase 0 e revisto após a Phase 1.*

| Princípio | Situação | Como |
|---|---|---|
| I. Monólito modular | ✅ | Categoria viaja em `AiConsultationRequested`; catálogo neutro em `Commons.Core` (R4, R5). Questions lê o registro do bucket, não o módulo de IA (R10). |
| II. Camadas, DDD, CQRS | ✅ | Regras em `AIPrompt` e `AIPromptComplementOrder`, sem atributos do driver; commands e queries com FluentValidation; controller novo fino. |
| III. Assíncrono confiável | ✅ | Consumidor continua idempotente; retomada substitui os complementos gravados. Exclusão entre dois bancos com falha parcial documentada (R12). |
| IV. Testes | ✅ | Domínio, montador, handlers e consumidor com caminho feliz e falhas; Vitest na seção, no editor e no painel. |
| V. SEO / Frontend | ✅ n/a | Site público não muda. |
| VI. Segurança | ✅ | Autorização igual às telas de IA; texto renderizado sem `innerHTML`; sem segredos nem configuração nova. |
| VII. Observabilidade | ✅ | Logs com nome, hashes, categoria e resultado; nunca texto, título ou autoria. Contexto de trace já propagado pelo barramento. |
| VIII. Simplicidade | ✅ | Sem projeto, módulo, banco, fila ou biblioteca nova. Coleção de ordem justificada na R3. |
| IX. Idioma | ✅ | Código e erros em inglês; telas em português. A regra de precedência é conteúdo de prompt, em português como ele (R7). |
| X. Interface calma (Frontend) | ✅ n/a | Nada muda em `Frontend/`. |
| Problem Details | ✅ | Códigos novos `ai_prompt_complement.*`. |
| Migrations | ✅ | Gerada por `dotnet ef`, aditiva; script idempotente em `Backend/docs/049-…/`; aplicação manual, antes do merge. |
| Documentação | ✅ | `Backend/docs/049-prompts-complementares-por-categoria/README.md`; evento, tabela e exclusão não transacional também no `Backend/readme.md`. |

**Pós-design**: sem violações; Complexity Tracking vazio.

## Riscos

| Risco | Tratamento |
|---|---|
| Merge publicado sem a tabela nova: todas as consultas de IA falham | Script aplicado antes do merge; aviso em destaque no README e no PR (R16) |
| A IA segue as regras de subárea do padrão em vez do complemento | Regra de precedência cita essas regras pelo nome (R7); SC-005 mede o resultado |
| Complemento apagado no instante em que uma consulta o lê | Janela de milissegundos; o texto fica no registro (R12) |

## Project Structure

### Documentation (this feature)

```text
specs/049-prompts-complementares-por-categoria/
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
│   ├── AiConsultationPrompts.cs             # + Categories, ComplementRule
│   ├── AiConsultationRequested.cs           # + Category
│   └── AiConsultationRecord.cs              # + Instructions, Complements
├── Modules/AI/
│   ├── Estudaki.Modules.Ai.Domain/Entities/
│   │   ├── AIPrompt.cs                      # complemento: criar, salvar, ativar
│   │   ├── AIPromptComplement.cs            # novo
│   │   ├── AIPromptComplementOrder.cs       # novo
│   │   ├── AiConsultation.cs                # UsePrompt com complementos
│   │   └── AiConsultationComplement.cs      # novo
│   ├── Estudaki.Modules.Ai.Application/
│   │   ├── Prompts/AIPromptAssembler.cs     # novo (R6)
│   │   ├── Prompts/Complements/             # novo: commands, queries, DTOs, erros
│   │   ├── Prompts/                         # lista, detalhe, histórico e volta aceitam complemento
│   │   ├── Interfaces/                      # consultas de complementos, ordem, exclusão, contagem
│   │   └── Consultations/                   # command com Category; handler usa o montador
│   └── Estudaki.Modules.Ai.Infrastructure/
│       ├── Data/AiDbContext.cs, Data/Migrations/   # AddConsultationComplements
│       ├── Data/Mappings/AiMongoMappings.cs
│       └── Repository/                      # AIRepository, AiConsultationRepository, ordem
├── Modules/Questions/Estudaki.Modules.Questions.Application/
│   ├── Commands/Reviews/RequestQuestionReview/       # envia a categoria (R11)
│   ├── Commands/Reviews/RequestPublicNoticeReview/   # envia a categoria
│   └── Reviews/                             # Request com categoria; detalhe com prompts
├── Web/Estudaki.Api/Controllers/Backoffice/
│   ├── AiPromptComplementsController.cs     # novo
│   ├── AiPromptsController.cs
│   └── QuestionReviewsController.cs
└── Tests/Estudaki.Modules.{Ai,Questions}.Tests/

Backend/docs/049-prompts-complementares-por-categoria/{README.md, AiDbContext.sql}

Backoffice/src/app/
├── app.routes.ts                            # /ai/prompts/:name/complements/new
├── core/services/api-error.service.ts       # traduções novas
├── modules/ai/
│   ├── models/ai-prompt.ts, models/ai-prompt-complement.ts
│   ├── services/ai-prompt-complement.service.ts
│   └── views/{ai-prompt-detail, ai-prompt-editor, components/prompt-complements, components/final-text-dialog}
└── modules/exams/
    ├── models/question-review.ts
    └── views/components/question-review-dialog/   # prompts usados
```

**Structure Decision**: segue a estrutura da #42 (módulo AI e `modules/ai`) e da #15 (revisões). Nenhum projeto novo; nada a registrar no `.slnx`.

## Complexity Tracking

Sem violações a justificar.
