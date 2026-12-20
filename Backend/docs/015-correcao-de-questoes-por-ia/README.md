# 015 — Correção de questões por IA com aceite humano e controle de tokens

**Issue**: #15 · **Branch**: `feat/15-correcao-de-questoes-por-ia` · Especificação em
[`specs/015-correcao-de-questoes-por-ia`](../../../specs/015-correcao-de-questoes-por-ia/spec.md).

## Resumo

A IA revisa a **forma** das questões de um edital (erros de OCR, acentuação, pontuação, classificação),
sem nunca mudar a questão sozinha. Cada mudança sugerida vira um item que uma pessoa aceita ou recusa.

- O módulo **Questions** registra o pedido no Postgres (`Questions.QuestionAiConsultations`), monta a
  questão em texto (cada imagem vira `[imagem]`, a URL não é enviada) e publica `AiConsultationRequested`.
- O módulo **AI** consome a fila, chama o provedor, grava o registro completo da consulta no bucket
  (`ai/question-review/{id}/default.json`: prompt, entrada, resposta bruta e saída) e o consumo de
  tokens no Postgres (`Ai.Consultations`), e publica `AiConsultationCompleted`.
- O módulo **Questions** compara a questão enviada com a corrigida, campo a campo e por id de conteúdo,
  e a revisão passa a **Aguardando decisão** (ou **Decidida**, se não houver mudanças).
- Os módulos não se referenciam: os contratos ficam em `Estudaki.Commons.Core/AI/Consultations`.

Situações da revisão: `Pending` → `AwaitingDecision` → `Decided`, ou `Failed` com o motivo
(`publish_failed`, `timeout`, `provider_error`, `invalid_response`, `prompt_not_found`).

## Como usar

**Backoffice → Provas → edital → aba Questões → "Revisar com IA"** abre o modal da revisão:

- **Revisar tudo** mostra antes quantas questões serão enviadas e quantas serão puladas (já em revisão)
  e só envia depois da confirmação.
- A lista e os contadores se atualizam sozinhos (SSE). Ao selecionar uma questão aparecem o resumo, os
  defeitos e os itens **antes/depois**. Cada item é dividido em **mudanças** (palavra por palavra, com
  DiffPlex), destacadas com o trecho removido riscado e o incluído sublinhado. Para cada mudança:
  **Aceitar**, **Recusar** ou **Recusar com observação** (1 a 500 caracteres); depois **Confirmar** o
  item. Não há "aceitar/recusar tudo". Só as mudanças aceitas são aplicadas, numa gravação só; o item
  fica aceito, recusado ou **parcialmente aceito**.
- Caracteres parecidos ganham etiqueta (ex.: "aspas curvas → aspas retas") e o item que só muda
  tipografia mostra "Só pontuação/tipografia".
- **Observações**: ficam guardadas na questão (ou no texto de apoio, valendo para todas as questões que o
  usam), vão para a IA nas próximas revisões (`ReviewNotes` no input) e escondem a sugestão repetida
  exatamente igual (mesmo campo, trecho e contexto de ~3 palavras de cada lado). O item mostra
  "N sugestões repetidas escondidas". Não podem ser editadas nem apagadas.
- Item **desatualizado** (a questão mudou desde a revisão) só pode ser recusado.
- Texto de apoio usado por várias questões mostra o aviso "usado por K questões": aceitar muda o texto
  para todas.
- **Revisar esta questão** pede uma nova revisão quando não há outra em andamento; **Histórico** lista
  as revisões anteriores, que abrem só para leitura, e as observações registradas.

**Backoffice → IA → Uso de IA** mostra consultas e tokens por período (datas de Brasília, até 366 dias),
com filtros de tipo, modelo e edital, totais e tabelas por dia e por modelo. Falhas aparecem à parte.

### Endpoints (todos com `Admin` ou `Backoffice`)

| Método | Rota | Uso |
|---|---|---|
| POST | `/api/questions/reviews` | Revisa um edital (`{ publicNoticeId, dryRun }`) |
| GET | `/api/questions/reviews?publicNoticeId=` | Andamento do edital |
| GET | `/api/questions/reviews/events?publicNoticeId=` | SSE: `review-updated` e `ping` a cada 25 s |
| POST | `/api/questions/{questionId}/reviews` | Revisa uma questão |
| GET | `/api/questions/{questionId}/reviews` | Histórico da questão |
| GET | `/api/questions/reviews/{reviewId}` | Detalhe com os itens |
| POST | `/api/questions/reviews/{reviewId}/decisions` | Confirma um item (`{ field, changes: [{ changeId, decision, note? }] }`) |
| GET | `/api/questions/{questionId}/review-notes` | Observações da questão e dos seus textos de apoio |
| GET | `/api/ai/consultations/usage?from=&to=&type=&model=&reference=` | Uso de tokens |

Contratos completos: [`contracts/http-api.md`](../../../specs/015-correcao-de-questoes-por-ia/contracts/http-api.md)
e [`contracts/realtime-sse.md`](../../../specs/015-correcao-de-questoes-por-ia/contracts/realtime-sse.md).

O SSE não tem replay: a cada (re)conexão o Backoffice recarrega o andamento por HTTP. O proxy do
Backoffice (`Backoffice/src/server.ts`) repassa `text/event-stream` em streaming e cancela a chamada à
API quando o navegador fecha a conexão. O notificador é em memória: com mais de uma instância da API,
cada uma avisa só os seus clientes (o andamento por HTTP continua correto).

