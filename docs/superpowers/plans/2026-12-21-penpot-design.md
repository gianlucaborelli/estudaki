# Troca do Figma pelo Penpot — plano de implementação

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** O ciclo de design do speckit passa a usar o Penpot (nuvem + MCP local), com raiz,
cópia por issue e promoção no início da próxima issue, e a raiz já contém todo o site atual.

**Architecture:** Mesmas três skills (`speckit-design`, `speckit-design-gate`,
`speckit-design-validate`) reescritas para o MCP do Penpot; regras do projeto sem Figma;
biblioteca "EstudaKi — Design System" com tokens em temas Claro/Escuro e arquivo
"EstudaKi — Site" com as 5 rotas, recriadas pelo código e conferidas contra screenshots.

**Tech Stack:** Penpot (design.penpot.app), `@penpot/mcp@stable` (Node 22), Claude Code MCP
HTTP, Chrome headless para screenshots, `gh`, SvelteKit (só leitura; nenhum código do
Frontend muda).

**Spec:** `docs/superpowers/specs/2026-12-21-penpot-design-design.md`

## Global Constraints

- Penpot na nuvem: time "Estudaki", projetos "Raiz", "Em andamento", "Concluídas" (já criados).
- Arquivos: "EstudaKi — Design System" (biblioteca compartilhada) e "EstudaKi — Site" em
  "Raiz"; cópia por issue `#<N> — <slug>` (avulso: `<branch>`) em "Em andamento".
- MCP local: `npx -y @penpot/mcp@stable`; Claude Code em `http://localhost:4401/mcp`; plugin
  `http://localhost:4400/manifest.json`; "MCP → Connect" por arquivo.
- Status do `design.md`: exatamente `Rascunho`, `Aprovado (AAAA-MM-DD)`,
  `Validado (AAAA-MM-DD)`, `Promovido (AAAA-MM-DD)` ou `Dispensado (AAAA-MM-DD) — <motivo>`.
- `design.md` ganha as linhas `**Branch**: <branch>` e `**Penpot**: <link do arquivo>`.
- Boards mobile 390px e desktop 1440px; nome
  `<rota> — <descrição> · mobile|desktop[ · escuro][ · <estado>]`; capturas
  `<rota> — implementado · mobile|desktop[ · escuro][ · <estado>]`.
- Versões nomeadas: `Raiz inicial`; `<branch> — design aprovado`; `<branch> — implementado`;
  `#<N> — merge` (avulso `<branch> — merge`).
- Tokens com os nomes do `layout.css` sem `--`; conjuntos "Base", "Cor/Claro", "Cor/Escuro";
  temas "Claro" e "Escuro".
- A raiz representa o código da `main` como está (inclusive a "Dívida conhecida").
- Constituição → 1.4.0 (MINOR), `Last Amended` 2026-12-21.
- Textos das regras em português; nenhuma referência a Figma fora de
  `docs/superpowers/**/2026-12-20-*` (histórico).
- Trabalho na branch `feat/etapa-design-figma`, commits novos; sem push.
- `Frontend/src/app.html` sem alterações ao final (`git diff Frontend/src/app.html` vazio).

## Review Focus

- MCP desconectado (aba dormiu, plugin fechado, servidor parado): as skills MUST dizer ao
  usuário o que reconectar, não falhar em silêncio nem tentar contornar. → Task 2 inclui a
  seção "Conexão" com checagem inicial (`high_level_overview`) e a mensagem.
- Feature com `design.md` `Validado` cujo PR foi fechado sem merge: não promover. → Task 2,
  passo de promoção, verificação manual 2.6 cobre `mergedAt` nulo.
- Duas issues em andamento na mesma rota: a segunda a promover precisa ser refeita sobre a
  raiz já atualizada. → Task 2: a promoção compara a data da cópia com a última versão
  `#… — merge` da raiz e, se a raiz mudou nas mesmas rotas depois da cópia, avisa e pede ao
  usuário para reaplicar.
- Ajuste avulso (`specs/adhoc/<branch>/design.md`) sem issue: promoção e nome do arquivo usam
  a branch. → Task 2 cobre os dois nomes.
