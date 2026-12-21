---
name: "speckit-design"
description: "Desenha no Figma as telas do Frontend afetadas pela feature, registra em design.md e conduz a aprovação do usuário antes do implement."
argument-hint: "[#N] [orientação de design]"
compatibility: "Requires spec-kit project structure with .specify/ directory and the Figma MCP"
metadata:
  author: "estudaki"
  version: "1.0.0"
user-invocable: true
disable-model-invocation: false
---

## User Input

```text
$ARGUMENTS
```

Considere a entrada do usuário antes de prosseguir (se não estiver vazia). Se o primeiro
token for `#<N>`, `<N>` ou URL de issue, siga "Demais comandos com `#<N>`" do `CLAUDE.md`
(pasta da spec, branch, issue) antes do fluxo abaixo; o resto é orientação de design.

## Contexto

Esta etapa roda depois do `/speckit-plan` (hook `after_plan`) ou à mão. Ela existe porque a
constituição (princípio X) exige que mudanças visuais no Frontend sejam desenhadas no Figma e
aprovadas pelo usuário antes da implementação. O `/speckit-implement` é bloqueado pelo
`speckit-design-gate` até o `design.md` estar `Aprovado`.

- Arquivo Figma: "EstudaKi — Site", `fileKey` `ALRKyASuq9JaqbPCQr4DhB`.
- Regras visuais: `Frontend/docs/design-system.md` (obrigatório).
- Guia de construção: `Frontend/.claude/skills/frontend-design/SKILL.md`.

## Fluxo

1. **Feature**: rode `.specify/scripts/powershell/check-prerequisites.ps1 -Json -PathsOnly`
   e use `FEATURE_DIR`. Leia `spec.md` e `plan.md` (se `plan.md` não existir, use só a spec
   e avise que o plano pode mudar o escopo).
   - **Ajuste visual avulso** (bugfix ou ajuste sem pasta em `specs/`, ou quando o
     `.specify/feature.json` aponta para uma feature de outra branch): use
     `FEATURE_DIR = specs/adhoc/<branch atual, com / trocado por ->/` e trate a orientação do
     usuário como a spec. Não grave nada na pasta de outra feature.

1a. **Estado atual** (antes de tocar no Figma), pela linha `**Status**:` do `design.md`:
   - `Aprovado` ou `Validado`: o design já foi aceito. Pergunte se o novo plano muda alguma
     tela; se não mudar, termine sem alterar nada. Se mudar, edite só os frames afetados e
     volte o status para `Rascunho`.
   - `Rascunho` e a orientação/mensagem do usuário diz que aprova: vá direto ao passo 8.
   - `Rascunho` sem aprovação: continue na página de design existente, ajustando os frames
     já criados (não duplique).
   - `Dispensado`: refaça o passo 2 com o plano atual.

2. **Escopo de Frontend**: liste as rotas e componentes do `Frontend/` que a feature cria ou
   altera **visualmente** (telas, componentes, estados, textos visíveis). Mudanças só de
   dados, SEO invisível ou backend não contam. Se a lista estiver vazia:
   - se o plano não toca nenhum arquivo de `Frontend/`, imprima
     `Sem mudança visual no Frontend — etapa de design dispensada.` e termine sem criar
     arquivos;
   - se o plano toca arquivos de `Frontend/` sem mudança visual (dados, SEO, analytics),
     crie `design.md` só com `# Design — <feature>`, a linha
     `**Status**: Dispensado (AAAA-MM-DD) — <motivo>` e a lista desses arquivos, para o
     portão saber que a dispensa foi decidida. Termine sem tocar no Figma.

3. **Preparar**: leia `Frontend/docs/design-system.md` e a skill `frontend-design`; carregue
   `figma:figma-use` (obrigatório antes de `use_figma`); `create_session` com o `fileKey` e
   uma descrição curta da tarefa; reutilize o `sessionId` nas chamadas seguintes.

4. **Desenhar**:
   - Página nova `<branch> (<AAAA-MM-DD>) — design` (se já existir para esta branch,
     reutilize-a).
   - Use as variáveis e os componentes da página "Design System" do arquivo.
   - Rota existente: duplique o frame mais recente dela nas páginas de histórico como base e
     altere só o que a feature muda.
   - Rota nova: componha com os padrões das telas existentes.
   - Para cada rota: frames mobile (390px) e desktop (1440px), tema claro; tema escuro ao
     menos no desktop; estados que a spec exige (vazio, erro, carregando, sucesso).
   - Nome dos frames: `<rota> — <descrição> · mobile|desktop[ · escuro][ · <estado>]`
     (ex.: `/questions — Lista de questões · mobile · vazio`).
   - Textos em "Inter", conteúdo realista em português (nada de lorem ipsum).

5. **Revisar**: aplique o `Checklist de revisão` do design system a cada frame (use
   `get_screenshot`) e corrija antes de mostrar ao usuário.

6. **Registrar**: crie ou atualize `FEATURE_DIR/design.md`:

   ```markdown
   # Design — <nome da feature>

   **Status**: Rascunho
   **Figma**: <link da página>

   ## Telas

   | Rota | Frame (design) | Frame (implementado) | Arquivos do Frontend |
   | ---- | -------------- | -------------------- | -------------------- |
   | /questions | [mobile](<link node-id>) · [desktop](<link node-id>) | — | src/routes/questions/+page.svelte, src/lib/questions/components/FilterSection.svelte |

   ## Decisões de design

   - <decisão e motivo, citando a regra do design system quando houver>

   ## Desvios

   _Nenhum._

   ## Validação

   _Pendente._
   ```

   - A linha `**Status**:` assume exatamente `Rascunho`, `Aprovado (AAAA-MM-DD)`,
     `Validado (AAAA-MM-DD)` ou `Dispensado (AAAA-MM-DD) — <motivo>`.
   - "Arquivos do Frontend" lista os arquivos que o plano prevê alterar para cada rota; o
     portão usa essa coluna para ligar cada tarefa ao frame.
   - Links de frame no formato
     `https://www.figma.com/design/ALRKyASuq9JaqbPCQr4DhB/?node-id=<id-com-hífen>`.

7. **Pedir validação**: mostre ao usuário a lista de telas com os links e as decisões de
   design, e pergunte se aprova ou o que ajustar. Termine a vez aqui. Pedidos de ajuste: aplique no
   Figma, atualize o `design.md` (status continua `Rascunho`) e peça validação de novo.

8. **Aprovação** (quando o usuário disser que aprova):
   - Releia cada frame (`get_screenshot`/`get_metadata`): o usuário pode ter editado direto
     no Figma. Atualize "Decisões de design" se algo mudou.
   - Status `Aprovado (<data de hoje>)`.
   - `save_file_version` com título `<branch> — design aprovado` e descrição das telas.
   - Se a feature tiver issue (`**Issue**: #N` no topo da `spec.md`):
     `gh issue comment <N> --body "Design aprovado no Figma: <link da página>. Registro em \`<FEATURE_DIR>/design.md\`."`
   - Informe que o próximo passo é `/speckit-tasks` (se ainda não rodou) ou
     `/speckit-implement`.

## Regras

- Nunca marque `Aprovado` sem o usuário dizer que aprova nesta conversa.
- Não altere código do `Frontend/` nesta etapa.
- Se o design exigir um token ou componente que não existe, desenhe-o na página "Design
  System", registre em "Decisões de design" e inclua no plano a tarefa de criá-lo em
  `layout.css`/`lib/components/shared` e no `design-system.md`.
- Se algo do Figma MCP precisar de contorno, use `send_feedback` ao final.
