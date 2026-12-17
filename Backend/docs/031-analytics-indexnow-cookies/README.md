# 031 — Analytics, publicação no IndexNow e aviso de cookies

**Issue**: #31 · **Branch**: `feat/31-analytics-indexnow-cookies`

## Resumo

- **Analytics próprio**: mede visitantes, sessões, visualizações e tentativas por questão, sem
  serviços de terceiros. Os dados ficam no Postgres (schema `Analytics`) e aparecem no painel
  **Analytics** do Backoffice.
- **Publicação de edital com IndexNow**: publicar um edital publica todas as suas questões na
  hora; em seguida o IndexNow é avisado em segundo plano, via RabbitMQ, com status por questão.
- **Aviso de cookies (LGPD)**: banner no Frontend com as categorias Essenciais e Estatísticas.
  Sem aceite, o analytics conta eventos de forma anônima, sem cookies.

## Como usar

### Analytics

- **Frontend**: nada a fazer. Cada questão exibida gera uma visualização (`Direct` na página da
  questão, `Search` na listagem da busca) e a primeira resposta marcada gera uma tentativa.
- **Consentimento**:
  - Quem aceita cookies de estatística recebe `visitor_id` (1 ano) e `session_id` (30 minutos,
    renovado a cada evento).
  - Quem recusa, ou ainda não escolheu, tem os eventos gravados sem sessão: entram nas
    contagens por questão, mas não nas métricas de visitas nem na taxa de interação.
  - O link **Preferências de cookies**, no rodapé, reabre as opções.
- **Backoffice → Analytics**: escolha o período (7, 30 ou 90 dias, todo o período ou
  personalizado). Os dias são contados no horário de Brasília.
  - **Visitas**: visitantes únicos, novos e recorrentes, sessões por visitante e
    visualizações por sessão.
  - **Questões**: visualizações da página da questão, impressões na busca, tentativas, taxa
    de interação e os rankings de questões mais vistas e mais respondidas (com o percentual
    de acerto).
- **Regras**:
  - Recorrente é o visitante do período que já tinha vindo antes dele ou teve mais de uma
    sessão nele.
  - Só a primeira resposta de cada questão em uma sessão é contada.
  - Limites por IP: 10 criações de sessão e 120 eventos por minuto.

| Endpoint | Uso |
| --- | --- |
| `POST /api/analytics/session` | Cria ou renova a sessão (só com consentimento). |
| `POST /api/analytics/questions/{id}/views` | Corpo `{ "context": "Direct" \| "Search" }`. |
| `POST /api/analytics/questions/{id}/attempts` | Corpo `{ "optionSelected": "A" }`. |
| `GET /api/backoffice/analytics/visits?from=AAAA-MM-DD&to=AAAA-MM-DD` | Painel de visitas. |
| `GET /api/backoffice/analytics/questions?from=...&to=...` | Painel de questões. |

### Publicação de edital e IndexNow

1. **Publicar**: no Backoffice, abra o edital e clique em **Publicar edital**
   (`POST /api/exams/{id}/publication`). O edital e todas as suas questões são publicados na
   hora e cada questão fica com o aviso ao IndexNow **pendente**.
2. **Aviso**: o worker `QuestionsPublicationWorker` envia as URLs em lotes de até 1.000.
   - HTTP 200 ou 202: o aviso fica como enviado.
   - Rede, timeout, 429 ou 5xx: até 2 novas tentativas (após 10 s e 1 min); depois, falha.
   - 400, 403, 422 ou falta de configuração: falha, sem novas tentativas.
3. **Acompanhar**: a lista de **Provas** mostra "N questões · M sem aviso ao IndexNow" para os
   editais publicados.
4. **Reenviar**: na toolbar da questão, o botão **Republicar**
   (`POST /api/exams/{id}/questions/{questionId}/indexnow`) publica a questão, se preciso, e
   reenvia o aviso. Também serve para questões incluídas depois da publicação do edital.
   Publicar o edital de novo reenvia todas as questões.

**Comportamento em falha**:

- Se o RabbitMQ estiver fora do ar na publicação, as questões continuam publicadas com aviso
  pendente e a resposta traz `indexNowQueued: false`; use o botão **Republicar** depois.
- A API sobe mesmo sem o RabbitMQ; o worker tenta assinar a fila de novo a cada 30 segundos.
- Mensagens que falham no processamento vão para a fila `[Error] <fila>`.
- A confirmação do IndexNow não garante a indexação pelos buscadores.

## Variáveis de ambiente

No ASP.NET, `:` vira `__` em variáveis de ambiente. Em desenvolvimento, use `dotnet user-secrets`
no projeto `Estudaki.Api`.

| Variável | Obrigatória | Exemplo | Uso |
| --- | --- | --- | --- |
| `ConnectionStrings__PostgresConnection` | Sim | `Host=db;Port=5432;Database=estudaki;Username=app;Password=***` | Postgres do Analytics (e dos demais módulos EF). |
| `ConnectionStrings__MessagingConnection` | Sim | `amqps://usuario:***@host/vhost` | RabbitMQ. Precisa ser URI AMQP (`amqp://` ou `amqps://`); o formato do EasyNetQ não é mais aceito e a API não sobe sem um valor válido. |
| `IndexNow__ApiKey` | Sim, para avisar o IndexNow | `4942dc4b2a334338915b214510bd4413` | Chave do IndexNow. O arquivo `Frontend/static/<chave>.txt`, com a chave como conteúdo, precisa estar publicado na raiz do site. |
| `IndexNow__Host` | Sim, para avisar o IndexNow | `estudaki.com.br` | Domínio público, sem `https://`. Sem ele (ou sem a chave), os avisos ficam como falha. |
| `API_URL` (Frontend, embutida no build) | Sim | `http://127.0.0.1:8080` | Endereço da API usado pelo proxy de analytics do SvelteKit. |
| `ADDRESS_HEADER`, `XFF_DEPTH` (Frontend) | Já definidas no `entrypoint.sh` | `x-forwarded-for`, `1` | Resolvem o IP do visitante, repassado à API para os limites por IP. |

O banner de cookies não exige configuração: a escolha fica no cookie `cc_cookie` (182 dias).

## Banco de dados

Aplique manualmente o script [`AnalyticsDbContext.sql`](./AnalyticsDbContext.sql) no Postgres
de cada ambiente. Ele foi gerado com `dotnet ef migrations script --idempotent` e só executa as
migrations que ainda não constam em `__EFMigrationsHistory`:

1. `20261130022341_InitAnalytics`: cria o schema `Analytics` e as tabelas.
2. `20261130032218_AddQuestionViewContext`: adiciona o contexto da visualização.
3. `20261217195412_AnonymousEventsAndIndexes`: torna `SessionId` opcional (eventos anônimos)
   e cria índices por data.

Nenhum passo do script é destrutivo. **Atenção**: desfazer a migration 3 (`Down`) falha se já
existirem eventos anônimos (`SessionId` nulo).

O MongoDB não exige migração. Os campos `IndexNowStatus`, `IndexNowUpdatedAt` e
`IndexNowHttpStatus` são gravados nas questões quando o edital é publicado ou a questão é
reenviada. Questões publicadas antes desta feature aparecem como "sem aviso" até o edital ser
publicado de novo.
