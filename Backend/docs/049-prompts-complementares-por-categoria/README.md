# 049 — Prompts complementares por categoria de prova

**Issue**: #49 · **Branch**: `feat/49-prompts-complementares-por-categoria` · Especificação em
[`specs/049-prompts-complementares-por-categoria`](../../../specs/049-prompts-complementares-por-categoria/spec.md).

## Resumo

Cada categoria de prova (Exame da Ordem, Concurso público, ENEM…) pode ter instruções próprias na
revisão por IA, sem mexer no prompt padrão. Por exemplo: a lista de áreas e subáreas da OAB.

- Um **complemento** é um prompt ligado a um prompt padrão e a uma categoria. Tem título, pode estar ativo
  ou inativo e tem o mesmo histórico de versões da [#42](../042-gestao-de-prompts-de-ia/README.md).
- A consulta envia, nesta ordem: o texto do prompt padrão, uma regra fixa de precedência e os complementos
  **ativos** da categoria, na ordem definida na tela. Pela regra, os complementos prevalecem na escolha de
  área e subáreas; as demais regras do prompt padrão continuam valendo. O texto da regra está em
  `AiConsultationPrompts` (`Estudaki.Commons.Core`) e aparece em "Ver texto final".
- Sem complemento ativo, o texto enviado é igual ao do prompt padrão, sem nada a mais.
- A categoria é a do edital da questão. Se o edital não tiver uma categoria conhecida, vai só o padrão.

## Antes do merge: script no Postgres

O merge na `main` publica a aplicação, e a versão nova grava na tabela `Ai.ConsultationComplements`.
**Rode [`AiDbContext.sql`](AiDbContext.sql) no Postgres antes do merge**; sem a tabela, as consultas de
IA falham. O script pode ser repetido, só cria objetos e não altera as linhas existentes, então a versão
atual continua funcionando depois dele.

No Mongo não há passo manual: os complementos ficam em `ai_prompts` e a ordem de cada categoria em
`ai_prompt_complement_orders`, criada na primeira ordenação.

Para gerar o script de novo, em `Backend/src`:

```bash
dotnet ef migrations script --idempotent --context AiDbContext \
  --project Modules/AI/Estudaki.Modules.Ai.Infrastructure --startup-project Web/Estudaki.Api \
  -o ../docs/049-prompts-complementares-por-categoria/AiDbContext.sql
```

## Como usar

**Backoffice → IA → Prompts → `review-question`**, seção **Complementos**, com um bloco
para cada categoria que já tem complementos:

- **Adicionar complemento**: escolha o tipo de prova no menu e preencha título (até 100 caracteres, sem repetir na categoria), texto (até
  50.000) e "Ativar ao salvar".
- **Ativar** / **Desativar**: vale na próxima consulta e não cria versão.
- **Mover para cima** / **Mover para baixo**: muda a ordem em que os textos são enviados; grava na hora.
- **Ver texto final**: o texto exato que uma revisão da categoria enviaria agora.

Na tela do complemento: **Editar** (título e texto; um complemento inativo continua inativo), histórico,
**Voltar para esta versão** e **Apagar**, que só aparece enquanto nenhuma consulta o usou.

No modal **Revisar com IA**, cada revisão mostra os prompts usados e a versão de cada um, como estavam na
hora da consulta.

### Endpoints (todos com `Admin` ou `Backoffice`)

| Método | Rota | Uso |
|---|---|---|
| GET | `/api/ai/prompt-complements?prompt=` | Categorias e complementos, na ordem |
| POST | `/api/ai/prompt-complements` | Cria |
| PUT | `/api/ai/prompt-complements/{name}` | Salva título e texto |
| PUT | `/api/ai/prompt-complements/{name}/active` | Ativa ou desativa |
| DELETE | `/api/ai/prompt-complements/{name}?expectedRevision=` | Apaga um complemento nunca usado |
| PUT | `/api/ai/prompt-complements/order` | Muda a ordem |
| GET | `/api/ai/prompt-complements/preview?prompt=&category=` | Texto final |

Detalhe, histórico e volta de versão usam os endpoints `/api/ai/prompts/{name}` da #42. Contratos
completos: [`contracts/http-api.md`](../../../specs/049-prompts-complementares-por-categoria/contracts/http-api.md).

## Comportamentos a conhecer

- **Uso registrado antes da IA**: a consulta grava os complementos usados (nome, título e versão) antes de
  chamar o provedor. Uma consulta em andamento ou com falha também conta como uso.
- **Apagar não é transacional**: os usos ficam no Postgres e o complemento no Mongo. Uma consulta que
  leia o complemento no instante da exclusão ainda o usa; perde-se só o histórico dele. O texto enviado
  continua no registro da consulta, no bucket (`Instructions`).
- **Prompt padrão inativo ou não cadastrado**: as revisões falham com `prompt_not_found`, mesmo com
  complementos ativos.
- **Títulos repetidos**: duas pessoas que criem o mesmo título no mesmo instante podem repeti-lo. Não
  atrapalha o envio; basta renomear um.
- **Logs**: nome do prompt, categoria, hashes e resultado; nunca texto, título ou autoria.

## Voltar a aplicação para a versão anterior

Não há passos. A imagem da #42 ignora os campos novos: as revisões usam só o prompt padrão e os
complementos aparecem na lista como "Não usado pelo sistema", só para leitura.
