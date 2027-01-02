# Implementation Plan: Contrato de erros localizados na API e exibição no Frontend e Backoffice

**Issue**: #3 — [Feature] Contrato de erros: Problem Details localizados na API e exibição no Frontend e Backoffice

**Branch**: `feat/3-contrato-de-erros` | **Date**: 2027-01-02 | **Spec**: [spec.md](./spec.md)

## Summary

Cada módulo passa a declarar os seus erros (`code`, tipo e título) e os textos em `pt-BR` em recursos `.resx`. Um escritor único no Crosscutting transforma qualquer falha (resultado de comando, validação, exceção, 401/403, rota inexistente, 429, JSON inválido) em Problem Details localizado, e os controllers só escolhem o erro. O Backoffice ganha aviso central por snackbar, destaque de campos e ida ao login quando a sessão expira; o Frontend exibe as mensagens da API nos dois formulários. Os dicionários dos clientes saem. Tudo em um PR.

## Technical Context

**Language/Version**: C# / .NET 10; TypeScript com Angular 22 (Backoffice) e SvelteKit 2 / Svelte 5 (Frontend)

**Primary Dependencies**: ASP.NET Core, FluentValidation, `System.Resources`; Angular Material/CDK (`MatSnackBar`, `Clipboard`). Nenhuma biblioteca nova

**Storage**: N/A; nenhuma migration

**Testing**: xUnit (com o `TestHost` já presente em `Estudaki.Modules.Identity.Tests`); Vitest no Backoffice e no Frontend

**Target Platform**: imagem Docker única (API em loopback; Frontend e Backoffice SSR)

**Project Type**: web (monólito modular + site + painel)

**Performance Goals**: nenhum custo nas respostas de sucesso além da leitura do `Accept-Language`

**Constraints**: `code` e respostas de sucesso não mudam; `CurrentCulture` continua invariante (R10); SSE não pode ser bufferizado

**Scale/Scope**: 12 controllers, cerca de 35 validators, cerca de 50 códigos, 13 telas do Backoffice e 2 formulários do Frontend

Sem NEEDS CLARIFICATION: decisões em [research.md](./research.md).

## Constitution Check

*GATE: avaliado antes da Phase 0 e revisto após a Phase 1.*

| Princípio | Situação | Como |
|---|---|---|
| I. Monólito modular | ✅ | Cada módulo é dono dos seus códigos e textos; contrato neutro em `Commons.Core`; composição no Crosscutting. |
| II. Camadas, DDD, CQRS | ✅ | `Application` conhece `ErrorKind`, não HTTP. Controllers ficam mais finos, sem `try/catch`. |
| III. Assíncrono confiável | ✅ n/a | Consumidores não mudam. |
| IV. Testes | ✅ | Pipeline com `TestHost`, cobertura de textos, handlers alterados (inclusive os sem endpoint, que não tinham teste), serviços e interceptor do Backoffice, mapeamento do Frontend. |
| V. SEO / Frontend | ✅ | SSR, URLs e páginas de conteúdo sem mudança. |
| VI. Segurança | ✅ | Detalhes internos nunca saem; 401/403 sem redirecionamento; `returnUrl` continua restrito a caminhos internos. |
| VII. Observabilidade | ✅ | `traceId` igual ao dos logs; exceções registradas pelo handler (R7, R11). Logs em inglês, sem dados enviados. |
| VIII. Simplicidade | ✅ | Sem projeto nem biblioteca nova; recursos nativos do .NET e do Angular Material. |
| IX. Idioma | ✅ | É a migração prevista na emenda 2.0.0. |
| X. Interface calma | ✅ | Os formulários usam as áreas de erro atuais. O `/speckit-design` decide a dispensa. |
| Problem Details | ✅ | Implementa a regra e encerra o "Status: ainda não implementado". |
| Migrations | ✅ n/a | Sem mudança de schema. |
| Documentação | ✅ | `Backend/docs/003-contrato-de-erros/README.md`, com o passo a passo de novo código e novo idioma; `Backend/readme.md` aponta para ele. |

