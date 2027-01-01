# Specification Quality Checklist: Prompts complementares por categoria de prova na revisão por IA

**Purpose**: Validate specification completeness and quality before proceeding to planning
**Created**: 2027-01-01
**Feature**: [spec.md](../spec.md)

## Content Quality

- [x] No implementation details (languages, frameworks, APIs)
- [x] Focused on user value and business needs
- [x] Written for non-technical stakeholders
- [x] All mandatory sections completed

## Requirement Completeness

- [x] No [NEEDS CLARIFICATION] markers remain
- [x] Requirements are testable and unambiguous
- [x] Success criteria are measurable
- [x] Success criteria are technology-agnostic (no implementation details)
- [x] All acceptance scenarios are defined
- [x] Edge cases are identified
- [x] Scope is clearly bounded
- [x] Dependencies and assumptions identified

## Feature Readiness

- [x] All functional requirements have clear acceptance criteria
- [x] User scenarios cover primary flows
- [x] Feature meets measurable outcomes defined in Success Criteria
- [x] No implementation details leak into specification

## Notes

- `review-question` é citado porque a própria issue o define como o prompt padrão.
- Nenhum marcador de dúvida: os pontos em aberto têm padrão registrado em Assumptions ou em Clarifications.
- SC-005 depende do texto cadastrado e da resposta da IA; é medido depois da entrega e não bloqueia o merge.
