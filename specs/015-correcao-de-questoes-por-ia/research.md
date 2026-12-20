# Research: Correção de questões por IA (#15)

Decisões técnicas da fase 0. As regras fixas da issue #15 (fila nos dois sentidos, worker na
API, contrato no Core, S3, tabelas no PostgreSQL, rotas e `Ai:Consultations:MaxConcurrency`)
não são reabertas aqui; este documento resolve o que a spec deixou para o plano e o que o
código atual exige.

---

## R1. Tecnologia de tempo real do modal (FR-032, FR-033)

**Decision**: **Server-Sent Events (SSE)** nativos. A API expõe
`GET /api/questions/reviews/events?publicNoticeId=` com `TypedResults.ServerSentEvents`
(ASP.NET Core 10). O Backoffice usa o `EventSource` do navegador
(`withCredentials: true`). O proxy `/api` do `server.ts` passa a repassar o corpo da resposta
em streaming quando ela for `text/event-stream`, em vez de bufferizar com `arrayBuffer()`.

**Rationale**:
- O fluxo é só servidor → navegador (avisos de conclusão). A volta (pedir revisão, decidir)
  já é HTTP comum. SSE cobre exatamente esse caso.
- Não exige biblioteca nova em nenhum lado: SSE é nativo no ASP.NET Core 10 e no navegador.
  SignalR exigiria o pacote npm `@microsoft/signalr` (aprovação pelo princípio VIII) e uma
  provável emenda MINOR da constituição (nova tecnologia na stack).
- O proxy atual usa `fetch`. Repassar um stream de resposta é uma mudança pequena. Repassar
  WebSocket exigiria tratar o evento `upgrade` do servidor HTTP do Node e fazer o pipe dos
  sockets à mão, o que não existe hoje.
- A autenticação é por cookie (`authInterceptor` usa `withCredentials`), e o `EventSource`
  na mesma origem envia o cookie. O endpoint usa o mesmo `[Authorize(Roles = "Admin,Backoffice")]`
  (FR-033).
- `EventSource` reconecta sozinho. No evento `open` (inclusive na reconexão), o modal
  recarrega o andamento por HTTP, o que cumpre FR-033 sem precisar de replay de eventos.

**Alternatives considered**:
- **WebSocket cru (`UseWebSockets`)**: nativo, mas bidirecional sem necessidade e exige o
  tratamento de `upgrade` no proxy Express.
- **SignalR**: conveniente (grupos, reconexão), mas traz dependência npm nova e emenda
  da constituição para um fluxo de mão única.
- **Polling a cada N segundos**: o mais simples, mas gera carga constante com o modal aberto
  e piora a latência de SC-008 (até 5 s) sem ganho real.

**Confirmado em 2026-12-19**: a pessoa responsável aceitou testar SSE no lugar da proposta
inicial de WebSocket.

## R2. Encaminhar a conclusão do worker para os modais conectados

**Decision**: um **notificador em memória** no módulo Questions.
`IQuestionReviewNotifier` (interface na `Questions.Application`) tem a implementação
`InMemoryQuestionReviewNotifier` (singleton, `Questions.Infrastructure`), baseada em
`System.Threading.Channels`: um canal por assinante, filtrado por `PublicNoticeId`.
O handler do command `CompleteQuestionReviewCommand` (disparado pelo consumidor de
`AiConsultationCompleted`) chama `NotifyAsync` **depois** de gravar a marca. O endpoint SSE
assina o notificador pelo edital e escreve cada aviso no stream.

**Rationale**: existe uma única instância da API por container (constituição, "Implantação"),
então não é preciso barramento entre réplicas. O aviso é só um gatilho: o conteúdo carrega a
situação e os contadores, mas a fonte de verdade é o Postgres (FR-033). Perder um aviso
(ex.: com o modal fechado) não perde dados.

**Alternatives considered**: publicar outro evento no RabbitMQ para cada modal (fila por
conexão: desnecessário com uma instância); backplane Redis (dependência nova).

**Limite registrado**: se um dia houver mais de uma réplica da API, o notificador precisa de
um backplane. A interface isola essa troca.

## R3. Marcador de imagem e devolução das imagens ao aplicar (FR-007a, FR-015)

Os campos são HTML do Quill (`Question.Statement`, `Choice.Explanation`,
`QuestionSupport.Content`). As imagens são tags `<img ...>` dentro desse HTML.

**Decision**:
- Ao montar a entrada, cada tag `<img ...>` é trocada pelo marcador literal `[imagem]`
  (regex sobre a tag, sem biblioteca de HTML). O `Type` do conteúdo é `Image` quando o campo
  é só uma imagem, e `Text` nos demais casos.
- Na comparação, um campo do `Question` corrigido só vira item se tiver **o mesmo número de
  marcadores, na mesma ordem relativa**, que a entrada. Caso contrário, a alteração é tratada
  como mudança de estrutura/imagem e é descartada (FR-015).