**Pós-design**: sem violações; Complexity Tracking vazio.

**Constituição**: ao fim, o "Status" de "Erros da API" e o parágrafo "Migração (emenda 2.0.0)" ficam desatualizados. A correção é uma emenda PATCH, por `/speckit-constitution`, no mesmo PR.

## Riscos

| Risco | Tratamento |
|---|---|
| `[ApiController]` muda o binding de quatro controllers | Opções da R8 e testes de pipeline em cada endpoint de escrita |
| Ordem do pipeline perde o idioma ou o formato | Testes com exceção, 401 e `Accept` diferente de JSON |
| Exceção tratada some dos logs no .NET 10 | Log explícito, coberto por teste (R7) |
| A validação de conteúdo recusa registros legítimos | Imagem e fórmula contam como conteúdo; tipo e áreas ficam de fora (R20) |
| Tela do Backoffice esquecida | Lista em [contracts/clients-ui.md](./contracts/clients-ui.md); busca por `subscribe` sem `error` na revisão |
| PR grande | Commits por etapa: núcleo, módulos, controllers, Backoffice, Frontend |

## Project Structure

### Documentation (this feature)

```text
specs/003-contrato-de-erros/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── design.md            # /speckit-design
├── contracts/
│   ├── http-errors.md
│   └── clients-ui.md
└── tasks.md             # /speckit-tasks
```

### Source Code (repository root)

```text
Backend/src/
├── Core/Estudaki.Commons.Core/
│   ├── Errors/                              # novo: ErrorDefinition, ErrorKind, ErrorCatalog, WithLocalizedMessage
│   └── CQRS/CommandHandler.cs               # AddError(ErrorDefinition); CommandResult.Error
├── Infrastructure/Estudaki.Infrastructure.Crosscutting/
│   ├── Errors/                              # novo: registro dos catálogos, escritor, exception handler,
│   │                                        #   ApiErrorResult, 401/403, model state, idiomas, erros comuns e .resx
│   └── ConfigureExtensions.cs               # AddApiErrors / UseApiErrors
├── Modules/<Módulo>/Estudaki.Modules.<Módulo>.Application/
│   ├── Errors/                              # novo: definições, chaves de validação, Errors.resx
│   └── …                                    # validators e handlers sem texto fixo
├── Modules/<Módulo>/Estudaki.Modules.<Módulo>.Infrastructure/   # registra o ErrorCatalog
├── Web/Estudaki.Api/
│   ├── Http/ApiProblem.cs                   # removido
│   ├── Security/RateLimiting.cs             # 429 pelo escritor central
│   ├── Controllers/**                       # só escolhem o erro
│   └── Program.cs                           # ordem do pipeline
└── Tests/
    ├── Estudaki.Modules.Identity.Tests/     # pipeline completo
    ├── Estudaki.Infrastructure.Crosscutting.Tests/   # cobertura de textos e varreduras
    └── Estudaki.Modules.{Questions,Ai,Analytics}.Tests/

Backend/docs/003-contrato-de-erros/README.md

Backoffice/src/
├── server.ts                                # Accept-Language no proxy
└── app/
    ├── app.config.ts
    ├── core/interceptors/session-expired.interceptor.ts   # novo
    ├── core/services/api-error.service.ts   # leitura, notify, fieldErrors; sem dicionários
    ├── shared/component/error-snackbar/     # novo: 500 com traceId
    ├── shared/forms/field-error-state-matcher.ts   # novo
    └── modules/{ai,analytics,exams,login}/views/**

Frontend/src/
├── lib/server/api.ts                        # novo: apiFetch
├── lib/api/api-request-error.ts             # lê o Problem Details; toFormErrors
├── lib/{contact,questions}/service/*.ts
├── lib/server/analytics-proxy.ts
└── routes/{contact,questions/[id],sitemap.xml}/
```

**Structure Decision**: estrutura atual do monorepo, sem projeto novo.

## Complexity Tracking

Sem violações.
