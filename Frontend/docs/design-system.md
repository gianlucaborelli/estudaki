# Design system do EstudaKi (site público)

Regras de design system, UI e UX do `Frontend/`. São obrigatórias: a constituição (princípio
X) exige que toda mudança visual as siga. No Penpot, a biblioteca "EstudaKi — Design System"
(projeto "Raiz", time "Estudaki") espelha estes tokens e componentes, com os nomes do
`layout.css` sem `--`: cores nos conjuntos "Cor/Claro" e "Cor/Escuro", ativados pelos temas
"Claro" e "Escuro" (grupo "Tema"); raios, tipografia e sombra no conjunto "Base", ativo nos
dois temas. Componentes e telas aplicam os tokens; trocar o tema troca as cores.

As palavras MUST, SHOULD e MAY seguem o sentido da constituição.

## Princípio

O EstudaKi é um ambiente de estudo. A interface MUST ser calma e MUST NOT disputar atenção
com o conteúdo (enunciados, alternativas, explicações).

- O site tem **uma identidade única**. A home (`/`) é a página mais persuasiva, mas usa a mesma
  paleta, tipografia e componentes do resto do site.
- Zonas do site:
  - **Zona de estudo**: `/questions`, `/questions/[id]` — calma máxima, foco na leitura.
  - **Zona institucional/comercial**: `/`, `/about`, `/contact`.

## Cor

- Fundos e superfícies são neutros e ficam **fora** da regra de proporção: `--background`,
  `--surface`, `--surface-elevated`, `--border`, `--text`, `--text-muted`.
- Nos **componentes com cor**, vale a regra **60-30-10**:
  - **60% verde** (`--primary`): ações principais, links, seleção, acerto.
  - **30% terracota** (`--secondary`): ações secundárias, badges, destaques de seção.
  - **10% lilás** (`--tertiary`): acentos pontuais — no máximo um detalhe por tela.
- Erro e alerta MUST usar `--danger`/`--danger-soft` e `--warning`/`--warning-soft`. A
  terracota MUST NOT sinalizar erro (ela é cor de uso comum e o significado se perderia).
- Áreas grandes com cor saturada MUST NOT ser usadas. Tons de cor em áreas grandes, quando
  necessários, SHOULD ser misturas suaves (`color-mix` ≤ 16%) com a superfície.
- Cores MUST vir dos tokens; hex soltos em componentes MUST NOT ser introduzidos.

## Tipografia

- Uma família: **Inter** (`Inter Variable` no site, `Inter` no Penpot).
- Escala: `--type-sm` (14px), `--type-body` (17px), `--type-lg` (20px), `--type-xl` (24px),
  `--type-2xl` (32px). Tamanhos fora da escala MAY aparecer apenas no hero da home.
- Títulos com peso 600–700. Peso 800 e tamanhos grandes (`clamp` acima de `--type-2xl`) só no
  hero da home.
- Ênfase por peso ou cor de texto, sem destacar palavra isolada com cor de acento em títulos.

## Forma

- Raios: `--radius-control` (6px) em campos e botões, `--radius-card` (12px) em cards e painéis,
  `--radius-pill` em tags e chips. Outros valores MUST NOT ser introduzidos.
- Separação de blocos por borda (`--border`) e tom de superfície.
- Sombra (`--shadow-float`) só em elementos flutuantes: modal, menu, popover, dropdown.

## Layout e leitura

- **Mobile primeiro**: toda tela é pensada no celular e expandida para desktop. O Penpot MUST
  ter boards mobile (390px) e desktop (1440px) de cada tela.
- Container máximo de 1440px (`.page-container`).
- Zona de estudo:
  - texto de enunciado e alternativas em `--type-body` (17px) ou maior, entrelinha
    `--type-leading` (1.6);
  - coluna de leitura de até `--measure` (72 caracteres);
  - nada de colunas laterais competindo com o enunciado (filtros, anúncios, recomendações)
    na mesma faixa de leitura.
- Alvos de toque com no mínimo 44×44px.

## Movimento

- Movimento só em resposta a uma ação do usuário (abrir, expandir, confirmar, trocar de
  estado), com transições curtas (150–250ms).
- Nada se move sozinho. Exceção: a home MAY ter uma única entrada sutil no carregamento.
- `prefers-reduced-motion: reduce` MUST desligar transições não essenciais.

## Tema

