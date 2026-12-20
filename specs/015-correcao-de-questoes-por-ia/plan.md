# Implementation Plan: Correção de questões por IA com aceite humano e controle de tokens

**Branch**: `feat/15-correcao-de-questoes-por-ia` | **Date**: 2026-12-19 | **Spec**: [spec.md](./spec.md)

**Issue**: #15

## Summary

A pessoa administradora dispara pelo Backoffice a revisão por IA de um edital ou de uma questão.
O módulo **Questions** grava uma marca por questão (`Pending`) no Postgres e publica um
`AiConsultationRequested` por marca. Um worker do módulo **AI**, hospedado na API, chama o
provedor (até 20 consultas simultâneas) e grava o registro completo no S3 e a consulta (tokens,
prompt e hash) no Postgres. Depois publica `AiConsultationCompleted`. O consumidor do Questions
lê o registro, compara a questão enviada com a corrigida campo a campo e deixa a revisão
"aguardando decisão" (ou "decidida", se nada mudou). Um notificador em memória empurra a
conclusão por **SSE** para o modal aberto. A pessoa aceita ou recusa cada item, e o aceite é
aplicado pelas regras da edição normal, depois de conferir se o item está desatualizado.
O gasto aparece na nova página **IA → Uso de IA**.

## Technical Context

**Language/Version**: C# / .NET 10 (backend); TypeScript ~6.0 / Angular 22 (Backoffice)

**Primary Dependencies**: ASP.NET Core 10 (inclui `TypedResults.ServerSentEvents`), EF Core 10 +
Npgsql 10.0.3, MongoDB.Driver, Microsoft.Extensions.AI + OpenAI SDK (timeout e retry do SDK),
FluentValidation, `IMessageBus` (RabbitMQ.Client 7), `IJsonStorage` (S3); Angular Material/CDK,
`EventSource` nativo. **Nenhuma biblioteca nova** (ver Complexity Tracking).

**Storage**: PostgreSQL (schema novo `Ai` com `Ai.Consultations`; schema `Questions` com 2
tabelas novas), MongoDB (questões, textos de apoio, prompts, sem mudança de schema), S3 (registro
de cada consulta em `ai/question-review/{id}/default.json`).

**Testing**: xUnit com fakes escritos à mão (padrão de `Estudaki.Modules.Questions.Tests`);
Vitest no Backoffice.

**Target Platform**: container Linux único (API em loopback, Backoffice SSR Node atrás do Traefik).

**Project Type**: web (backend modular + Backoffice Angular).

**Performance Goals**: disparo de até 200 questões em < 5 s (SC-001: só grava e publica, não
espera a IA); aviso no modal em ≤ 5 s após a conclusão (SC-008).

**Constraints**: fila nos dois sentidos; o módulo AI não conhece questões (FR-012); nenhuma
alteração sem aceite (FR-006); imagens nunca enviadas (FR-007a); a revisão é só de forma, e
gabarito, letras e ordem nunca mudam (FR-015); migrations aplicadas manualmente.

**Scale/Scope**: editais de dezenas a ~200 questões; uma instância da API; poucas pessoas
administradoras simultâneas.

## Constitution Check

*GATE: verificado antes da fase 0 e de novo depois da fase 1.*

| Princípio | Como o plano cumpre | Status |
|---|---|---|
| I. Fronteiras rígidas | AI e Questions falam só por `IMessageBus` e por contratos em `Estudaki.Commons.Core/AI/Consultations`. Cada um tem o próprio `DbContext`/schema. O gasto por edital usa a `Reference` opaca. | ✅ |
| II. Camadas/CQRS | Toda escrita é command (`RequestPublicNoticeReview`, `RequestQuestionReview`, `RunAiConsultation`, `CompleteQuestionReview`, `ExpirePendingQuestionReviews`, `DecideQuestionReviewItem`), toda leitura é query, sempre com validadores FluentValidation. Controllers finos. O provedor fica atrás de `IAIService` (Adapter). A comparação é uma função pura no Domain. | ✅ |
| III. Assíncrono confiável | Workers são `BackgroundService` com assinatura em `ExecuteAsync`, retry periódico e escopo por mensagem. Consumidores idempotentes (R7, tabela em `contracts/messaging.md`). Falhas parciais documentadas: publicação (marca `Failed`), S3 (fica `Processing`, vai para a fila de erro e é retomada), aplicação × decisão (R4). Timeout e retry do SDK OpenAI declarados como política explícita (R6). | ✅ |
| IV. Testes | Domínio, handlers, consumidores e adapter cobertos (ver Testing). | ✅ |
| V. SEO (Frontend) | Frontend público não muda. | n/a |
| VI. Segurança | Todos os endpoints (inclusive o SSE) com `[Authorize(Roles = "Admin,Backoffice")]`. Chave da IA só em secrets. Nenhuma URL ou conteúdo de imagem vai à IA. | ✅ |
| VII. Observabilidade | Logs estruturados no worker (id da consulta, tipo, tentativa, status, tokens), sem prompt nem conteúdo no log. Trace propagado pelo `MessageTracing`. Falhas do provedor registradas com a resposta e o `ConsultationId`. | ✅ |
| VIII. Simplicidade | SSE nativo em vez de SignalR; notificador em memória; uma decisão por chamada; sem parser HTML; projetos novos justificados abaixo. | ✅ |
| IX. Idioma | Código, logs e `title` dos erros em inglês; `code` estável; Backoffice com tradutor central por `code` (R10) e textos em português. | ✅ |
| Stack: migrations | Geradas com `dotnet ef migrations add` por `DbContext`; scripts `--idempotent` em `Backend/docs/015-correcao-de-questoes-por-ia/`; nada aplicado por agente fora de banco efêmero. | ✅ |
| Stack: `.slnx` | Projetos novos e a remoção de `Ai.Data` só via `dotnet sln`. | ✅ |
| Stack: Problem Details | Os endpoints novos usam `ApiProblem` com `code` e `traceId`. | ✅ |
| Backoffice | `modules/ai/{models,services,views}`, standalone, signals, service do módulo, rota com `backofficeGuard`. | ✅ |
| Documentação | `Backend/docs/015-correcao-de-questoes-por-ia/README.md` + scripts SQL; novas configs e filas no `Backend/readme.md`. | ✅ |

