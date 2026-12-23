> Substituído pelo uso do Penpot: ver docs/superpowers/specs/2026-12-21-penpot-design-design.md.

# Etapa de design no Figma + regras do Frontend — Plano de implementação

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Fazer o Figma vir antes do código no speckit (design → aprovação → implement →
validação) e fixar as regras de design system/UI/UX do Frontend.

**Architecture:** Três skills novas (`speckit-design`, `speckit-design-gate`,
`speckit-design-validate`) plugadas pelos hooks de `.specify/extensions.yml`, sem tocar nas
skills geradas pelo speckit. As regras vivem em `Frontend/docs/design-system.md`, nos tokens
do `layout.css`, numa página "Design System" do Figma e num novo princípio da constituição; a
skill `frontend-design` é reescrita para aplicá-las.

**Tech Stack:** Spec Kit 1.5.2 (skills Claude), Figma MCP remoto, SvelteKit 2 / Svelte 5,
Tailwind 4, plugin `svelte@svelte` (`sveltejs/ai-tools`).

**Spec:** `docs/superpowers/specs/2026-12-20-figma-design-gate-design.md`

## Global Constraints

- **NÃO COMMITAR** nada deste plano: o usuário pediu para segurar os commits. Cada tarefa
  termina com `git status` em vez de commit.
- Figma: arquivo "EstudaKi — Site", `fileKey` `ALRKyASuq9JaqbPCQr4DhB`; `create_session`
  antes das ferramentas de arquivo; carregar `figma:figma-use` antes de todo `use_figma` e
  `figma:figma-design-to-code` antes de `get_design_context`.
- Fonte no Figma: "Inter" (a "Inter Variable" do site não existe lá).
- Não editar `.claude/skills/speckit-*` (gerados pelo speckit).
- Hooks sem `condition` (as skills `speckit-*` pulam hooks com condição).
- Textos ao usuário em português; nomes de hooks/arquivos em inglês.
- Cores: fundos/superfícies neutros fora da conta; componentes 60% `--primary` / 30%
  `--secondary` / 10% `--tertiary`; erro/alerta só `--danger`/`--warning`.
- Raios: 6px (campos, botões), 12px (cards, painéis), pílula (tags, chips).
- Acessibilidade WCAG 2.2 AA: texto ≥ 4.5:1, componentes de UI/foco ≥ 3:1, nos dois temas.
- `capture.js` MUST NOT ficar no `Frontend/src/app.html`.

## Review Focus

1. Feature **sem** mudança visual no Frontend: as três skills devem se dispensar sem criar
   `design.md` nem bloquear o implement (Task 7, passo de verificação "sem escopo").
2. `design.md` existente com status `Rascunho` quando o implement roda: o portão deve parar
   com mensagem clara, não seguir (Task 7).
3. Usuário ajusta frames no Figma depois de aprovar: o implement deve ler o frame atual, não
   uma cópia antiga (Task 7: o portão manda reler via `get_design_context` por tarefa).
4. Tema escuro: tokens novos (`--danger`, `--warning`, foco) precisam passar contraste no
   `.dark` também (Task 1, verificação de contraste nos dois temas).
5. Feature com várias rotas, algumas só backend-driven sem mudança visual: a tabela do
   `design.md` lista só rotas com mudança visual; o portão usa a coluna "Arquivos do
   Frontend" para casar tarefa → frame (Task 6 define, Task 7 consome).

---

### Task 1: Tokens novos e foco verde no `layout.css`

**Files:**
- Modify: `Frontend/src/routes/layout.css` (`:root` e `.dark`)
- Modify (foco `--secondary` → `--primary`):
  `Frontend/src/lib/components/shared/CustomSelect.svelte:100`,
  `Frontend/src/lib/components/shared/SearchableSelect.svelte:187,250`,
  `Frontend/src/lib/questions/components/EmptyQuestionsState.svelte:94`,
  `Frontend/src/lib/questions/components/FilterSection.svelte:418`
- Create (temporário, fora do repo): `<scratchpad>/contrast.mjs`

