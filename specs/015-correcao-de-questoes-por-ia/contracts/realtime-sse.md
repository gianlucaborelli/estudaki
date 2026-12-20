# Contrato de tempo real: avisos de revisão por SSE (#15)

Decisão em `research.md` (R1, R2).

## Endpoint

`GET /api/questions/reviews/events?publicNoticeId={id}`

- `[Authorize(Roles = "Admin,Backoffice")]` (FR-033): sem sessão, `401`, e o `EventSource`
  não conecta.
- Resposta `200`, `Content-Type: text/event-stream`, `Cache-Control: no-cache`, mantida
  aberta até o cliente fechar ou a API parar.
- `404 public_notice.not_found` para edital inexistente (antes de abrir o stream).

## Eventos

```text
event: review-updated
data: {"reviewId":"0193…","questionId":"…","status":"AwaitingDecision","error":null,
       "counts":{"pending":2,"failed":1,"awaitingDecision":11,"decided":12,"none":4}}

event: ping
data: {}
```

- `review-updated`: emitido depois de gravar a marca, quando a revisão vai para
  `AwaitingDecision`, `Decided` ou `Failed`. Isso inclui o timeout e a decisão do último item,
  para que duas pessoas com o modal aberto vejam a mesma situação.
- `ping`: a cada 25 s, para manter a conexão viva através do Traefik e do proxy.
- Sem `id:`/replay: depois de uma reconexão, o cliente recarrega o andamento pelo HTTP (FR-033).

## Comportamento do cliente (Backoffice)

1. Ao abrir o modal: `GET /api/questions/reviews?publicNoticeId=`, depois
   `new EventSource(url, { withCredentials: true })`.
2. Em `open` (também depois de uma reconexão automática): recarrega o andamento por HTTP.
3. Em `review-updated`: atualiza a situação da questão e os contadores. Se `questionId` for a
   questão aberta, recarrega `GET /api/questions/reviews/{reviewId}`.
4. Ao fechar o modal: `eventSource.close()`.
5. Só no navegador (`isPlatformBrowser`): nada de SSE no SSR.

## Proxy do Backoffice (`Backoffice/src/server.ts`)

Quando a resposta da API tiver `content-type: text/event-stream`:
- copia o status e os headers e faz `res.flushHeaders()`;
- repassa `response.body` em streaming (`Readable.fromWeb(...).pipe(res)`), sem `arrayBuffer()`;
- aborta o `fetch` (`AbortController`) quando `req` fecha.

As outras respostas continuam como hoje.
