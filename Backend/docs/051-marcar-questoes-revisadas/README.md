# Marcar questões como revisadas e mostrar a situação na lista (#51)

## Resumo

- A questão guarda se já foi revisada por uma pessoa (`IsReviewed`). A marcação é única e vale em todas as
  provas em que ela está.
- A tabela de questões do Backoffice mostra a contagem de alternativas corretas e se cada questão está
  publicada e revisada.
- "Questão anulada" passa a ser gravada ao criar e editar.
- Uma gravação recusada passa a responder com erro, em vez de `200`.

## Como usar

No Backoffice, "Gerenciar exames" → aba "Questões":

| Ação no modal | Conteúdo | Marcação de revisada |
|---|---|---|
| Salvar | grava | mantém |
| Remover marcação e Salvar | grava | remove |
| Salvar como Revisado | grava | marca |
| Cancelar | descarta | não muda |

Revisão por IA, publicação, inclusão em outra prova e unificação de repetidas não mudam a marcação. Na
unificação, fica a da questão mantida.

## API

`PATCH /api/exams/{publicNoticeId}/exams/{examId}/questions/{questionId}` e
`POST /api/exams/{publicNoticeId}/exams/{examId}/questions` aceitam `reviewed`, ao lado de `question`:
`true` marca, `false` desmarca, `null` ou ausente mantém (na criação, equivale a não revisada).
`question.isReviewed` é ignorado, porque o modal pode estar com uma versão antiga da questão.

A listagem `GET /api/exams/{publicNoticeId}/exams/{examId}/questions` devolve `isReviewed`. Os endpoints
públicos de questões não devolvem esse campo.

## Comportamento em falha

Antes, `PATCH` e `POST` respondiam `200` com `success: false` quando a gravação era recusada. Agora respondem
Problem Details, sem gravar nada:

| Status | `code` |
|---|---|
| 400 | `validation.failed` |
| 404 | `question.not_found`, `exam.not_found`, `public_notice.not_found` |

O modal continua aberto, com o que foi digitado e a mensagem em português.

Conteúdo e marcação são gravados na mesma operação. A gravação substitui a questão inteira, sem controle de
versão: duas gravações no mesmo instante podem fazer uma prevalecer sobre a outra, como já acontecia.

## Configuração e banco

Nenhuma variável nova, migration ou script. Questões sem `IsReviewed` são lidas como não revisadas.

As questões marcadas como anuladas antes desta versão não foram gravadas e precisam ser marcadas de novo.