**Interfaces:**
- Produces (nomes usados pelas Tasks 2, 4, 10): `--danger`, `--danger-soft`, `--warning`,
  `--warning-soft`, `--success-soft`, `--focus-ring`, `--radius-sm` (6px), `--radius-md`
  (12px), `--radius-pill` (999px), `--shadow-float`, `--text-body` (1.0625rem),
  `--text-sm`, `--text-lg`, `--text-xl`, `--text-2xl`, `--leading-body` (1.6),
  `--measure` (72ch). Todos definidos em `:root`; cores redefinidas em `.dark`.

- [ ] **Step 1: Escrever o verificador de contraste** `contrast.mjs` (Node, sem deps):
  recebe pares `fg bg` (hex, aceita alpha compondo sobre o bg) e imprime a razão WCAG.
  Pares obrigatórios, nos dois temas: `--danger`×`--surface`, `--warning`×`--surface`,
  `--text`×`--danger-soft`, `--text`×`--success-soft`, `--primary`×`--surface` (foco, ≥ 3:1).
- [ ] **Step 2: Rodar com os valores propostos** e ajustar até: texto ≥ 4.5, foco/UI ≥ 3.0.
  Tons: `--danger` avermelhado distinguível da terracota `#d16045`; `--warning` âmbar suave;
  `*-soft` = mistura ~12–16% da cor com `--surface`.
- [ ] **Step 3: Adicionar os tokens** ao `layout.css` e `--focus-ring: 0 0 0 3px
  color-mix(in srgb, var(--primary) 32%, transparent)`.
- [ ] **Step 4: Trocar os 5 anéis de foco** listados para `box-shadow: var(--focus-ring)`.
- [ ] **Step 5: Verificar** em `Frontend/`: `npm run check`, `npm run lint`, `npm test`,
  `npm run build` — todos passando.
- [ ] **Step 6:** `git status` (não commitar).

### Task 2: `Frontend/docs/design-system.md`

**Files:**
- Create: `Frontend/docs/design-system.md`

**Interfaces:**
- Consumes: tokens da Task 1.
- Produces: documento referenciado pelas Tasks 3, 4, 6, 7, 8 e pelo `CLAUDE.md`. Seções
  fixas (os nomes são usados como âncoras): `Princípio`, `Cor`, `Tipografia`, `Forma`,
  `Layout e leitura`, `Movimento`, `Tema`, `Componentes`, `Ícones e imagens`, `Estados`,
  `Feedback de resposta`, `Acessibilidade`, `Textos`, `Home`, `Tokens`, `Dívida conhecida`,
  `Checklist de revisão`.

- [ ] **Step 1: Escrever as seções** com as regras da spec ("Regras do Frontend") — texto
  normativo (MUST/SHOULD), em português.
- [ ] **Step 2: Seção `Tokens`**: tabela token → valor claro → valor escuro → uso, gerada a
  partir do `layout.css` final.
- [ ] **Step 3: Seção `Dívida conhecida`**: levantar no código e listar com arquivo:linha os
  raios fora da escala (3px, 0.25rem, 0.375rem, 11px, 20px), sombras em não flutuantes,
  títulos com peso 800 fora do hero da home, uso de `--tertiary` em áreas grandes (degradê
  do `Hero.svelte`).
  Comando de apoio: `grep -rnE "border-radius|box-shadow|font-weight: ?800" Frontend/src`.
