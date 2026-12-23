---
name: "speckit-design"
description: "Desenha no Penpot as telas do Frontend afetadas pela feature (numa cópia da raiz por issue), promove para a raiz o design das features já mescladas, registra em design.md e conduz a aprovação do usuário antes do implement."
argument-hint: "[#N] [orientação de design]"
compatibility: "Requires spec-kit project structure with .specify/ directory, the local Penpot MCP (penpot) and gh"
metadata:
  author: "estudaki"
  version: "2.0.0"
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
constituição (princípio X) exige que mudanças visuais no Frontend sejam desenhadas no Penpot
e aprovadas pelo usuário antes da implementação. O `/speckit-implement` é bloqueado pelo
`speckit-design-gate` até o `design.md` estar `Aprovado`.

- Penpot (nuvem, time "Estudaki"), organização descrita no `CLAUDE.md` ("Frontend: design
  system e Penpot"):
  - projeto "Raiz": biblioteca "EstudaKi — Design System" (tokens e componentes) e arquivo
    "EstudaKi — Site" (todas as telas como estão na `main`);
  - projeto "Em Andamento": uma cópia do "Site" por issue, `#<N> — <slug>` (ajuste avulso:
    `<branch>`);
  - projeto "Concluidas": cópias já promovidas para a raiz (histórico).
- Regras visuais: `Frontend/docs/design-system.md` (obrigatório).
- Guia de construção: `Frontend/.claude/skills/frontend-design/SKILL.md`.
- Toda leitura e escrita no Penpot é pelo MCP `penpot` (`execute_code`, `export_shape`,
  `import_image`). Leia o `high_level_overview` uma vez por sessão antes do primeiro
  `execute_code`.

## Fluxo

1. **Feature**: rode `.specify/scripts/powershell/check-prerequisites.ps1 -Json -PathsOnly`
   e use `FEATURE_DIR`. Leia `spec.md` e `plan.md` (se `plan.md` não existir, use só a spec
   e avise que o plano pode mudar o escopo).
   - **Ajuste visual avulso** (bugfix ou ajuste sem pasta em `specs/`, ou quando o
     `.specify/feature.json` aponta para uma feature de outra branch): use
     `FEATURE_DIR = specs/adhoc/<branch atual, com / trocado por ->/` e trate a orientação do
     usuário como a spec. Não grave nada na pasta de outra feature (exceção: passo 4).

1a. **Estado atual** (antes de tocar no Penpot), pela linha `**Status**:` do `design.md`:
   - `Aprovado`, `Validado` ou `Promovido`: o design já foi aceito. Pergunte se o novo plano
     muda alguma tela; se não mudar, termine sem alterar nada. Se mudar, edite só os boards
     afetados na cópia da issue e volte o status para `Rascunho`.
   - `Rascunho` e a orientação/mensagem do usuário diz que aprova: vá direto ao passo 10.
   - `Rascunho` sem aprovação: continue na cópia da issue (link `**Penpot**:`), ajustando os
     boards já criados (não duplique).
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
     portão saber que a dispensa foi decidida. Termine sem tocar no Penpot.

3. **Conexão**: rode um `execute_code` que retorne `penpot.currentFile?.name`.
   - Falhou ("No Penpot sessions are connected", timeout, versão incompatível): imprima as
     instruções da seção "Penpot: conexão" do `CLAUDE.md` (subir o servidor, abrir um
     arquivo do time no Chrome, plugin "Penpot MCP Plugin" → "Connect to MCP server") e
     **termine a vez**. Não tente contornar.
   - Mais de uma sessão listada no erro: pergunte ao usuário qual usar e passe o `sessionId`.
   - Leia `Frontend/docs/design-system.md` e a skill `frontend-design`.

4. **Promover pendências** (sempre antes de criar ou reutilizar a cópia da issue):
   1. Liste os `design.md` da `main` com status `Validado`:
      `git grep -l "^\*\*Status\*\*: Validado" origin/main -- "specs/*/design.md" "specs/adhoc/*/design.md"`
      (rode `git fetch origin` antes; a saída vem como `origin/main:<caminho>`, lida com
      `git show origin/main:<caminho>`). Para cada um, leia `**Branch**:` e `**Penpot**:`.
   2. `gh pr list --state merged --head <Branch> --json number,mergedAt,url`. Lista vazia
      (PR aberto, fechado sem merge ou inexistente): pule, não é para promover.
   3. Mesclado: abra o arquivo da cópia (`await (await penpotMgmt.getFile(<file-id>)).open()`
      ou pela listagem do projeto "Em Andamento") e, para cada rota da tabela `Telas` daquele
      `design.md`, leve os boards para o "EstudaKi — Site":
      - se a raiz recebeu uma versão `… — merge` depois da criação da cópia e ela mexeu nas
        mesmas rotas (`findVersions()` no "Site" × data da primeira versão da cópia), pare
        essa promoção e avise o usuário: a mudança precisa ser reaplicada sobre a raiz atual;
      - senão, recrie os boards no "Site" pelo MCP (estrutura, textos e tokens lidos da
        cópia com `execute_code`; mesma página e nome da raiz, substituindo os boards antigos
        da rota) e mostre ao usuário a imagem da cópia e da raiz lado a lado
        (`export_shape`). Se não ficar fiel, liste os boards para o usuário copiar com
        Ctrl+C/Ctrl+V entre os arquivos e espere a confirmação;
      - componentes e tokens já vivem na biblioteca: só telas sobem.
   4. No "Site": `await penpot.currentFile.saveVersion("#<N> — merge")` (avulso:
      `"<branch> — merge"`). Mova a cópia para "Concluidas" (`projectFile.moveTo`).
   5. No `design.md` da feature promovida: status `Promovido (<data de hoje>)`, gravado na
      branch atual (é a única escrita permitida na pasta de outra feature). Informe ao
      usuário o que foi promovido.

5. **Cópia da issue**: procure em "Em Andamento" o arquivo `#<N> — <slug>` (avulso:
   `<branch>`). Se existir, abra-o. Se não, duplique o "EstudaKi — Site" (`duplicate({ name })`),
   mova a cópia para "Em Andamento" (`moveTo`) e abra-a. Confirme que a biblioteca
   "EstudaKi — Design System" está conectada (`penpot.library.connected`) e que ela é a fonte
   dos tokens (`penpot.library.tokensSource`).

6. **Desenhar** na cópia da issue:
   - Rota existente: altere só os boards da página da rota que a feature muda.
   - Rota nova: página nova com o nome da rota, composta com os padrões das telas existentes.
   - Use os componentes e os tokens da biblioteca; nada de cor, raio ou sombra solta.
   - Para cada rota: boards mobile (390px) e desktop (1440px) e os estados que a spec exige
     (vazio, erro, carregando, sucesso). Os temas do Penpot valem para o arquivo inteiro:
     o escuro não ganha board próprio, é conferido ativando o tema "Escuro".
   - Cada rota tem uma página com o nome da rota (ex.: `/questions`). Nome dos boards:
     `<descrição> · mobile|desktop[ · <estado>]` (ex.: `Lista de questões · mobile · vazio`),
     sem a rota: o Penpot trata `/` no nome de um board como pasta.
   - Textos em "Inter", conteúdo realista em português (nada de lorem ipsum).
   - Token ou componente que não existe: crie-o na biblioteca (abrindo o arquivo
     "EstudaKi — Design System"), registre em "Decisões de design" e inclua no plano a
     tarefa de criá-lo em `layout.css`/`lib/components/shared` e no `design-system.md`.

7. **Revisar**: aplique o `Checklist de revisão` do design system a cada board
   (`export_shape` com `filePath` no scratchpad e leitura da imagem, com o tema "Claro" e
   depois com o "Escuro" ativo, voltando ao "Claro" no fim) e corrija antes de mostrar ao
   usuário.

8. **Registrar**: crie ou atualize `FEATURE_DIR/design.md`:

   ```markdown
   # Design — <nome da feature>

   **Status**: Rascunho
   **Branch**: <branch atual>
   **Penpot**: <link do arquivo da cópia>

   ## Telas

   | Rota | Board (design) | Board (implementado) | Arquivos do Frontend |
   | ---- | -------------- | -------------------- | -------------------- |
   | /questions | [mobile](<link>) · [desktop](<link>) | — | src/routes/questions/+page.svelte, src/lib/questions/components/FilterSection.svelte |

   ## Decisões de design

   - <decisão e motivo, citando a regra do design system quando houver>

   ## Desvios

   _Nenhum._

   ## Validação

   _Pendente._
   ```

   - A linha `**Status**:` assume exatamente `Rascunho`, `Aprovado (AAAA-MM-DD)`,
     `Validado (AAAA-MM-DD)`, `Promovido (AAAA-MM-DD)` ou
     `Dispensado (AAAA-MM-DD) — <motivo>`.
   - "Arquivos do Frontend" lista os arquivos que o plano prevê alterar para cada rota; o
     portão usa essa coluna para ligar cada tarefa ao board.
   - Link do arquivo: `penpot.location.href` com o arquivo aberto (sem `page-id`). Link de
     board: o `href` da página do board acrescido de `&board-id=<id do board>`.

9. **Pedir validação**: mostre ao usuário a lista de telas com os links e as decisões de
   design, e pergunte se aprova ou o que ajustar. Termine a vez aqui. Pedidos de ajuste:
   aplique na cópia, atualize o `design.md` (status continua `Rascunho`) e peça validação de
   novo.

10. **Aprovação** (quando o usuário disser que aprova):
    - Releia cada board (`execute_code` com `penpotUtils.shapeStructure` e `export_shape`): o
      usuário pode ter editado direto no Penpot. Atualize "Decisões de design" se algo mudou.
    - Status `Aprovado (<data de hoje>)`.
    - Na cópia: `saveVersion("<branch> — design aprovado")`.
    - Se a feature tiver issue (`**Issue**: #N` no topo da `spec.md`):
      `gh issue comment <N> --body "Design aprovado no Penpot: <link do arquivo>. Registro em \`<FEATURE_DIR>/design.md\`."`
    - Informe que o próximo passo é `/speckit-tasks` (se ainda não rodou) ou
      `/speckit-implement`.

## Regras

- Nunca marque `Aprovado` sem o usuário dizer que aprova nesta conversa.
- Não altere código do `Frontend/` nesta etapa.
- Nunca desenhe direto no "EstudaKi — Site": ele só recebe telas pela promoção (passo 4).
- O MCP não apaga arquivos: se algo precisar ser apagado no Penpot, peça ao usuário.
- `execute_code` que falhar ao salvar (workspace somente leitura, "Changes could not be
  saved"): não repita em laço; peça ao usuário para reabrir o arquivo.
