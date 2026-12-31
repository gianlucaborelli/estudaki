# Quickstart: validar a gestão de prompts (#42)

Contratos: [http-api.md](./contracts/http-api.md), [backoffice-ui.md](./contracts/backoffice-ui.md).
Modelo: [data-model.md](./data-model.md).

## Pré-requisitos

- Ambiente da #15 rodando (API com Mongo, Postgres, RabbitMQ e storage; Backoffice com
  `npm start`), usuário com perfil `Admin` ou `Backoffice`.
- Prompt `review-question` cadastrado em `ai_prompts` (situação legada, sem `versions`).
- Nenhuma migration nem script de banco: a feature não muda o Postgres e o Mongo é
  ampliado sob demanda.

## Portões automáticos

```bash
dotnet build Backend/src/EstudaKi.slnx
dotnet test Backend/src/EstudaKi.slnx          # domínio AIPrompt, handlers, contagem por hash
cd Backoffice && npm run lint && npm test -- --watch=false && npm run build
```

Esperado: tudo verde, incluindo os testes de `prompt-markdown` e `text-diff`.

## Cenários manuais

1. **Lista e início do histórico (US1, R4)** — abrir IA → Prompts. `review-question`
   aparece "Em uso", com versão curta igual aos 12 primeiros caracteres do `PromptHash`
   das consultas recentes em `Ai.Consultations`. O histórico mostra uma versão "Início do
   histórico" sem autoria e a contagem dessas consultas.
2. **Formatação** — abrir o prompt; alternar "Formatado / Texto puro"; títulos, listas,
   ênfases e blocos de código renderizados; texto puro idêntico ao do banco.
3. **Validação (US2-4)** — no editor, apagar tudo: Salvar desabilitado com aviso. Via
   API, `PUT` com `content: "   "` → `400 validation.failed` (`errors.content`).
4. **Aviso não bloqueante (FR-013)** — abrir um ```` ``` ```` sem fechar: aviso aparece,
   salvar continua possível.
5. **Nova versão (US2-1..3, FR-014)** — partir do documento legado, sem `Revision`: a primeira
   gravação não pode dar conflito (R5). Alterar uma linha, Salvar, conferir o diff,
   Confirmar → "Nova versão em uso". Disparar uma revisão por IA de uma questão: a nova
   linha em `Ai.Consultations` tem o `PromptHash` da versão nova; as antigas mantêm o
   anterior. No histórico, a versão nova tem 1 consulta, e as
   contagens de todas as versões batem com um `GROUP BY "PromptHash"` feito direto no Postgres
   efêmero, com consultas de outro prompt e com hash nulo entre os dados.
6. **Sem mudança (US2-5)** — salvar sem alterar: "O texto não mudou", `revision` igual.
   Mudar só a descrição: "Descrição atualizada", nenhuma versão nova.
7. **Conflito (US2-6)** — abrir o editor em duas abas; salvar na primeira; salvar na
   segunda → mensagem de conflito; "Carregar versão nova" mantém o texto digitado e o
   salvamento seguinte passa.
8. **Voltar versão (US3)** — no histórico, abrir a versão de início, ver o diff, "Voltar
   para esta versão", confirmar. Ela fica "Em uso", a troca "Voltar versão" aparece com
   autoria, nada é apagado; a próxima revisão por IA usa esse hash.
9. **Reuso de texto antigo** — colar no editor o texto exato de uma versão antiga e
   salvar → `outcome: Reused`, sem versão duplicada, troca "Reuso de texto antigo".
10. **Não cadastrado / inativo / não usado** — em banco efêmero: apagar o documento
    `review-question` → aparece "Não cadastrado" com aviso; salvar cria a 1ª versão.
    Marcar `IsActive: false` → "Inativo"; "Reativar" e confirmar
    → "Prompt reativado", "Em uso", sem versão nova. Inserir um documento `old-prompt`
    → "Não usado pelo sistema", sem botão Editar; `PUT` → `409 ai_prompt.read_only`.
11. **Acesso (FR-002, SC-005)** — sem login, `GET /api/ai/prompts` → `401`; a rota
    `/ai/prompts` redireciona para o login.
12. **Saída sem salvar** — editar e clicar em "Voltar ao prompt": diálogo de
    confirmação de descarte. Pelo menu ou fechando a aba, quem avisa é o próprio navegador.