## Configuração

| Chave | Padrão | Uso |
|---|---|---|
| `Ai:Consultations:MaxConcurrency` | `20` | Consultas à IA processadas ao mesmo tempo (prefetch da fila) |
| `Questions:Reviews:PendingTimeoutMinutes` | `30` | Revisão pendente além desse prazo falha com `timeout` (checado a cada minuto) |
| `ConnectionStrings:PostgresConnection` | — | Tabelas dos dois módulos |
| `ConnectionStrings:MessagingConnection` | — | RabbitMQ (URI AMQP) |
| `AwsS3:*` | — | Bucket do registro das consultas (o mesmo das imagens) |
| `AI:*` | — | Provedor e modelo (já existente) |

O prompt usado é o `review-question` da coleção `ai_prompts` (MongoDB). Sem ele, a revisão falha com
`prompt_not_found`.

**Passo manual na implantação**: substituir o texto do `review-question` (pelo cadastro de prompts)
pelo de [`prompt-review-question.md`](prompt-review-question.md), que explica o campo `ReviewNotes` da
entrada: são sugestões já recusadas, com o trecho removido, o incluído, o contexto e o motivo; a IA
**não** deve sugeri-las de novo. Mesmo sem esse ajuste, a repetição exata é escondida da tela, mas a IA
continua gastando tokens com ela.

Segredos vêm de user-secrets ou variáveis de ambiente, nunca do repositório.

### Filas

| Fila | Consumidor |
|---|---|
| `[IntegrationEvent] AiConsultationRequested through the AiConsultationWorker` | Módulo AI: chama a IA |
| `[IntegrationEvent] AiConsultationCompleted through the QuestionReviewCompletionWorker` | Módulo Questions: compara e atualiza a revisão |

Cada uma tem a sua fila de erro `[Error] {fila}`, com o erro no header `x-exception`.

## Falhas parciais

- **Broker fora do ar no pedido**: só a questão afetada fica `Failed` com `publish_failed`; as outras
  seguem. A API sobe sem o broker e os workers tentam assinar de novo a cada 30 s.
- **Mensagem repetida**: o módulo AI usa o id da consulta como chave; uma consulta já concluída só
  republica o aviso, e uma em andamento é retomada (`Attempts` + 1). No Questions, só revisão `Pending`
  muda: avisos repetidos ou atrasados (depois do timeout) são ignorados.
- **Bucket fora do ar**: no módulo AI a consulta fica `Processing` e a mensagem vai para a fila de erro;
  no Questions a revisão continua `Pending` e a mensagem também vai para a fila de erro. Depois de
  normalizar, **mova as mensagens da fila `[Error] ...` de volta para a fila original** (pelo painel do
  RabbitMQ, por exemplo com o plugin *shovel*): o processamento é idempotente. Se o prazo
  (`PendingTimeoutMinutes`) passar antes, a revisão falha com `timeout` e basta pedir de novo.
- **Detalhe sem registro**: se o bucket não puder ser lido, a tela mostra
  "Não foi possível carregar o resultado da revisão" (`question_review.record_unavailable`, 502).
- **Aceite**: a questão é alterada primeiro, com escrita condicional (só se o campo ainda for o
  original); depois a decisão é gravada. Se outra pessoa decidiu o mesmo item, a resposta é
  `item_already_decided`; se a questão mudou, `item_outdated`. A decisão de cada mudança e as
  observações são gravadas na mesma transação da decisão do item. Lista de mudanças incompleta, com id
  desconhecido ou repetido → `changes_mismatch` (400). Área e subáreas que faltam no cadastro são
  cadastradas no aceite; só nome vazio ou com mais de 120 caracteres é `invalid_classification`.

## Migrations

Duas migrations, geradas pelo `dotnet ef` e **aplicadas à mão** (nenhuma é aplicada na subida da API):

1. [`AiDbContext.sql`](AiDbContext.sql): cria o schema `Ai`, a tabela `Ai.Consultations` e o histórico
   de migrations do módulo em `Ai.__EFMigrationsHistory`.
2. [`QuestionsDbContext.sql`](QuestionsDbContext.sql): cria `Questions.QuestionAiConsultations` (com o
   índice único parcial que impede duas revisões abertas da mesma questão),
   `Questions.QuestionAiConsultationDecisions` (coluna `Decision` com 20 caracteres, para
   `PartiallyAccepted`), `Questions.QuestionAiConsultationChangeDecisions` e
   `Questions.QuestionReviewNotes`. Não altera tabelas anteriores à #15.

Os dois scripts são idempotentes e independentes; rode-os nessa ordem antes de subir a versão. A
concorrência otimista usa a coluna de sistema `xmin`, que não é criada pelo script.

Para gerar de novo:

```bash
cd Backend/src
dotnet ef migrations script --idempotent -c AiDbContext \
  -p Modules/AI/Estudaki.Modules.Ai.Infrastructure -s Web/Estudaki.Api \
  -o ../docs/015-correcao-de-questoes-por-ia/AiDbContext.sql
dotnet ef migrations script 20260718005508_InitialAreas 20261220005153_AddQuestionReviewChangesAndNotes --idempotent \
  -c QuestionsDbContext -p Modules/Questions/Estudaki.Modules.Questions.Infrastructure -s Web/Estudaki.Api \
  -o ../docs/015-correcao-de-questoes-por-ia/QuestionsDbContext.sql
```