**Pós-design**: sem violações. Os itens do Complexity Tracking são acréscimos justificados, não
exceções a princípios.

## Project Structure

### Documentation (this feature)

```text
specs/015-correcao-de-questoes-por-ia/
├── spec.md
├── plan.md              # este arquivo
├── research.md          # R1–R12
├── data-model.md
├── quickstart.md
├── contracts/
│   ├── http-api.md
│   ├── messaging.md
│   └── realtime-sse.md
├── checklists/requirements.md
└── tasks.md             # /speckit-tasks
```

### Source Code (repository root)

```text
Backend/src/
├── Core/Estudaki.Commons.Core/AI/
│   ├── IAIService.cs                         # + RunAgentWithUsageAsync
│   ├── AIAgentResult.cs                      # novo
│   ├── AIResponseFormatException.cs          # novo
│   └── Consultations/                        # novo: contrato neutro
│       ├── AiConsultationType.cs, AiConsultationRequested.cs, AiConsultationCompleted.cs
│       ├── AiConsultationRecord.cs, AiConsultationStorage.cs, AiConsultationPrompts.cs
│       └── QuestionReview/ReviewQuestionInput.cs, QuestionReview.cs   # movidos de Questions.Application
├── Modules/AI/
│   ├── Estudaki.Modules.Ai.Domain/Entities/AiConsultation.cs          # novo
│   ├── Estudaki.Modules.Ai.Application/
│   │   ├── Consultations/RunAiConsultationCommand(+Handler, Validator).cs
│   │   ├── Usage/GetAiUsageQuery(+Handler).cs, AiUsageCalendar.cs
│   │   └── Interfaces/IAiConsultationRepository.cs, IAiConsultationEventPublisher.cs
│   ├── Estudaki.Modules.Ai.Adapter/Services/OpenAIChatService.cs     # devolve tokens/bruto
│   ├── Estudaki.Modules.Ai.Infrastructure/
│   │   ├── Data/AiDbContext.cs, Data/Migrations/                      # novo (schema Ai)
│   │   └── Repository/AiConsultationRepository.cs
│   ├── Estudaki.Modules.Ai.WorkerService/                             # NOVO projeto
│   │   ├── AiConsultationWorker.cs, AiConsultationEventPublisher.cs
│   │   └── AiConsultationsExtensions.cs                               # AddAiConsultations()
│   └── Estudaki.Modules.Ai.Data/                                      # REMOVIDO (órfão)
├── Modules/Questions/
│   ├── ...Domain/Entities/QuestionReviewRequest.cs, QuestionReviewDecision.cs
│   ├── ...Domain/Reviews/QuestionReviewComparer.cs, ReviewContentFormatter.cs  # funções puras
│   ├── ...Domain/Repositories/IQuestionReviewRepository.cs
│   ├── ...Application/Commands/Reviews/
│   │   ├── RequestPublicNoticeReviewCommand(+Handler, Validator).cs   # substitui ReviewQuestionsByPublicNoticeId
│   │   ├── RequestQuestionReviewCommand(+Handler).cs
│   │   ├── CompleteQuestionReviewCommand(+Handler).cs
│   │   ├── ExpirePendingQuestionReviewsCommand(+Handler).cs
│   │   └── DecideQuestionReviewItemCommand(+Handler, Validator).cs
│   ├── ...Application/Queries/Reviews/
│   │   ├── GetPublicNoticeReviewProgressQuery, GetQuestionReviewHistoryQuery
│   │   └── GetQuestionReviewDetailQuery
│   ├── ...Application/Reviews/IQuestionReviewNotifier.cs, IAiConsultationRequester.cs
│   ├── ...Infrastructure/Data/QuestionsDbContext.cs (+2 entidades), Data/Migrations/
│   ├── ...Infrastructure/Data/Repositories/QuestionReviewRepository.cs
│   ├── ...Infrastructure/Reviews/InMemoryQuestionReviewNotifier.cs
│   └── ...WorkerService/
│       ├── QuestionReviewCompletionWorker.cs, QuestionReviewTimeoutWorker.cs
│       ├── AiConsultationRequester.cs                                 # publica no IMessageBus
│       └── QuestionReviewsExtensions.cs                               # AddQuestionReviews()
├── Infrastructure/Estudaki.Infrastructure.Crosscutting/ConfigureExtensions.cs  # + AddAiConsultations, AddQuestionReviews
├── Web/Estudaki.Api/Controllers/Backoffice/
│   ├── QuestionReviewsController.cs          # api/questions/... + SSE
│   └── AiConsultationsController.cs          # api/ai/consultations/usage
└── Tests/
    ├── Estudaki.Modules.Ai.Tests/            # NOVO projeto
    └── Estudaki.Modules.Questions.Tests/     # + testes de revisão

Backend/docs/015-correcao-de-questoes-por-ia/
├── README.md, AiDbContext.sql, QuestionsDbContext.sql

Backoffice/src/
├── server.ts                                 # proxy: streaming de text/event-stream
└── app/
    ├── app.routes.ts                         # + ai/usage (backofficeGuard)
    ├── core/services/api-error.service.ts    # novo: tradução por code
    ├── shared/layouts/base.layout/base.layout.html   # + item "IA" → "Uso de IA"
    └── modules/
        ├── exams/views/components/questions-manager-component/  # + botão "Revisar com IA"
        ├── exams/views/components/question-review-dialog/       # novo modal (lista, painel, histórico)
        ├── exams/services/question-review.service.ts (+ .spec)  # HTTP + EventSource
        ├── exams/models/question-review.ts
        └── ai/{models,services,views/ai-usage}/                 # novo: página Uso de IA
```

