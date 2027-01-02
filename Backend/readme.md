dotnet ef database update -c AnalyticsDbContext -p ..\..\Modules\Analytics\Estudaki.Modules.Analytics.Infrastructure\Estudaki.Modules.Analytics.Infrastructure.csproj -s .\Estudaki.Api.csproj

dotnet ef migrations add InitAnalytics -c AnalyticsDbContext -p ..\..\Modules\Analytics\Estudaki.Modules.Analytics.Infrastructure\Estudaki.Modules.Analytics.Infrastructure.csproj -s .\Estudaki.Api.csproj -o Migrations

## Composição, observabilidade, uploads e resiliência

O `Estudaki.Api` referencia só o `Estudaki.Infrastructure.Crosscutting`, que registra observabilidade,
mensageria, workers e módulos. Guia completo (limites de upload, políticas de timeout e novas tentativas,
variáveis do OpenTelemetry): [`docs/009-adequacao-constituicao`](docs/009-adequacao-constituicao/README.md).

## Contrato de erros

Toda falha sai em Problem Details, com `code` estável e texto localizado. Como criar um erro, incluir um
idioma e o que mudou nos status: [`docs/003-contrato-de-erros`](docs/003-contrato-de-erros/README.md).

## Analytics

Guia completo da feature (uso, variáveis de ambiente e script SQL):
[`docs/031-analytics-indexnow-cookies`](docs/031-analytics-indexnow-cookies/README.md).

- **Consentimento**: os cookies `visitor_id` e `session_id` só são criados para quem aceita cookies de
  estatística no Frontend. Sem eles, visualizações e tentativas são gravadas sem sessão (`SessionId` null):
  entram nas contagens por questão, mas não nas métricas de visitas nem na taxa de interação.
- **Sessão**: expira após 30 minutos sem eventos; cada visualização ou tentativa renova a sessão e o cookie.
- **Contexto**: visualizações na busca (`Search`) são impressões e aparecem separadas; o ranking de mais
  vistas, o total de visualizações e a taxa de interação usam só a página da questão (`Direct`).
- **Fuso**: períodos e agrupamentos por dia usam `America/Sao_Paulo`; o Backoffice envia datas locais.
- **Recorrente**: visitante do período que já tinha vindo antes dele ou teve mais de uma sessão nele.
- **Limites por IP**: `POST /api/analytics/session` 10/min; eventos 120/min.
- **Migrations**: aplicadas à mão, como abaixo. `AnonymousEventsAndIndexes` torna `SessionId` opcional;
  o `Down` dela falha se já houver eventos anônimos.

## Mensageria (RabbitMQ)

`ConnectionStrings:MessagingConnection` deve ser uma URI AMQP, por exemplo
`amqp://usuario:senha@rabbitmq:5672/vhost` (ou `amqps://` com TLS). O formato antigo do EasyNetQ
(`host=...;username=...`) não é mais aceito.

A API conecta ao RabbitMQ sob demanda: ela sobe mesmo com o broker fora do ar, e o worker tenta assinar
as filas de novo a cada 30 segundos. Cada assinante tem uma fila durável
`[Event] {Evento} through the {Assinante}`; mensagens cujo processamento falha vão para
`[Error] {fila}` com o erro no header `x-exception`.

## Publicação de questões com IndexNow

Ver também [`docs/031-analytics-indexnow-cookies`](docs/031-analytics-indexnow-cookies/README.md).

Configure `IndexNow:ApiKey` e `IndexNow:Host` (domínio público, sem `https://`) e disponibilize o arquivo
de verificação da chave na raiz do frontend público (`Frontend/static/{chave}.txt`).

Ao publicar um edital (`POST /api/exams/{id}/publication`), o edital e todas as suas questões são
publicados na hora e cada questão fica com o aviso ao IndexNow **pendente**. O aviso é enfileirado em
lotes de até 1.000 URLs (`QuestionsIndexNowRequested`) e enviado pelo `QuestionsPublicationWorker`:

- HTTP 200 ou 202: aviso **enviado** (`submitted`). A confirmação não garante a indexação.
- Rede, timeout, 429 ou 5xx: até 2 novas tentativas (após 10 s e 1 min); depois, **falhou** (`failed`).
- 400, 403, 422 ou falta de configuração: **falhou** sem novas tentativas.

O status fica na questão (`IndexNowStatus`, `IndexNowUpdatedAt`, `IndexNowHttpStatus`). Se a fila estiver
indisponível na publicação, a resposta traz `indexNowQueued: false` e as questões continuam publicadas
com aviso pendente.

No Backoffice, a lista de Provas mostra o total de questões e, para editais publicados, quantas estão sem
aviso confirmado. Na toolbar da questão, o botão **Republicar**
(`POST /api/exams/{id}/questions/{questionId}/indexnow`) publica a questão (útil para questões incluídas
depois da publicação do edital) e reenvia o aviso. Publicar o edital de novo reenvia todas as questões.

## Revisão de questões por IA

Guia completo (uso, endpoints, falhas parciais e scripts SQL):
[`docs/015-correcao-de-questoes-por-ia`](docs/015-correcao-de-questoes-por-ia/README.md).

- **Configurações**: `Ai:Consultations:MaxConcurrency` (padrão 20, consultas simultâneas à IA) e
  `Questions:Reviews:PendingTimeoutMinutes` (padrão 30, prazo até a revisão pendente falhar com `timeout`).
- **Filas**: `[IntegrationEvent] AiConsultationRequested through the AiConsultationWorker` (módulo AI) e
  `[IntegrationEvent] AiConsultationCompleted through the QuestionReviewCompletionWorker` (módulo Questions).
- **Migrations**: `AiDbContext` (schema `Ai`, histórico em `Ai.__EFMigrationsHistory`) e
  `AddQuestionAiConsultations` no `QuestionsDbContext`, aplicadas à mão pelos scripts do guia.

## Gestão de prompts de IA

Guia completo (uso, endpoints, histórico e volta da aplicação para a versão anterior):
[`docs/042-gestao-de-prompts-de-ia`](docs/042-gestao-de-prompts-de-ia/README.md).

- Os prompts em `ai_prompts` são alterados só pelo Backoffice (**IA → Prompts**), não mais direto no banco.

### Complementos por categoria de prova

Guia completo (uso, endpoints e script SQL):
[`docs/049-prompts-complementares-por-categoria`](docs/049-prompts-complementares-por-categoria/README.md).

- **Migration**: `AddConsultationComplements` no `AiDbContext` (tabela `Ai.ConsultationComplements`),
  aplicada à mão pelo script do guia **antes** de publicar a versão.
- **Evento**: `AiConsultationRequested` leva a `Category` do edital (opcional). Ausente ou desconhecida, a
  consulta usa só o prompt padrão.
- **Sem transação**: apagar um complemento confere os usos no Postgres e depois apaga no Mongo. Uma
  consulta que o leia nesse intervalo perde só o histórico dele; o texto enviado fica no registro do bucket.

## Unificação de questões repetidas

Guia completo (uso, cálculo da similaridade, endpoints e falhas parciais):
[`docs/048-unificar-questoes-repetidas`](docs/048-unificar-questoes-repetidas/README.md).

- **Sem transação**: os vínculos são gravados na questão mantida antes da exclusão das demais. Uma falha
  deixa cópias sobrando, nunca uma prova sem a questão, e repetir a operação conclui.
- **Uma instância**: as unificações são serializadas em memória; com mais de uma instância da API é
  preciso um bloqueio distribuído.