- Ao aplicar um item aceito, o *i*-ésimo `[imagem]` do texto corrigido é trocado pela
  *i*-ésima tag `<img>` do valor **atual** do campo. A conferência de desatualização (R4)
  garante que o valor atual, com as imagens trocadas por marcadores, é idêntico ao enviado.
- O resto do HTML (tags de formatação) vai como está. O prompt já proíbe alterar o HTML. Se a
  IA mexer nas tags, a mudança aparece no antes/depois e a pessoa decide.

**Rationale**: não manda conteúdo nem URL de imagem à IA, não precisa guardar um snapshot
extra do HTML original e não adiciona dependência de parser.

**Alternatives considered**: AngleSharp/HtmlAgilityPack (dependência nova sem necessidade:
o HTML do Quill tem `<img>` simples); um snapshot do HTML original no S3 pelo Questions
(duplica o registro e complica a fonte de verdade).

## R4. Conferência de "item desatualizado" (FR-017, SC-003)

**Decision**: o valor original de cada campo é o que está na **entrada** do registro no S3
(já com marcadores). Antes de aplicar, o Questions recalcula a forma enviada do valor atual
(mesma função de R3) e compara com o original, por igualdade exata de string após
normalização de espaços nas pontas. Se forem diferentes, o item é marcado como desatualizado e
a decisão `Accepted` é recusada (`question_review.item_outdated`). `Rejected` é sempre aceita.
`MainArea` é comparado como string, e `SubAreas` como conjunto ordenado.

**Concorrência (edge case "duas pessoas")**: a aplicação regrava o documento da questão ou do
texto de apoio no MongoDB com um filtro condicional (`ReplaceOne` com o `Id` e o valor
original do campo). Se nada for alterado, outra pessoa aplicou antes, e o resultado é
"desatualizado". A linha de decisão no Postgres tem PK `(ConsultationId, Field)`: uma segunda
decisão do mesmo item viola a chave e vira `question_review.item_already_decided`.

**Ordem em falha parcial** (princípio III): grava primeiro o campo no MongoDB (condicional) e
depois a decisão no Postgres. Se a escrita no Postgres falhar depois da aplicação, o próximo
acesso mostra o item como desatualizado (valor atual = valor sugerido), e a pessoa pode
recusá-lo para encerrar a revisão. Isso fica documentado no README da feature.

## R5. Classificação válida (FR-018)

O módulo não tem hierarquia entre área e subárea (`Area { Name, Type }`, com
`Type ∈ {Area, SubArea}`).

**Decision** (revista em 2026-12-19): a questão grava área e subáreas por **nome**, em texto
livre (o editor do Backoffice não usa o cadastro e `UpdateQuestionCommandHandler` não o
consulta), e a IA não recebe o cadastro. Exigir que o nome já exista recusava quase todo
aceite. Por isso, no aceite, o nome que ainda não estiver no cadastro é **cadastrado** com o
tipo certo (`Area` para a área principal, `SubArea` para as subáreas) antes de gravar a
questão. Só é inválido (`question_review.invalid_classification`, item continua pendente)
o nome vazio ou com mais de `Area.NameMaxLength` (120) caracteres.

**Rationale**: segue a edição normal (FR-018) e mantém o cadastro em dia com o que as
questões usam. Inventar hierarquia está fora de escopo (YAGNI). Sem índice único em
`(Name, Type)`, dois aceites simultâneos do mesmo nome novo podem gerar duplicata no
cadastro; é aceitável e não afeta a questão.

## R6. Resultado da IA com tokens e resposta bruta