- Script de tema esquecido no `app.html` após interrupção. → Task 3 troca o portão do
  Frontend para `git grep -n "get('tema')" -- Frontend/src`; Task 2 mantém a remoção ao
  terminar a vez.

---

### Task 1: MCP do Penpot conectado e capacidades da API levantadas

**Files:**
- Create: `.mcp.json`
- Create: `.superpowers/sdd/2026-12-21-penpot/capabilities.md` (git-ignored; ledger)

**Interfaces:**
- Produces: `capabilities.md` com, para cada item, `MCP` (como fazer por `execute_code`, com
  o trecho da API) ou `Usuário` (instrução curta de UI): criar conjunto/tema de tokens e
  aplicar token a forma; criar componente e instância de componente de biblioteca; publicar
  biblioteca; duplicar arquivo; mover arquivo entre projetos; salvar versão nomeada; mais de
  um arquivo conectado ao mesmo tempo; formato do link de arquivo e de board; `export_shape`
  (onde grava, formato); `import_image` (caminho aceito). Tasks 2, 4 e 5 leem este arquivo.

- [ ] **Step 1:** `claude mcp add penpot -s project -t http http://localhost:4401/mcp` e
  conferir que `.mcp.json` contém só a entrada `penpot` com essa URL.
- [ ] **Step 2:** Subir `npx -y @penpot/mcp@stable` em segundo plano (guardar o id da tarefa
  para parar depois). Esperado: portas 4400 e 4401 respondendo
  (`curl -s http://localhost:4400/manifest.json` retorna JSON).
- [ ] **Step 3:** Pedir ao usuário: abrir "EstudaKi — Design System" em "Raiz" (criar o
  arquivo vazio se não existir), carregar o plugin pelo manifest e clicar em
  "Connect to MCP server". Reiniciar a conexão do Claude Code (`/mcp`) se preciso.
  Esperado: `high_level_overview` responde com o arquivo aberto.
- [ ] **Step 4:** Ler `penpot_api_info` e testar, num board descartável, cada item do bloco
  Produces; apagar o que foi criado. Registrar em `capabilities.md`.
- [ ] **Step 5:** Commit.

```bash
git add .mcp.json
git commit -m "chore: MCP local do Penpot no projeto"
```

---

### Task 2: Skills do ciclo de design reescritas para o Penpot

**Files:**
- Modify: `.claude/skills/speckit-design/SKILL.md` (reescrita)
- Modify: `.claude/skills/speckit-design-gate/SKILL.md`
- Modify: `.claude/skills/speckit-design-validate/SKILL.md`

**Interfaces:**
- Consumes: `capabilities.md` (Task 1): o que é MCP e o que é passo do usuário; formato dos
  links.
- Produces: o formato do `design.md` (cabeçalho com `**Status**`, `**Branch**`, `**Penpot**`;
  tabela `Telas` com colunas `Rota | Board (design) | Board (implementado) | Arquivos do
  Frontend`; seções "Decisões de design", "Desvios", "Validação") usado pelas três skills e
  pela Task 3.

- [ ] **Step 1: `speckit-design`.** Manter a estrutura atual (entrada `#N`, 1 Feature,
  1a Estado atual, 2 Escopo, Regras) e trocar:
  - `compatibility`/`description`: Penpot MCP local.
  - Contexto: time "Estudaki", arquivos e projetos da Global Constraints; `design-system.md` e
    `frontend-design` continuam obrigatórios.
  - Nova seção **Conexão** (antes do passo 3): `high_level_overview`; se falhar, imprimir as
    instruções (servidor `npx -y @penpot/mcp@stable`, plugin pelo manifest, "Connect", Chrome
    com o site sempre ativo) e terminar a vez.
  - Novo passo **Promover pendências** (antes de criar a cópia), como na seção 4.1 do spec:
    varrer `specs/*/design.md` e `specs/adhoc/*/design.md` com `Validado`;
    `gh pr list --state merged --head <Branch> --json number,mergedAt,url`; vazio → pular;
    mesclado → recriar os boards da tabela `Telas` no "Site" e mostrar lado a lado (fallback:
    lista de boards para o usuário copiar), versão `#<N> — merge`, mover o arquivo para
    "Concluídas", status `Promovido (<hoje>)`. Se a raiz ganhou um `— merge` nas mesmas rotas
    depois da criação da cópia, avisar e pedir ao usuário para reaplicar a mudança sobre a
    raiz atual antes de promover.
  - Passo **Cópia da issue**: duplicar "Site" para "Em andamento" como `#<N> — <slug>` (avulso
    `<branch>`), ou reutilizar a existente; conectar o MCP nela.
  - Passos Desenhar/Revisar/Registrar/Pedir validação/Aprovação: "frame" → "board",
    `get_screenshot` → `export_shape`, `save_file_version` → versão nomeada (MCP ou usuário,
    conforme `capabilities.md`), links no formato de `capabilities.md`; tokens e componentes
    novos vão para a biblioteca.
  - Regras: a exceção de gravar `Promovido` no `design.md` de outra feature; remover
    `send_feedback`.