- Claro e escuro. O padrão MUST seguir a preferência do sistema; o botão de troca guarda a
  escolha do usuário.
- Todo token de cor MUST ter valor no `:root` e no `.dark`; todo design MUST ser feito e
  validado nos dois temas.

## Componentes

- Os componentes do projeto (`src/lib/components/shared`) são a regra: `TextField`,
  `CustomSelect`, `SearchableSelect`, `Modal`.
- Flowbite Svelte MAY ser usado por baixo de um componente do projeto ou quando não houver
  equivalente, sempre estilizado com os tokens.
- Um padrão que aparece em duas telas SHOULD virar componente compartilhado.

## Ícones e imagens

- Uso livre, preferindo `flowbite-svelte-icons`.
- Ícone sozinho como ação MUST ter rótulo acessível (`aria-label`).

## Estados

- **Carregando**: skeleton no formato do conteúdo. Spinner MUST NOT ser o padrão.
- **Vazio**: mensagem que explica e sugere o próximo passo (ex.: "Nenhuma questão com esses
  filtros." + ação "Limpar filtros").
- **Erro**: mensagem exibida pelo handler central (constituição, princípio IX) e uma ação de
  recuperação quando houver ("Tentar novamente"). Erros da API já chegam localizados; falha de
  rede usa a mensagem genérica do próprio site. Erro de validação aparece junto do campo.
- Todo design no Penpot MUST incluir os estados que a tela pode ter.

## Feedback de resposta

- Alternativa selecionada: fundo `--success-soft` e borda 2px em `--primary-active` (`--primary`
  não atinge 3:1 como borda).
- Correta: fundo `--success-soft`, borda `--primary`, ícone de confirmação e rótulo
  "Correta".
- Incorreta: fundo `--danger-soft`, borda `--danger`, ícone e rótulo "Incorreta".
- Sem animação chamativa; a mudança de estado MAY ter transição curta.
- Cor nunca é o único sinal: ícone + rótulo sempre presentes.

## Acessibilidade

WCAG 2.2 nível AA:

- Contraste de texto ≥ 4.5:1 (≥ 3:1 para texto ≥ 24px ou ≥ 19px em negrito), nos dois temas.
- Componentes de UI e indicador de foco ≥ 3:1 contra o entorno.
- Foco visível em todo elemento interativo, com `box-shadow: var(--focus-ring)` (ou
  `outline` equivalente em `--focus-color`).
- Navegação completa por teclado; ordem de foco segue a ordem visual.
- Formulários com `<label>` associado; erros de campo descritos em texto.

## Textos

- Tom próximo e encorajador: trata por "você", frases curtas, encoraja sem exagero
  ("Boa! Você acertou."). Sem gírias e sem excesso de exclamações.
- Textos de interface em português (`pt-BR`) e erros da API localizados no backend, conforme a
  constituição (princípio IX).

## Home

A `/` é a página comercial. Ela MUST destacar:

- os **números reais do acervo** (questões, bancas, disciplinas), vindos da API — números
  fixos no código MUST NOT ser usados;
- as **funções que o site oferece**;
- a **finalidade** do EstudaKi.

A chamada principal leva para `/questions`.

## Tokens

Definidos em `src/routes/layout.css`. Os nomes evitam o namespace do tema do Tailwind v4
(`--radius-*`, `--text-*`, `--leading-*`): um token com esse nome no `:root` mudaria as classes
`rounded-sm`, `text-xl` etc. usadas pelo Flowbite.

| Token                | Claro                           | Escuro      | Uso                                                 |
| -------------------- | ------------------------------- | ----------- | --------------------------------------------------- |
| `--background`       | `#e3e2da`                       | `#161816`   | fundo da página                                     |
| `--surface`          | `#f3f2ed`                       | `#202420`   | cards, painéis, campos                              |
| `--surface-elevated` | `#eae9e2`                       | `#292d29`   | superfície sobre superfície                         |
| `--text`             | `#252824`                       | `#c0c1c0`   | texto principal                                     |
| `--text-muted`       | `#62655f`                       | `#a8ada6`   | texto secundário                                    |
| `--border`           | `#cccbc4`                       | `#464946`   | bordas e divisórias                                 |
| `--primary`          | `#7da184`                       | `#7da184b3` | 60%: ações, links, seleção, acerto                  |
| `--primary-hover`    | `#6b8d72`                       | `#97b39cd6` | hover de ações principais                           |
| `--primary-active`   | `#58765e`                       | `#b2c9b6`   | ativo; cor de foco                                  |
| `--secondary`        | `#d16045`                       | `#d16145d2` | 30%: ações secundárias, badges                      |
| `--secondary-hover`  | `#b94e35`                       | `#e07962`   | hover                                               |
| `--secondary-active` | `#983d2a`                       | `#e79a88`   | ativo                                               |
| `--tertiary`         | `#9483dd`                       | `#9483ddc0` | 10%: acento pontual                                 |
| `--tertiary-hover`   | `#7f6cc9`                       | `#a397e2`   | hover                                               |
| `--danger`           | `#b3261e`                       | `#f2b8b5`   | texto/borda de erro                                 |
| `--danger-soft`      | `#ead5d0`                       | `#3d3935`   | fundo de erro / resposta incorreta                  |
| `--warning`          | `#7a4f00`                       | `#f0c36b`   | texto/borda de alerta                               |
| `--warning-soft`     | `#e0d8c7`                       | `#3d3a2b`   | fundo de alerta                                     |
| `--success-soft`     | `#dbe2d8`                       | `#344036`   | fundo de resposta correta                           |
| `--on-primary`       | `#252824`                       | `#161816`   | texto sobre fundo `--primary` (branco não passa AA) |
| `--focus-color`      | `--primary-active`              | idem        | cor do indicador de foco                            |
| `--focus-ring`       | `0 0 0 3px var(--focus-color)`  | idem        | foco visível                                        |
| `--radius-control`   | `6px`                           | —           | campos, botões                                      |
| `--radius-card`      | `12px`                          | —           | cards, painéis                                      |
| `--radius-pill`      | `999px`                         | —           | tags, chips                                         |
| `--shadow-float`     | `0 12px 32px rgb(0 0 0 / 0.14)` | —           | só flutuantes                                       |
| `--type-sm`          | `0.875rem`                      | —           | legendas, metadados                                 |
| `--type-body`        | `1.0625rem`                     | —           | texto corrido                                       |
| `--type-lg`          | `1.25rem`                       | —           | subtítulos                                          |
| `--type-xl`          | `1.5rem`                        | —           | títulos de seção                                    |
| `--type-2xl`         | `2rem`                          | —           | título de página                                    |
| `--type-leading`     | `1.6`                           | —           | entrelinha do texto corrido                         |
| `--measure`          | `72ch`                          | —           | largura máxima de leitura                           |

Limites de contraste verificados (WCAG AA):

- `--primary` puro tem 2.57:1 sobre `--surface` (claro): MUST NOT ser texto nem indicador de
  foco; serve como fundo (com `--on-primary`) e borda decorativa.
- `--primary-active` tem 4.49:1 sobre `--surface` (claro): serve para foco, bordas, ícones e
  texto grande (≥ 19px em negrito ou ≥ 24px), não para texto pequeno.
- Links: texto em `--text` com sublinhado em `--primary-active`.
- Branco sobre `--primary` (2.88:1) e `--text` sobre `--secondary` cheio (3.89:1) falham:
  botão primário usa `--on-primary`; botão secundário é contornado (borda `--secondary`,
  texto `--secondary-active`, 6.17:1).
- Rótulos "Correta"/"Incorreta" em `--text`; a cor fica no fundo, na borda e no ícone.
- Sobre fundos `*-soft`, texto em `--text` (`--text-muted` fica abaixo de 4.5:1 em
  `--success-soft`).

## Dívida conhecida

Divergências do código atual com estas regras (levantadas em 2026-12-20). Cada uma SHOULD
ser corrigida pela próxima feature que tocar o arquivo, passando pelo ciclo de design.

- **Verde do tema escuro não carrega texto**: no `.dark`, `--primary` é `#7da184b3`
  (translúcido); texto sobre ele fica em 3.69:1 (`--on-primary`) ou 2.68:1 (`--text`, uso
  atual em `AppBar.svelte:33` e `FilterSection.svelte:364`). Opções: `--primary` sólido
  `#7da184` no escuro (6.21:1 com `--on-primary`) ou fundo `--primary-hover` em botões
  (5.88:1). Decisão pendente do usuário.
- **Tema não segue o sistema**: `src/lib/components/layout/ThemeToggle.svelte:9` usa claro
  quando não há escolha salva.
- **Feedback de resposta fora da regra**: `src/lib/questions/components/QuestionRender.svelte`
  usa `--tertiary` para seleção/hover/foco (`.choice:hover`, `.choice-selected`,
  `.choice-option`, `outline` em `:focus-visible`) e `--secondary` para incorreta
  (`.choice-incorrect`). Deve usar `--primary`, `--danger`/`--danger-soft` e
  `--focus-ring`; falta ícone + rótulo "Correta"/"Incorreta".
- **Home estoura a largura no mobile**: em 390px a página chega a 594px por causa da
  grade de 3 colunas de `Categories.svelte`; a paginação de `/questions` também passa da
  tela (9 botões de 40px). No Penpot os boards mobile têm 390px e cortam o excesso.
- **Card do Flowbite fora dos tokens**: `Features.svelte` usa `<Card>` do Flowbite (branco
  no claro, `gray-800` no escuro), sem `--surface`/`--text`; no Penpot o card tem cor fixa
  branca e não acompanha o tema "Escuro".
- **Página "Sobre" provisória**: `routes/about/+page.svelte` mostra só "Teste".
- **Lilás acima de 10%**: uso extenso de `--tertiary` em `FilterSection.svelte`,
  `QuestionHeader.svelte`, `EmptyQuestionsState.svelte`, `Categories.svelte`,
  `Features.svelte`, `Modal.svelte:126` e nos degradês do `Hero.svelte:86,110`.
- **Raios fora da escala**: 3px (`ContentRender.svelte:340,348`), 0.25rem
  (`SearchableSelect.svelte:296`, `QuestionRender.svelte:173`), 0.375rem
  (`SearchableSelect.svelte:233,266`, `Pagination.svelte:84,106,128`,
  `QuestionRender.svelte:128`), 0.5rem (`CustomSelect`, `Modal`, `SearchableSelect`,
  `EmptyQuestionsState`, `FilterSection`, `QuestionHeader`), 11px (`Hero.svelte:136`,
  `QuestionIssueModal.svelte:178,203`, `contact/+page.svelte:185`), 20px
  (`Hero.svelte:179`, `Modal.svelte:89`, `contact/+page.svelte:163`).
- **Sombras fora de flutuantes**: `Categories.svelte:90`, `Hero.svelte:183`,
  `FilterSection.svelte:249`, `contact/+page.svelte:165` (as de `CustomSelect`,
  `SearchableSelect`, `Modal` e `QuestionHeader:426` são flutuantes e devem migrar para
  `--shadow-float`).
- **Peso 800 fora do hero**: `Categories.svelte:119`, `Features.svelte:74`,
  `Hero.svelte:209,299,326`, `How.svelte:75,120`, `Footer.svelte:67,99`,
  `Modal.svelte:106`, `contact/+page.svelte:144`.
- **Números fixos na home**: `Hero.svelte` mostra "1.248 questões" escrito no código.
- **Título com palavra destacada**: `Hero.svelte` destaca "Resolva." com `<span>`.

## Checklist de revisão

Aplicado pelas etapas `/speckit-design` (nos boards) e `/speckit-design-validate` (no site
implementado), e na revisão de PR.

- [ ] Fundos e superfícies neutros; componentes com cor seguem 60-30-10 (lilás ≤ 1 detalhe).
- [ ] Erro/alerta com `--danger`/`--warning`, nunca terracota.
- [ ] Só tokens: nenhuma cor, raio ou sombra solta.
- [ ] Raios da escala (6px / 12px / pílula); sombra só em flutuantes.
- [ ] Inter, escala de tamanhos, títulos 600–700 (800 só no hero da home).
- [ ] Zona de estudo: texto ≥ 17px, entrelinha 1.6, coluna ≤ 72 caracteres, sem colunas
      competindo.
- [ ] Boards/telas em mobile (390px) e desktop (1440px).
- [ ] Temas claro e escuro desenhados e conferidos.
- [ ] Estados de carregamento (skeleton), vazio e erro presentes, com próximo passo.
- [ ] Contraste AA nos dois temas; foco visível com `--focus-ring`; alvos ≥ 44px.
- [ ] Movimento só em resposta a ação; `prefers-reduced-motion` respeitado.
- [ ] Componentes compartilhados reutilizados; Flowbite só por baixo deles.
- [ ] Textos em português, tom próximo e encorajador.
- [ ] Home: números reais da API, funções e finalidade do site.
