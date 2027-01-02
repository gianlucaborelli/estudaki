# Design — Contrato de erros localizados na API e exibição no Frontend e Backoffice

**Status**: Dispensado (2027-01-02) — as mensagens da API aparecem nas áreas de erro que os formulários já têm; nenhum layout, componente ou estado novo

**Branch**: feat/3-contrato-de-erros

## Arquivos do Frontend alterados sem mudança visual

- `src/lib/server/api.ts` (novo)
- `src/lib/api/api-request-error.ts`
- `src/lib/contact/service/contact.service.ts`
- `src/lib/questions/service/question.service.ts`
- `src/lib/server/analytics-proxy.ts`
- `src/routes/contact/+page.server.ts`
- `src/routes/questions/[id]/+page.server.ts`
- `src/routes/sitemap.xml/+server.ts`

Se a implementação precisar mudar um componente `.svelte`, a dispensa deixa de valer e o `/speckit-design` roda de novo.