- [ ] **Step 2: `speckit-design-gate`.** Status que liberam: `Aprovado`, `Validado`,
  `Promovido`. Passo 4: em vez de `figma-design-to-code`/`get_design_context`, conexão no
  arquivo do link `**Penpot**:` e, por tarefa de UI, leitura do board (`execute_code` para
  estrutura, tokens e textos; `export_shape` para a imagem), sempre na hora. Mensagem de
  bloqueio sem "Figma".
- [ ] **Step 3: `speckit-design-validate`.** Passo 2 segue a nova "Captura" do `CLAUDE.md`
  (Task 3): screenshot por rota × largura × tema, `import_image` no arquivo da issue ao lado do
  board, nome de captura da Global Constraints. Passo 3 compara `export_shape` × captura.
  Passo 6: versão `<branch> — implementado`. Passos 5 e 7: remover o script de tema do
  `app.html`.
- [ ] **Step 4: Verificar.**
  Run: `git grep -niE "figma|frame|get_screenshot|save_file_version|capture\.js" -- .claude/skills/speckit-design*`
  Expected: sem resultado.
- [ ] **Step 5: Verificar formato.** Em cada skill, os cinco status aparecem com a grafia da
  Global Constraints (`git grep -n "Promovido" -- .claude/skills/speckit-design*` mostra as
  três skills).
- [ ] **Step 6: Ensaio da promoção (sem escrever).** Criar
  `specs/adhoc/teste-promocao/design.md` com `Validado`, `**Branch**: fix/21-precisao-do-analytics`
  (PR #41, mesclado) e rodar só o passo de varredura à mão: o `gh pr list` retorna o #41.
  Trocar para uma branch sem PR mesclado (ex.: `feat/etapa-design-figma`): retorna vazio.
  Apagar o arquivo de teste.
- [ ] **Step 7:** Commit.

```bash
git add .claude/skills/speckit-design .claude/skills/speckit-design-gate .claude/skills/speckit-design-validate
git commit -m "feat(speckit): ciclo de design no Penpot com promoção para a raiz"
```

---

### Task 3: Regras do projeto sem Figma

**Files:**
- Modify: `.specify/memory/constitution.md` (princípio X, relatório de impacto no topo,
  rodapé de versão)
- Modify: `CLAUDE.md` (seção "Frontend: design system e Figma", "Captura", portões)
- Modify: `Frontend/docs/design-system.md` (linhas 4–9, 40, 56–57, 101)
- Modify: `Frontend/.claude/skills/frontend-design/SKILL.md` (descrição, linhas 19–27)
- Modify: `.specify/extensions.yml`
- Modify: `docs/superpowers/specs/2026-12-20-figma-design-gate-design.md`,
  `docs/superpowers/plans/2026-12-20-figma-design-gate.md` (uma linha no topo)

**Interfaces:**
- Consumes: formato do `design.md` (Task 2); `capabilities.md` (Task 1) para o passo a passo
  de conexão.
- Produces: seção "Captura" do `CLAUDE.md` que a Task 2 (validate) e a Task 5 citam:
  1. subir API e Frontend (igual a hoje);
  2. script de tema temporário no `app.html` (o atual), sem `capture.js`;
  3. screenshot por rota, largura (390, 1440) e tema (`?tema=claro|escuro`) com o Chrome sem
     janela, comando registrado aqui (ex.:
     `chrome.exe --headless=new --hide-scrollbars --window-size=<w>,<h> --screenshot=<arquivo> "<url>"`,
     altura suficiente para a página inteira), salvo no scratchpad;
  4. remover o script e conferir `git diff Frontend/src/app.html` vazio; parar os servidores.

- [ ] **Step 1: Constituição.** Princípio X: "design no Penpot (time Estudaki: biblioteca
  'EstudaKi — Design System', arquivo 'EstudaKi — Site' e uma cópia por issue)"; PR com
  mudança visual MUST ter `design.md` `Validado`, `Promovido` ou `Dispensado`; "frame" →
  "board". Versão 1.4.0, `Last Amended` 2026-12-21, relatório de impacto (MINOR: troca de
  ferramenta de design; arquivos afetados).
