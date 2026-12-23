> Substituído pelo uso do Penpot: ver docs/superpowers/specs/2026-12-21-penpot-design-design.md.

# Etapa de design no Figma para o speckit — design

**Data**: 2026-12-20

## Intenção

Hoje o Figma "EstudaKi — Site" (`fileKey` `ALRKyASuq9JaqbPCQr4DhB`) é um espelho capturado
**depois** da implementação. A partir de agora ele passa a vir **antes**: quando uma feature
mexe no `Frontend/`, o agente desenha as telas no Figma, o usuário as valida e só então o
`/speckit-implement` codifica, seguindo os frames aprovados. No fim, uma etapa de validação
confere que o site implementado bate com o design.

## Objetivos

- Uma etapa de design (`/speckit-design`) que desenha no Figma as telas novas/alteradas da
  feature e registra isso em `specs/NNN-*/design.md`.
- Um portão antes do implement: feature com escopo de Frontend sem design `Aprovado` não
  é implementada.
- O implement usa os frames aprovados como referência visual obrigatória das tarefas de UI.
- Uma etapa de validação (`/speckit-design-validate`) que captura as páginas reais, as põe ao
  lado do design no Figma e lista as diferenças para o usuário validar.

## Não-objetivos

- Backoffice (o Figma espelha só o site público).
- Features sem mudança visual no `Frontend/`: todas as etapas novas se auto-dispensam.
- Design system/biblioteca de componentes no Figma.

## Anti-objetivos

- Implementar UI sem design aprovado pelo usuário.
- Editar as skills geradas pelo speckit (`.claude/skills/speckit-*`), que são sobrescritas
  em atualizações.
- Redesenhar a identidade visual do site a cada feature.

## Abordagens consideradas

- **A. Skills novas + ganchos em `.specify/extensions.yml`** (escolhida pelo usuário):
  sobrevive a atualizações do speckit e usa o mecanismo de hooks que todas as skills
  `speckit-*` já leem.
- B. Editar `speckit-plan`/`speckit-implement` diretamente: mais legível, mas perdido na
  próxima atualização do speckit.
- C. Apenas regras no `CLAUDE.md`: barato, sem portão real.

## Design

### Peças

1. **`.claude/skills/speckit-design/SKILL.md`** — `/speckit-design [#N] [orientação]`
   - Resolve a feature como os demais comandos (`#N` → `specs/NNN-*`, branch, issue), conforme
     o `CLAUDE.md`.
   - Lê `spec.md` e `plan.md`. Determina o escopo de Frontend: rotas/componentes de
     `Frontend/` criados ou alterados visualmente. Sem escopo → informa "sem mudança visual
     no Frontend, etapa dispensada" e termina (não cria `design.md`).
   - Carrega as skills `figma:figma-use` (obrigatória antes de `use_figma`) e
     `frontend-design` (como guia de qualidade; a identidade visual vem das páginas
     existentes, não de uma estética nova).
   - No Figma: cria a página `<branch> (<data>) — design`; para rotas existentes parte de uma
     cópia do frame mais recente da rota nas páginas de histórico; para rotas novas compõe a
     partir dos padrões das telas existentes (cores, tipografia "Inter", espaçamentos,
     componentes). Frames nomeados `<rota> — <descrição>` (ex.: `/questions — Lista de
     questões`), incluindo estados relevantes da spec (vazio, erro, carregando, mobile)
     quando a spec os exige.
   - Escreve `design.md` (modelo abaixo) com status `Rascunho` e pede validação ao usuário
     com os links dos frames.
   - Quando o usuário aprova (na conversa), relê os frames (podem ter sido ajustados por
     ele), atualiza o `design.md` para `Aprovado` com data, faz `save_file_version`
     (`<branch> — design aprovado`) e comenta na issue com o link da página.
   - Rodada de ajustes: pedidos de mudança do usuário são aplicados no Figma e o status
     continua `Rascunho`.

2. **`.claude/skills/speckit-design-gate/SKILL.md`** — portão (hook `before_implement`)
   - Sem escopo de Frontend na feature → passa em silêncio.
   - Com escopo e `design.md` ausente ou não `Aprovado` → interrompe o implement e sugere
     `/speckit-design`.
   - Com `Aprovado` → carrega o `design.md` no contexto e instrui: para cada tarefa que toca
     arquivo de `Frontend/`, antes de codificar, carregar `figma:figma-design-to-code` e
     chamar `get_design_context`/`get_screenshot` do frame da rota correspondente; o frame é
     a referência visual; divergência necessária (limitação técnica, acessibilidade) é
     registrada na seção "Desvios" do `design.md`, nunca silenciosa.