**Structure Decision**: o padrão existente de monólito modular. O módulo AI ganha Postgres e um
`WorkerService`, como Questions e Analytics. O modal fica em `modules/exams`, porque nasce da aba
Questões. A página de gasto fica em `modules/ai`, já pronta para receber "Prompts" (#42).

## Implementation notes (por camada)

- **Remoções/substituições**: `ReviewQuestionsByPublicNoticeIdCommand` (+ handler, `QuestionReviewResult`,
  `IAQuestion` e `QuestionExtensions.ToIaQuestion`, que tinha o bug de `string.Join(" ", string)`) e
  `Questions.Application/AI/QuestionReview.cs` saem e dão lugar ao fluxo por fila e aos tipos do Core.
- **Pedido por edital**: lê as questões e os textos de apoio do edital uma vez. Exclui as questões com
  marca em andamento (consulta em lote). Insere as marcas e publica em sequência, com um
  `try/catch` por publicação (FR-005). Com `dryRun`, só conta. O índice único parcial (data-model)
  resolve a corrida entre dois disparos: um conflito de inserção conta como "já em andamento".
- **`RequestedBy`**: id do usuário autenticado (`ClaimTypes.NameIdentifier`), passado pelo controller
  no command.
- **Aplicação de item aceito**: reutiliza as regras de `UpdateQuestionCommandHandler` e
  `UpdateQuestionSupportCommandHandler`, com um método novo no repositório para a escrita condicional
  (R4). Não aceita mudanças em `Type`, `Choices[].Option`/`IsCorrect` nem na lista de textos de apoio.
- **Configuração nova**: `Ai:Consultations:MaxConcurrency` (20), `Questions:Reviews:PendingTimeoutMinutes`
  (30). Documentar no README da feature e no `Backend/readme.md`, junto com as filas
  `AiConsultationWorker` e `QuestionReviewCompletionWorker`.
- **Backoffice**: o modal usa `MatDialog`, com estado em signals. O botão "Revisar com IA" na toolbar
  da aba Questões abre o modal do edital (`publicNoticeId` da página). A confirmação de "Revisar tudo"
  chama `POST` com `dryRun: true` e depois `dryRun: false`. Os textos de situação e de motivo seguem
  `contracts/http-api.md`. A página "Uso de IA" tem período, filtros (tipo, modelo, edital) e tabelas
  por dia e por modelo.

## Testing

**Backend (xUnit)**
- `Estudaki.Modules.Ai.Tests`:
  - `AiConsultation`: transições e estados finais.
  - `RunAiConsultationCommandHandler`: sucesso (S3 + `Completed` + aviso), falha do provedor,
    resposta inválida, prompt inexistente (`Failed` e aviso `Failed`, sem exceção), reentrega
    `Completed` sem chamar o provedor, `Failed` sem efeito, `Processing` retomado, falha do S3
    (fica `Processing` e lança).
  - `OpenAIChatService.RunAgentWithUsageAsync` com `IChatClient` simulado: devolve tokens, modelo e
    texto bruto, e lança `AIResponseFormatException` em JSON inválido.
  - `GetAiUsageQuery`/`AiUsageCalendar`: limite do dia em America/Sao_Paulo e filtros.
  - `AiConsultationWorker`: assina sem bloquear e tenta de novo se o broker cair.
- `Estudaki.Modules.Questions.Tests`:
  - `ReviewContentFormatter`: `<img>` → `[imagem]`, devolução das imagens, contagem divergente.
  - `QuestionReviewComparer`: um item por campo alterado; nada para campos iguais; descarte de
    gabarito, letra, ordem, estrutura e imagem; `SubAreas` como um item.
  - `QuestionReviewRequest`: transições, aviso repetido e aviso depois do timeout.
  - Pedido por edital (enviadas, puladas, falha de publicação, edital vazio, `dryRun`) e avulso
    (em andamento → `already_in_progress`).
  - `CompleteQuestionReviewCommandHandler`: com itens, sem itens, falha, aviso repetido, outro
    tipo, notificação emitida.
  - `DecideQuestionReviewItemCommandHandler`: aceite aplicado, recusa, desatualizado, já decidido,
    texto de apoio compartilhado, classificação inválida, último item → `Decided`.
  - `ExpirePendingQuestionReviewsCommandHandler`: expira só `Pending` vencidas.
  - Controller: os `code` do Problem Details de cada erro do contrato.

**Backoffice (Vitest)**: `question-review.service` (mapeamento HTTP, reconexão → recarga),
`api-error.service` (tradução e fallback), lógica do modal (contadores e atualização da questão
aberta por evento) e `ai-usage` service.

## Complexity Tracking

| Acréscimo | Por que é necessário | Alternativa mais simples rejeitada porque |
|---|---|---|
| Projeto `Estudaki.Modules.Ai.WorkerService` | O princípio III exige o consumidor como `BackgroundService` no `*.WorkerService` do próprio módulo. | Pôr o worker no `Ai.Infrastructure` foge da estrutura de módulo da constituição. |
| `AiDbContext` (schema `Ai`) e migration | A issue fixa `Ai.Consultations` no Postgres, e o princípio I exige um contexto por módulo. | Gravar o gasto no MongoDB: a issue escolheu o Postgres pela agregação por período. |
| Projeto `Estudaki.Modules.Ai.Tests` | O módulo AI passa a ter handlers e adapter com testes obrigatórios (princípio IV). | Pôr os testes num projeto de outro módulo mistura fronteiras. |
| Referências de pacote no `Ai.Infrastructure`: `Npgsql.EntityFrameworkCore.PostgreSQL` 10.0.3 e `Microsoft.EntityFrameworkCore.Design` | Necessárias para o `AiDbContext`. Os dois pacotes **já estão no repositório**, nas mesmas versões, e não são bibliotecas novas. **Aprovado pela pessoa responsável em 2026-12-19** (princípio VIII; registrar no PR). | — |
| Endpoint SSE e streaming no proxy | FR-032/FR-033 (tempo real). | SignalR/WebSocket (R1): dependência npm nova e tratamento de `upgrade` no proxy. |
| Pacote `DiffPlex` 1.9.0 no `Questions.Domain` (revisão de escopo de 2026-12-19) | Divide cada item em mudanças por palavra (FR-013a). Biblioteca só de cálculo (MIT, sem I/O), então não fere a regra de `Domain` sem infraestrutura. **Aprovado pela pessoa responsável em 2026-12-19** (princípio VIII; registrar no PR). Desenho em `design-revisao-por-mudanca.md`. | Diff próprio (LCS/Myers): mais código para manter e testar, sem ganho. |

Nenhuma emenda da constituição é necessária.

## Decisões confirmadas (2026-12-19)

- Tempo real por **SSE** (R1), a ser validado nos cenários 4 e 13 do `quickstart.md`. Se não atender, volta para avaliação de WebSocket/SignalR.
- Pacotes `Npgsql.EntityFrameworkCore.PostgreSQL` 10.0.3 e `Microsoft.EntityFrameworkCore.Design` aprovados para o `Ai.Infrastructure`.
- Uma decisão por chamada em `POST /api/questions/reviews/{reviewId}/decisions`.