- [ ] **Step 2: `CLAUDE.md`.** Seção "Frontend: design system e Penpot": organização
  (Global Constraints), como subir o MCP e conectar o plugin, ciclo com o passo de promoção,
  ajuste avulso; "Captura" como no Produces; portão do Frontend
  `git grep -n "get('tema')" -- Frontend/src` sem resultado no lugar do `figmacapture`.
- [ ] **Step 3: `design-system.md`.** Parágrafo do topo: Penpot, biblioteca com conjuntos
  "Base", "Cor/Claro", "Cor/Escuro" e temas "Claro"/"Escuro"; "Inter no Penpot"; "O Penpot
  MUST ter boards mobile..."; "Todo design no Penpot MUST incluir os estados".
- [ ] **Step 4: `frontend-design`.** Descrição e passo 1.2: referência visual é o board do
  Penpot lido pelo MCP (como no gate).
- [ ] **Step 5: `extensions.yml`.** `extension: penpot-design` nos três hooks; descrições com
  "Penpot".
- [ ] **Step 6: Histórico.** No topo dos dois documentos de 2026-12-20:
  `> Substituído pelo uso do Penpot: ver docs/superpowers/specs/2026-12-21-penpot-design-design.md.`
- [ ] **Step 7: Verificar.**
  Run: `git grep -niE "figma" -- . ":!docs/superpowers/**/2026-12-20-*"`
  Expected: sem resultado.
- [ ] **Step 8: Portões do Frontend** (o `design-system.md` e a skill estão em `Frontend/`):
  em `Frontend/`, `npm run lint` e `npm run check`. Expected: passam como antes.
- [ ] **Step 9:** Commit.

```bash
git add .specify CLAUDE.md Frontend/docs/design-system.md Frontend/.claude/skills/frontend-design/SKILL.md docs/superpowers
git commit -m "docs: regras de design passam do Figma para o Penpot (constituição 1.4.0)"
```

---

### Task 4: Biblioteca "EstudaKi — Design System"

**Files:** nenhum no repositório (Penpot). Ledger: `.superpowers/sdd/2026-12-21-penpot/progress.md`.

**Interfaces:**
- Consumes: `capabilities.md`; `Frontend/src/routes/layout.css` (valores);
  `Frontend/docs/design-system.md` (tabela de tokens, regras).
- Produces: tokens e componentes nomeados que a Task 5 usa: tokens com os nomes do
  `layout.css` sem `--`; componentes `TextField`, `CustomSelect`, `SearchableSelect`, `Modal`,
  `Botão/Primário`, `Botão/Secundário`, `AppBar`, `Footer`, `Card de questão`,
  `Alternativa` (variantes `padrão`, `selecionada`, `correta`, `incorreta`), `Skeleton`.

- [ ] **Step 1: Tokens.** Conjunto "Base" (raios, `type-*`, `type-leading`, `shadow-float`),
  "Cor/Claro" e "Cor/Escuro" com todos os tokens de cor do `:root` e `.dark` do `layout.css`;
  temas "Claro" e "Escuro". Pelo MCP ou, se `capabilities.md` disser `Usuário`, gerar o JSON
  de tokens no scratchpad e pedir a importação.