3. **`.claude/skills/speckit-design-validate/SKILL.md`** — `/speckit-design-validate [#N]`
   (hook `after_implement`, também invocável à mão)
   - Sem escopo de Frontend → dispensa.
   - Executa o fluxo de captura do `CLAUDE.md` (API + Frontend locais, script
     `capture.js` temporário, `generate_figma_design`, Chrome `--new-window`, troca da fonte
     "Inter Variable" → "Inter"), colocando cada captura na mesma página de design, ao lado do
     frame aprovado, nomeada `<rota> — implementado`.
   - Compara design × implementado (screenshots via `get_screenshot` e inspeção dos nós):
     layout, textos, cores, espaçamentos, estados. Escreve a seção "Validação" do
     `design.md` com a lista de diferenças.
   - Pede validação do usuário. Diferenças a corrigir → voltam como ajuste no código e nova
     captura. Aceito → status `Validado`, `save_file_version` (`<branch> — implementado`),
     remove o script do `app.html` e para os servidores que iniciou.

4. **`.specify/extensions.yml`**

   ```yaml
   hooks:
     after_plan:
       - extension: figma-design
         command: speckit.design
         optional: false
         description: Desenhar no Figma as telas do Frontend afetadas
     before_implement:
       - extension: figma-design
         command: speckit.design.gate
         optional: false
         description: Exigir design aprovado no Figma e carregá-lo como referência
     after_implement:
       - extension: figma-design
         command: speckit.design.validate
         optional: false
         description: Comparar o site implementado com o design no Figma
   ```

   Sem `condition` (as skills `speckit-*` pulam hooks com condição); cada skill decide
   sozinha se há escopo de Frontend.

5. **`CLAUDE.md`** — a seção "Figma" passa a descrever o ciclo design → aprovação →
   implement → validação; o passo a passo de captura continua lá (usado pela validação);
   PR com mudança visual no Frontend exige `design.md` `Validado`.

### Modelo do `design.md`

```markdown
# Design — <feature>

**Status**: Rascunho | Aprovado (AAAA-MM-DD) | Validado (AAAA-MM-DD)
**Figma**: <link da página>

## Telas

| Rota | Frame (design) | Frame (implementado) | Arquivos do Frontend |
|------|----------------|----------------------|----------------------|
| /questions | <link node-id> | — | src/routes/questions/+page.svelte |

## Decisões de design
## Desvios (registrados no implement)
## Validação
```

## Regras do Frontend (design system, UI e UX)

Definidas com o usuário em 2026-12-20, partindo do que já existe no código.

### Onde ficam

- **`Frontend/docs/design-system.md`**: documento único das regras abaixo (fonte de verdade
  em texto).
- **`Frontend/src/routes/layout.css`**: tokens. Ganha os que faltam: raios, sombras, escala
  tipográfica, `--danger`/`--warning` (claro e escuro); foco passa a usar o verde.
- **Figma**: página "Design System" no arquivo "EstudaKi — Site", com as mesmas variáveis
  (claro/escuro) e os componentes base (botão, campo, select, modal, card, tag, feedback de
  resposta, skeleton). As etapas de design compõem a partir dela.
- **Constituição**: novo princípio curto "Interface calma e consistente (Frontend)" que torna
  o `design-system.md` obrigatório (via `/speckit-constitution`, com bump de versão).
- **Skill `frontend-design`** (`Frontend/.claude/skills/`): reescrita como skill do EstudaKi,
  mesmo nome. Carrega o `design-system.md` e as boas práticas do Svelte sempre que o front for
  criado/alterado; mantém o processo útil (planejar, revisar contra o brief, autocrítica,
  qualidade mínima) e remove o incentivo a estéticas novas.
- **Plugin oficial do Svelte** (`sveltejs/ai-tools`: MCP + skill `svelte-core-bestpractices`)
  habilitado no `.claude/settings.json` do projeto.
- As skills `speckit-design`, `speckit-design-gate` e `speckit-design-validate` checam o
  trabalho contra o `design-system.md`.

### Regras

