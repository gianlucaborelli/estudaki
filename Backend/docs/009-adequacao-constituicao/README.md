# 009 — Adequação às regras da constituição

**Issue**: #9 · **Branch**: `feat/9-adequacao-constituicao`

## Resumo

- **Composição pelo Crosscutting**: o `Estudaki.Api` referencia só o
  `Estudaki.Infrastructure.Crosscutting`. É ele que referencia e registra observabilidade,
  mensageria, workers e módulos (`builder.AddCrosscutting()` / `app.UseCrosscutting()`).
- **Observabilidade (princípio VII)**: o `Estudaki.Infrastructure.Observability` está ligado à
  API, com logs, métricas e traces via OpenTelemetry. O contexto de trace segue nos headers do
  RabbitMQ: o processamento no worker aparece no mesmo trace da requisição que publicou o evento.
- **Uploads (princípio VI)**: o tipo é validado pelo conteúdo real do arquivo (assinatura) e pelo
  tamanho. SVG não é mais aceito. Arquivo não suportado responde **400**.
- **Resiliência (princípio III)**: as chamadas externas têm timeout e política de novas
  tentativas explícitos, sem Polly (ver tabela abaixo).
- **Testes (princípio IV)**: testes das regras de domínio, dos command handlers que alteram
  estado, da validação de uploads, da propagação de trace e da composição da aplicação.

## Como usar

### Uploads (Backoffice)

| Endpoint | Aceita | Limite |
| --- | --- | --- |
| `POST /api/exams/{id}/contents/images` | PNG, JPEG, WebP | 5 MB |
| `POST /api/exams/{id}/exams/{examId}/contents/exam-files` | PDF (prova e gabarito) | 25 MB cada; 60 MB por requisição |

O arquivo é salvo com o tipo detectado pelo conteúdo, não com o `Content-Type` enviado. Fora
dessas regras, a API responde 400 e o Backoffice mostra uma mensagem em português com os
formatos aceitos.

### Resiliência das chamadas externas

| Serviço | Timeout | Novas tentativas |
| --- | --- | --- |
| IA (SDK da OpenAI) | `AI:TimeoutInSeconds` (100 s) | `AI:MaxRetries` (3), backoff exponencial em 408, 429, 5xx e rede |
| Storage (SDK da AWS, S3) | 10 min (uploads de PDF) | modo `Standard`, até 3, backoff com jitter |
| IndexNow (HttpClient) | 30 s | 2, após 10 s e 1 min (worker, ver feature 031) |
| E-mail | — | não há envio de e-mail no backend hoje |

Não usamos Polly: os SDKs da OpenAI e da AWS já trazem novas tentativas com backoff, que agora
estão configuradas de forma explícita. Isso evita um pacote novo (princípio VIII).

### Observabilidade

Sem nada configurado, a API sobe normalmente e os logs vão para o console. Para enviar os dados
ao Grafana Cloud, defina as variáveis abaixo. Os traces incluem requisições HTTP, chamadas
HttpClient, EF Core, Npgsql e o processamento das mensagens do RabbitMQ
(`Estudaki.Infrastructure.Messaging`).

## Variáveis de ambiente

| Variável | Obrigatória | Descrição |
| --- | --- | --- |
| `OTEL_EXPORTER_OTLP_ENDPOINT` | Para exportar | Endpoint OTLP do Grafana Cloud (ex.: `https://otlp-gateway-prod-sa-east-1.grafana.net/otlp`) |
| `OTEL_EXPORTER_OTLP_HEADERS` | Para exportar | Autenticação, ex.: `Authorization=Basic <base64 de instanceId:token>` |
| `OTEL_EXPORTER_OTLP_PROTOCOL` | Não | `http/protobuf` (padrão do `appsettings.json`) |
| `AI__MaxRetries` | Não | Novas tentativas da IA; padrão 3 |

Não há migration nem script SQL nesta feature.