- [ ] **Step 2: Verificar tokens.** Script `execute_code` que lista os tokens e compara com o
  `layout.css` (lido por mim): Expected: mesmos nomes e valores, nos dois temas; zero
  diferenças. Incluir `radius-control = 6`, `radius-card = 12`, `warning` claro `#7a4f00`,
  `warning-soft` claro `#e0d8c7`.
- [ ] **Step 3: Componentes** da lista do Produces, lidos dos `.svelte` correspondentes,
  ligados a tokens (nenhuma cor/raio solto), em Inter.
- [ ] **Step 4: Verificar componentes.** `export_shape` de cada componente nos temas Claro e
  Escuro; aplicar o "Checklist de revisão" do design system; script que procura preenchimentos
  e raios sem token: Expected: nenhum.
- [ ] **Step 5:** Publicar como biblioteca compartilhada (MCP ou usuário) e registrar no
  ledger.

---

### Task 5: Arquivo "EstudaKi — Site" com todas as rotas

**Files:** nenhum no repositório; `Frontend/src/app.html` alterado só temporariamente.

**Interfaces:**
- Consumes: biblioteca (Task 4); "Captura" (Task 3); `capabilities.md`.
- Produces: em "Raiz", o arquivo "EstudaKi — Site" usando a biblioteca, uma página por rota,
  versão nomeada `Raiz inicial`.

Rotas e estados mínimos (claro e escuro; mobile e desktop em todos):

| Rota | Estados |
| ---- | ------- |
| `/` | padrão |
| `/about` | padrão |
| `/contact` | padrão, erro de campo, sucesso |
| `/questions` | lista, vazio (filtro sem resultado), carregando (se existir no código), erro |
| `/questions/[id]` | não respondida, selecionada, correta, incorreta |

- [ ] **Step 1:** Subir API e Frontend (seção "Captura"), adicionar o script de tema e
  capturar todas as combinações reproduzíveis no scratchpad. Estados não reproduzíveis vão
  para o ledger com o motivo e são desenhados só pelo código.
- [ ] **Step 2 (repetir por rota):** página `<rota>`; `import_image` da captura como camada
  "referência"; recriar os boards pelo `.svelte` + biblioteca; comparar `export_shape` com a
  captura (estrutura, ordem, textos, cores, espaçamento); remover a camada "referência".
  Expected por rota: diferenças só de fonte (Inter × Inter Variable) e de conteúdo dinâmico.
- [ ] **Step 3:** Remover o script do `app.html`; `git diff Frontend/src/app.html` vazio;
  parar os servidores iniciados.
- [ ] **Step 4:** Nomes dos boards conferidos por script contra o padrão da Global
  Constraints; versão `Raiz inicial`; mostrar ao usuário a lista de páginas e pedir a
  conferência. Ajustes pedidos entram antes de seguir.

---

### Task 6: Memórias e fechamento

**Files:**
- Delete: `C:\Users\gianl\.claude\projects\E--Projetos-EstudaKi\memory\figma-integration.md`
- Create: `...\memory\penpot-integration.md`
- Modify: `...\memory\design-gate-handoff.md`, `...\memory\frontend-design-rules.md`,
  `...\memory\MEMORY.md`

- [ ] **Step 1:** `penpot-integration`: nuvem + MCP local (porquê: Figma Starter estourou o
  limite; remoto não importa imagem), organização Raiz/Em andamento/Concluídas, promoção no
  início do `/speckit-design`, aba sempre ativa. Atualizar as outras duas e o índice.
- [ ] **Step 2: Portões.** `git grep -niE "figma" -- . ":!docs/superpowers/**/2026-12-20-*"`
  vazio; `git grep -n "get('tema')" -- Frontend/src` vazio; `git status` limpo exceto
  `.vscode/` e `specs/042-*`.
- [ ] **Step 3:** Parar o servidor do MCP iniciado na Task 1. Informar ao usuário o que
  ficou pronto, o que ficou como passo manual (de `capabilities.md`) e que o PR é quando ele
  pedir.