- [ ] **Step 4: Seção `Checklist de revisão`**: ~12 itens verificáveis (ex.: "cores de
  componentes respeitam 60-30-10", "estados vazio/erro/carregando desenhados", "frames
  mobile e desktop", "contraste AA nos dois temas", "foco visível com `--focus-ring`") — é a
  lista que as skills de design e validação aplicam.
- [ ] **Step 5: Verificar** `npx prettier --check docs/design-system.md` em `Frontend/`.
- [ ] **Step 6:** `git status`.

### Task 3: Princípio novo na constituição

**Files:**
- Modify: `.specify/memory/constitution.md`

- [ ] **Step 1: Rodar `/speckit-constitution`** com a orientação: adicionar o princípio
  "X. Interface Calma e Consistente (Frontend)" — o Frontend MUST seguir
  `Frontend/docs/design-system.md`; mudanças visuais no Frontend MUST passar pelo ciclo
  design no Figma → aprovação do usuário → implement → validação
  (`/speckit-design`, `/speckit-design-validate`); racional: ambiente de estudo, atenção no
  conteúdo. Em "Fluxo Spec Kit", citar a etapa `/speckit-design` após `/speckit-plan` quando
  houver escopo de Frontend. Bump MINOR (1.2.0 → 1.3.0), `Last Amended` 2026-12-20.
- [ ] **Step 2: Verificar** que o relatório de sincronização da skill não aponta templates
  pendentes e que `grep -n "1.3.0" .specify/memory/constitution.md` acha a linha de versão.
- [ ] **Step 3:** `git status`.

### Task 4: Reescrever a skill `frontend-design`

**Files:**
- Modify: `Frontend/.claude/skills/frontend-design/SKILL.md` (manter `LICENSE.txt`)

- [ ] **Step 1: Frontmatter**: `name: frontend-design`; `description` em uma frase dizendo
  que deve ser usada sempre que criar/editar/atualizar telas ou componentes do `Frontend/`
  do EstudaKi (código ou Figma).
- [ ] **Step 2: Corpo** (português), nesta ordem:
  1. Ler `Frontend/docs/design-system.md` inteiro antes de qualquer decisão visual.
  2. Contexto: site educacional, ambiente de estudo, identidade única; home mais persuasiva.
  3. Svelte: carregar a skill `svelte:svelte-core-bestpractices` e usar o MCP do Svelte
     (`get-documentation`, `svelte-autofixer` em todo componente novo/alterado); runes do
     Svelte 5 e chamadas à API só no servidor (constituição).
  4. Reutilizar `lib/components/shared`; Flowbite só por baixo.
  5. Processo mantido da versão atual: planejar → revisar contra o brief e o design system →
     construir → autocrítica com screenshot; qualidade mínima (mobile, foco, reduced motion,
     contraste).
  6. Se existir `specs/<feature>/design.md` `Aprovado`, o frame do Figma é a referência
     visual e prevalece sobre preferências próprias; desvios vão para "Desvios".
  Remover: incentivo a estéticas novas/distintas, lista de "tells" de IA que não se aplica,
  escolha livre de tipografia.
- [ ] **Step 3: Verificar** `grep -c "design-system.md" Frontend/.claude/skills/frontend-design/SKILL.md` ≥ 1 e
  `grep -ci "distinct\|distint" ...` = 0.
- [ ] **Step 4:** `git status`.

### Task 5: Plugin oficial do Svelte no projeto

**Files:**
- Create: `.claude/settings.json`

- [ ] **Step 1: Conteúdo exato**:

```json
{
	"extraKnownMarketplaces": {
		"svelte": { "source": { "source": "github", "repo": "sveltejs/ai-tools" } }
	},
	"enabledPlugins": { "svelte@svelte": true }
}
```

- [ ] **Step 2: Verificar** `node -e "JSON.parse(require('fs').readFileSync('.claude/settings.json','utf8'))"`
  sem erro. Avisar o usuário: ao reabrir o projeto o Claude Code pede para confiar no
  workspace e instala o plugin; o LSP do plugin usa `svelteserver` (pacote
  `svelte-language-server`), opcional.
- [ ] **Step 3:** `git status`.

### Task 6: Skill `speckit-design`

**Files:**
- Create: `.claude/skills/speckit-design/SKILL.md`

**Interfaces:**
- Produces: `specs/<NNN>-<slug>/design.md` no modelo da spec, com status exatamente
  `Rascunho`, `Aprovado (AAAA-MM-DD)` ou `Validado (AAAA-MM-DD)` na linha `**Status**:`;
  tabela `Telas` com colunas `Rota | Frame (design) | Frame (implementado) | Arquivos do
  Frontend`; página Figma `<branch> (<data>) — design`; frames `<rota> — <descrição>`
  (+ ` · mobile` / ` · desktop`, + estado quando houver: ` · vazio`, ` · erro`,
  ` · carregando`).

- [ ] **Step 1: Frontmatter** no padrão das skills speckit (`name: "speckit-design"`,
  `description`, `argument-hint: "[#N] [orientação]"`, `user-invocable: true`,
  `disable-model-invocation: false`).
- [ ] **Step 2: Corpo**, passos:
  1. Resolução de feature: `#N` conforme `CLAUDE.md` ("Demais comandos com `#<N>`"); sem
     `#N`, `.specify/feature.json`.
  2. Ler `spec.md` e `plan.md`; montar a lista de rotas/componentes do `Frontend/` com
     mudança visual. Vazia → imprimir "Sem mudança visual no Frontend — etapa de design
     dispensada." e terminar sem criar arquivos.
  3. Ler `Frontend/docs/design-system.md` e a skill
     `Frontend/.claude/skills/frontend-design/SKILL.md`; carregar `figma:figma-use`.
  4. Figma: `create_session`; usar componentes/variáveis da página "Design System"; para
     rota existente, duplicar o frame mais recente dela nas páginas de histórico como base;
     desenhar mobile e desktop, estados exigidos pela spec, nos temas claro e escuro.
  5. Aplicar o `Checklist de revisão` do design system aos frames; corrigir antes de mostrar.
  6. Escrever `design.md` (`Rascunho`, links `node-id` de cada frame, decisões de design).
  7. Pedir validação ao usuário com os links; aplicar pedidos de ajuste e repetir.
  8. Ao "aprovado": reler os frames (`get_screenshot`), atualizar decisões se o usuário
     editou, status `Aprovado (data)`, `save_file_version` título `<branch> — design
     aprovado`, comentar na issue (`gh issue comment <N>`) com o link da página.
- [ ] **Step 3: Verificar** a dispensa sem trocar de branch: copiar `.specify/feature.json`
  para o scratchpad, criar `specs/999-teste-design/` com `spec.md`/`plan.md` mínimos só de
  backend, apontar `.specify/feature.json` para ela, rodar `/speckit-design` (sem `#N`) e
  conferir a mensagem de dispensa e que `specs/999-teste-design/design.md` não existe.
  Restaurar o `feature.json` e apagar a pasta. (Não usar `#N` de outra issue: o fluxo do
  `CLAUDE.md` trocaria de branch com a árvore suja.)
- [ ] **Step 4:** `git status`.

### Task 7: Skill `speckit-design-gate`

**Files:**
- Create: `.claude/skills/speckit-design-gate/SKILL.md`

**Interfaces:**
- Consumes: `design.md` da Task 6 (linha `**Status**:` e tabela `Telas`).

- [ ] **Step 1: Frontmatter** no padrão das skills speckit, `user-invocable: true` (permite
  rodar à mão para depurar).
- [ ] **Step 2: Corpo**:
  1. Resolver a feature (`.specify/feature.json`).
  2. Determinar escopo de Frontend em `plan.md`/`tasks.md` (arquivos sob `Frontend/`). Sem
     escopo → terminar em silêncio (uma linha: "Sem escopo de Frontend — portão liberado.").
  3. `design.md` ausente ou status ≠ `Aprovado`/`Validado` → PARAR o implement com:
     "Esta feature altera o Frontend e o design ainda não foi aprovado. Rode
     `/speckit-design` e aprove os frames antes de implementar." Não executar nenhuma tarefa.
  4. Aprovado → instruir a sessão para o restante do implement: antes de cada tarefa que
     toca arquivo listado em "Arquivos do Frontend", carregar `figma:figma-design-to-code`
     (uma vez) e `frontend-design`, chamar `get_design_context` + `get_screenshot` do frame
     da rota (sempre o estado atual do Figma); o frame é a referência; desvio necessário →
     linha em "Desvios" do `design.md` com motivo.
- [ ] **Step 3: Verificar** os três ramos à mão numa pasta temporária `specs/999-teste-gate/`
  (mesmo procedimento de `feature.json` da Task 6; restaurar e apagar depois): sem `Frontend/` no plano → libera; com `Frontend/` e `design.md`
  `Rascunho` → para com a mensagem; com `Aprovado` → imprime as instruções.
- [ ] **Step 4:** remover `specs/999-teste-gate/`; `git status`.

### Task 8: Skill `speckit-design-validate`

**Files:**
- Create: `.claude/skills/speckit-design-validate/SKILL.md`

- [ ] **Step 1: Frontmatter** (`argument-hint: "[#N]"`).
- [ ] **Step 2: Corpo**:
  1. Resolver feature; sem `design.md` ou sem escopo → "Validação de design dispensada."
  2. Rodar o fluxo de captura do `CLAUDE.md` (seção Figma, passos 1–4), colocando cada
     captura na página de design da feature, ao lado do frame aprovado, nomeada
     `<rota> — implementado · mobile|desktop`; preencher a coluna "Frame (implementado)".
  3. Comparar design × implementado (screenshots + nós): layout, textos, cores, espaçamento,
     estados, tema escuro; aplicar o `Checklist de revisão`.
  4. Escrever a seção "Validação" (lista de diferenças com severidade: corrigir / aceitar).
  5. Pedir validação do usuário; diferenças a corrigir → corrigir código, recapturar.
  6. Aceito → status `Validado (data)`, `save_file_version` `<branch> — implementado`.
  7. Sempre ao final: remover o `capture.js` do `app.html` e parar só os servidores que a
     skill iniciou.
- [ ] **Step 3: Verificar** a dispensa com uma pasta temporária só de backend (procedimento
  da Task 6) e que `git diff Frontend/src/app.html` fica vazio ao término.
- [ ] **Step 4:** `git status`.

### Task 9: Hooks e `CLAUDE.md`

**Files:**
- Create: `.specify/extensions.yml` (conteúdo da spec, seção 4)
- Modify: `CLAUDE.md` (seção "Figma" e "Demais etapas")

- [ ] **Step 1: Criar `extensions.yml`** exatamente como na spec (`after_plan`
  → `speckit.design`, `before_implement` → `speckit.design.gate`, `after_implement` →
  `speckit.design.validate`, todos `optional: false`, `extension: figma-design`).
- [ ] **Step 2: Verificar YAML**:
  `python -c "import yaml,sys;d=yaml.safe_load(open('.specify/extensions.yml'));print(sorted(d['hooks']))"`
  → `['after_implement', 'after_plan', 'before_implement']`.
- [ ] **Step 3: `CLAUDE.md`**: na seção Figma, antes do passo a passo de captura, descrever
  o ciclo (design → aprovação → implement com portão → validação), o `design.md`, a regra
  "PR com mudança visual no Frontend exige `design.md` `Validado`" e o ponteiro para
  `Frontend/docs/design-system.md`; renomear o passo a passo para "Captura (usada pela
  validação)". Em "Demais etapas": `/speckit-design` roda após o plano quando há escopo de
  Frontend. Manter as alterações não commitadas que já existem no arquivo.