**Decision**: nova sobrecarga em `IAIService`:
`Task<AIAgentResult<TResponse>> RunAgentWithUsageAsync<TResponse>(...)`, que devolve
`Result`, `RawText`, `ModelId`, `InputTokens` e `OutputTokens`, a partir de
`ChatResponse<T>.Text`, `.ModelId` e `.Usage`. O `RunAgentAsync` atual passa a delegar para ela.
A desserialização inválida lança `AIResponseFormatException` (falha definitiva "resposta
inválida"), separada das falhas do provedor.

**Resiliência** (princípio III): mantém o timeout (`AI:TimeoutInSeconds`) e a retentativa do
SDK OpenAI (`AI:MaxRetries`) já configurados no `IChatClient`, documentados como a política
explícita. Não entra Polly novo. A concorrência é limitada por `SemaphoreSlim` no worker
(`Ai:Consultations:MaxConcurrency`, padrão 20) somado a `prefetchCount` igual ao mesmo valor
no `SubscribeAsync`, para o broker não entregar mais do que o worker processa.

## R7. Idempotência do worker de IA (FR-007, SC-004)

**Decision**: `RunAiConsultationCommand` (handler no módulo AI):
1. `INSERT` da `AiConsultation` em `Processing` com o `Id` recebido. Se a PK já existir,
   lê a linha:
   - `Completed` → só republica `AiConsultationCompleted`;
   - `Failed` → não faz nada;
   - `Processing` → retoma (nova tentativa, `Attempts + 1`).
2. Busca o prompt (`review-question`) e calcula o SHA-256 do texto.
3. Chama o provedor, grava o registro no S3 (chave de `AiConsultationStorage`) e só então
   atualiza a linha para `Completed` com os tokens.
4. Publica `AiConsultationCompleted`.

**Falha parcial**: se o S3 falhar, a consulta fica `Processing`, e a exceção faz o
`IMessageBus` mover a mensagem para `[Error] fila`. Reprocessar a mensagem retoma a consulta.
Se a publicação do aviso falhar depois do `Completed`, a reentrega (ou o reenvio manual da fila
de erro) só republica, sem cobrar de novo. O prazo de 30 min (R8) cobre o caso de a mensagem
nunca ser reprocessada.

**Retomar `Processing` pode cobrar duas vezes** quando a primeira chamada chegou a ser paga mas
não foi gravada. É o custo aceito: o caso só acontece em queda entre a resposta do provedor e
a gravação.

## R8. Prazo de 30 minutos das revisões pendentes (FR-011a)

**Decision**: `QuestionReviewTimeoutWorker` (`BackgroundService` no
`Questions.WorkerService`, que não consome fila) roda a cada minuto e despacha
`ExpirePendingQuestionReviewsCommand`, que faz um `UPDATE` em lote:
`Status = Failed, Error = 'timeout'` onde `Status = Pending AND RequestedAt < now - prazo`.
Cada revisão expirada gera um aviso no notificador (R2). O prazo vem de
`Questions:Reviews:PendingTimeoutMinutes` (padrão 30). O consumidor de
`AiConsultationCompleted` só atualiza marcas em `Pending`, por isso um aviso tardio é ignorado.

**Alternatives considered**: expirar "preguiçosamente" na leitura (o andamento ficaria
errado até alguém abrir); job agendado externo (infra nova).

## R9. Gasto por dia no fuso de Brasília (FR-024)

**Decision**: a agregação é feita no Postgres com
`date_trunc('day', "RequestedAt" AT TIME ZONE 'UTC' AT TIME ZONE 'America/Sao_Paulo')` via
EF (`GroupBy` com tradução Npgsql ou `FromSql` parametrizado). O período `from`/`to` usa
datas locais inclusivas, como `AnalyticsCalendar.TryCreateRange` já faz no Analytics. A regra
será replicada no módulo AI (não pode referenciar o Analytics), com teste do limite do dia.

## R10. Erros com `code` e tradução no Backoffice (FR-027)

**Decision**: os endpoints novos usam `ApiProblem.Result` com os códigos listados em
`contracts/http-api.md`. O Backoffice não tem handler central de erros hoje: entra
`core/services/api-error.service.ts`, que lê `code` do Problem Details e devolve a mensagem
em português, com fallback genérico (princípio IX). Ele é usado pelos services de
`modules/ai` e pelo modal de revisão. Não há migração em massa dos outros services.

## R11. Projetos e limpeza do módulo AI

**Decision**:
- **Novo** `Estudaki.Modules.Ai.WorkerService` (worker do `AiConsultationRequested`),
  registrado pelo Crosscutting e adicionado ao `.slnx` via `dotnet sln add ... --solution-folder /Modules/AI/`.
- `AiDbContext` em `Estudaki.Modules.Ai.Infrastructure` (schema `Ai`), com o pacote
  `Npgsql.EntityFrameworkCore.PostgreSQL` (já usado no repositório: só ganha uma referência
  a mais, na mesma versão 10.0.3) e `Microsoft.EntityFrameworkCore.Design`.
- A pasta órfã `Modules/AI/Estudaki.Modules.Ai.Data` (fora do `.slnx` e sem referências),
  que duplica `AIRepository`, é removida.
- **Novo** projeto de testes `Estudaki.Modules.Ai.Tests` (`/Tests/`).
- A marca, as decisões, a comparação e o consumidor de conclusão ficam no módulo Questions
  (projetos existentes). O consumidor `QuestionReviewCompletionWorker` fica no
  `Questions.WorkerService`.

## R12. Fila e nomes de assinantes

**Decision**: `AiConsultationRequested` e `AiConsultationCompleted` são `IntegrationEvent`
em `Estudaki.Commons.Core/AI/Consultations`. Assinantes:
`AiConsultationWorker` (módulo AI) e `QuestionReviewCompletionWorker` (Questions), cada um
com fila durável própria (o padrão do `IMessageBus`). O trace é propagado pelo
`MessageTracing` já existente (princípio VII).
