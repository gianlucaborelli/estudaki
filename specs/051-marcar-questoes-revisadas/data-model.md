# Data Model: Marcar questões como revisadas (#51)

## Question (coleção `questions`)

| Campo | Tipo | Regra |
|---|---|---|
| `IsReviewed` | `bool`, padrão `false` | Vale para todas as provas da questão. Ausente no documento equivale a `false`. |
| `IsNullified` | `bool`, padrão `false` | Já existente. Vale para todas as provas. Passa a ser gravado ao criar e editar; independe de `IsReviewed`. |

Regra na entidade: `ApplyReview(bool? reviewed)` muda a marcação só quando `reviewed` tem valor.

| Situação atual | `Reviewed = null` | `Reviewed = true` | `Reviewed = false` |
|---|---|---|---|
| Não revisada | não revisada | revisada | não revisada |
| Revisada | revisada | revisada | não revisada |

A coluna `null` é o "Salvar"; `true`, o "Salvar como Revisado"; `false`, o "Salvar" depois de remover a
marcação no modal.

## Commands

| Command | Campo novo | Regra |
|---|---|---|
| `UpdateQuestionCommand` | `bool? Reviewed = null` | Aplicado com `ApplyReview` na mesma gravação do conteúdo |
| `CreateQuestionCommand` | `bool? Reviewed = null` | Aplicado à questão nova antes de gravar |

## QuestionDto

| Campo | Tipo | Regra |
|---|---|---|
| `IsReviewed` | `bool?` | Preenchido só na listagem do Backoffice; omitido do JSON quando `null`; ignorado na entrada |
| `IsNullified` | `bool?` | Já existente. Na entrada, `null` mantém o valor (edição) ou equivale a `false` (criação) |

## Códigos de erro (`QuestionErrorCodes`)

`question.not_found`, `exam.not_found`, `public_notice.not_found`.

## Backoffice

- `Question.isReviewed?: boolean`: ausente é tratado como não revisada.
- Intenção enviada ao salvar: `reviewed: true | false | null`.