- [ ] **Step 4: Verificar** que `CLAUDE.md` não contradiz a constituição nova (ler a seção
  X e o fluxo Spec Kit lado a lado).
- [ ] **Step 5:** `git status`.

### Task 10: Página "Design System" no Figma

**Files:** nenhum no repo (Figma `ALRKyASuq9JaqbPCQr4DhB`).

- [ ] **Step 1:** carregar `figma:figma-generate-library` e `figma:figma-use`;
  `create_session`.
- [ ] **Step 2: Variáveis**: coleção "EstudaKi" com modos Claro/Escuro espelhando todos os
  tokens de cor do `layout.css` final (Task 1); variáveis numéricas de raio e espaçamento.
- [ ] **Step 3: Componentes base** com variantes e variáveis ligadas: Botão (primário,
  secundário, fantasma; padrão/hover/foco/desabilitado), Campo de texto, Select, Modal,
  Card, Tag/Chip, Alternativa de questão (neutra/selecionada/correta/incorreta), Skeleton,
  Estado vazio, Mensagem de erro. Texto em "Inter". Visual igual aos componentes de
  `lib/components/shared` com os tokens novos.
- [ ] **Step 4: Verificar** com `get_screenshot` cada componente nos dois modos e o
  contraste do foco/feedback; corrigir.
- [ ] **Step 5:** `save_file_version` título `design-system — fundação` e descrição das
  variáveis/componentes; informar o link ao usuário.

### Task 11: Verificação final

- [ ] **Step 1:** Frontend: `npm run check`, `npm run lint`, `npm test`, `npm run build`
  em `Frontend/` — passando.
- [ ] **Step 2:** `git status` mostra só os arquivos deste plano (+ o que já estava sujo
  antes: `CLAUDE.md`, `.vscode/`, `specs/042-*`); `git diff Frontend/src/app.html` vazio.
- [ ] **Step 3:** Relatar ao usuário o que foi feito, o que verificar no Figma e lembrar que
  nada foi commitado.
