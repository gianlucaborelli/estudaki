# Contrato de UI: Backoffice — IA → Prompts (#42)

Módulo `Backoffice/src/app/modules/ai/`. Componentes standalone com signals; acesso à API
só por `services/ai-prompt.service.ts`; erros por `ApiErrorService`. Textos em português.

## Menu

`shared/layouts/base.layout`: na seção **IA**, item **Prompts** abaixo de **Uso de IA**
(FR-001), apontando para `/ai/prompts`.

## Rotas (`app.routes.ts`, todas com `backofficeGuard`, lazy)

| Rota | Componente | Conteúdo |
|---|---|---|
| `/ai/prompts` | `AiPromptList` | tabela: nome, descrição, para que serve, versão (12 caracteres do hash), data, autoria, situação; aviso para `NotRegistered`/`Inactive` ("as consultas de IA que dependem dele falham até ele ser cadastrado") |
| `/ai/prompts/:name` | `AiPromptDetail` | texto da versão em uso formatado, alternância "Formatado / Texto puro"; botão "Editar" (oculto se `editable = false`); em `Inactive`, botão "Reativar" com confirmação; data e autoria de quando a versão entrou em uso; aba/painel **Histórico** |
| `/ai/prompts/:name/edit` | `AiPromptEditor` | editor + pré-visualização; `canDeactivate` com confirmação de descarte |

## Editor (`AiPromptEditor`)

- `<textarea>` de texto puro à esquerda, pré-visualização formatada à direita, atualizada
  a cada digitação (FR-006); campo de descrição; contador `n / 50.000`.
- Avisos em tempo real: vazio/só espaços e acima do limite (bloqueiam o botão Salvar);
  bloco de código sem fechamento (não bloqueia, FR-013).
- "Salvar" abre um diálogo com o diff linha a linha contra a versão em uso (incluídas `+`
  em verde, removidas `-` em vermelho) e o botão "Confirmar" (FR-007). Sem diferença de
  texto e sem mudança de descrição → aviso "O texto não mudou" e nada é enviado.
- Resposta `outcome`: `Created`/`Reused` → "Nova versão em uso"; `Reactivated` → "Prompt reativado";
  `DescriptionUpdated` → "Descrição atualizada"; `Unchanged` → "O texto não mudou".
- `409 ai_prompt.conflict`: mensagem traduzida + botão "Carregar versão nova", que
  atualiza versão em uso e `revision` sem tocar no texto digitado.
- Falha de rede/servidor: mensagem genérica; texto continua no editor.

## Histórico (no `AiPromptDetail`)

- Lista de versões da mais recente para a mais antiga: versão curta, data, autoria
  ("anterior ao histórico" quando `createdBy` é nulo na versão de início), selo "Em uso",
  número de consultas (FR-016).
- Linha "Versões anteriores ao histórico" com os hashes de `preHistory` e suas contagens.
- Abrir uma versão: texto formatado / puro + diff com a em uso (FR-017).
- "Voltar para esta versão" (oculto na em uso), com diálogo de confirmação (FR-018).
- Lista de trocas: "Nova versão", "Voltar versão", "Reuso de texto antigo", "Início do
  histórico", com quem e quando.

## Peças puras (testadas com Vitest)

- `services/prompt-markdown.ts`: `parsePromptMarkdown(text) → { blocks, warnings }`
  (subconjunto da R9). Renderizado pelo componente `views/components/prompt-markdown-view`
  por template, sem `innerHTML`.
- `services/text-diff.ts`: `diffLines(before, after) → { kind: 'equal'|'added'|'removed', text }[]`
  (R10). Renderizado por `views/components/text-diff-view`.
- Rótulos em português: `consultationType` (`QuestionReview` → "Revisão de questões por
  IA"), `status` (`InUse` → "Em uso", `Inactive` → "Inativo", `NotRegistered` → "Não
  cadastrado", `NotUsed` → "Não usado pelo sistema") e `reason` das trocas.