- **Princípio**: ambiente de estudo — interface calma, sem elementos que disputem atenção
  com o conteúdo. Identidade única; a home (`/`) é a página mais persuasiva, com a mesma
  paleta e os mesmos componentes.
- **Cor**: fundos e superfícies neutros como hoje (`--background`, `--surface`,
  `--surface-elevated`), fora da conta. Nos componentes com cor, **60-30-10**: 60% verde
  (`--primary`: ações principais, links, seleção, foco, acerto), 30% terracota
  (`--secondary`: ações secundárias, badges, destaques de seção), 10% lilás (`--tertiary`:
  acentos pontuais, no máximo um detalhe por tela). Erro e alerta usam `--danger` e
  `--warning`, nunca a terracota.
- **Feedback de resposta**: fundo levemente tingido (verde no acerto, `--danger` suave no
  erro) + ícone + rótulo "Correta"/"Incorreta"; sem animação chamativa.
- **Movimento**: só em resposta a ações (abrir, expandir, confirmar), transições curtas; nada
  se move sozinho; a home pode ter uma única entrada sutil; respeitar
  `prefers-reduced-motion`.
- **Tema**: claro e escuro, padrão segue o sistema, botão de troca; todo design é feito e
  validado nos dois.
- **Leitura (zona de estudo: `/questions`, `/questions/[id]`)**: texto base 17–18px,
  entrelinha ~1.6, coluna de até ~72 caracteres; sem colunas laterais competindo com o
  enunciado.
- **Tipografia**: só Inter; escala de poucos tamanhos; títulos 600–700; peso 800 e tamanhos
  grandes só no hero da home.
- **Forma**: raios 6px (campos, botões), 12px (cards, painéis), pílula (tags, chips);
  separação por borda e tom de superfície; sombra só em flutuantes (modal, menu, popover).
- **Layout**: mobile primeiro; o Figma tem frames mobile e desktop de cada tela.
- **Componentes**: os do projeto (`lib/components/shared`) são a regra; Flowbite só por
  baixo deles ou sem equivalente, sempre com os tokens do projeto.
- **Ícones e imagens**: livres, preferindo `flowbite-svelte-icons`.
- **Estados**: carregamento com skeleton no formato do conteúdo (sem spinner); vazio e erro
  com mensagem que explica e sugere o próximo passo; todo design no Figma inclui esses
  estados.
- **Acessibilidade**: WCAG 2.2 AA — contraste 4.5:1 no texto, foco visível, teclado, alvos
  de toque ≥ 44px, rótulos em formulários.
- **Textos**: tom próximo e encorajador, "você", frases curtas, sem gírias nem excesso de
  exclamações; demais regras de texto conforme a constituição.
- **Home**: destaca números reais do acervo (via API), as funções do site e a finalidade
  dele.

### Fora deste trabalho

Adequar as telas existentes às regras (raios, sombras, foco, pesos de título, home) é
trabalho de features próprias, via o novo ciclo de design. Aqui só o foco e os tokens novos
mudam no `layout.css`; o restante das divergências fica listado no `design-system.md` como
dívida conhecida.

## Restrições

- `use_figma` só após carregar `figma:figma-use`; `get_design_context` só após
  `figma:figma-design-to-code`.
- `create_session` com o `fileKey` antes das ferramentas de arquivo (instrução do MCP).
- O script `capture.js` MUST NOT ser commitado.
- Fonte "Inter" no Figma (a "Inter Variable" do site não existe lá).

## Decisões do agente (revisar)

- Portão como terceira skill (`speckit-design-gate`): hooks não recebem argumentos, então o
  `speckit-design` não teria como saber que está rodando como portão.
- O design é disparado em `after_plan` (o plano já diz quais rotas/arquivos mudam).
- Aprovação registrada pela conversa ("aprovado"), não por comentário no Figma.
- `tasks.md` não muda: a ligação tarefa → frame é feita pelo portão via coluna
  "Arquivos do Frontend" do `design.md`.
- A skill `frontend-design` (ainda não commitada) é commitada já reescrita.
- Adequar as telas atuais às regras fica fora deste trabalho (ver "Fora deste trabalho").
- Os valores exatos dos tokens novos (`--danger`, `--warning`, escala tipográfica) são
  propostos na implementação, conferidos para contraste AA nos dois temas.

## Deixado ao construtor

- Redação exata das skills, critérios de comparação na validação e mensagens ao usuário.
