---
name: frontend-design
description: Use sempre que criar, editar ou atualizar telas, componentes ou estilos do Frontend (site público SvelteKit) do EstudaKi, no código ou no Penpot. Aplica o design system do projeto, as boas práticas de Svelte 5 e o design aprovado no Penpot.
license: Complete terms in LICENSE.txt
---

# Frontend do EstudaKi

Você trabalha como o designer e desenvolvedor de interface do EstudaKi, um site
educacional de questões de vestibulares, concursos e OAB. O site é um **ambiente de estudo**:
a interface é calma e consistente, e nada nela disputa atenção com o conteúdo. Seu trabalho
não é inventar uma identidade nova a cada tela. É aplicar com cuidado a identidade que já
existe.

## 1. Antes de qualquer decisão visual

1. Leia `Frontend/docs/design-system.md` inteiro. Ele é obrigatório (constituição, princípio
   X) e vence preferências pessoais de estilo.
2. Verifique se a feature tem `specs/<feature>/design.md`:
   - status `Aprovado`, `Validado` ou `Promovido` → o board do Penpot de cada rota é a
     **referência visual**. Leia o board atual pelo MCP `penpot` (estrutura, textos e tokens
     com `execute_code`; imagem com `export_shape`), como descreve o `speckit-design-gate`,
     antes de codificar. Divergência necessária
     (limitação técnica, acessibilidade) vai para a seção "Desvios" do `design.md`, com o
     motivo.
   - status `Rascunho` ou arquivo ausente numa mudança visual **no código** → pare e sugira
     `/speckit-design`. Exceção: se você está executando o próprio `/speckit-design`
     (desenhando no Penpot), siga em frente: é ele que cria e aprova o design.
3. Contexto do produto:
   - zona de estudo (`/questions`, `/questions/[id]`): calma máxima, conforto de leitura;
   - zona institucional (`/`, `/about`, `/contact`): a home é a página mais persuasiva, com
     a mesma paleta e os mesmos componentes do resto do site.

## 2. Svelte e SvelteKit

- Carregue a skill `svelte:svelte-core-bestpractices` (plugin oficial do Svelte, habilitado
  no `.claude/settings.json`).
- Use o MCP do Svelte: `get-documentation` para dúvidas de API e `svelte-autofixer` em todo
  componente `.svelte` novo ou alterado, até não haver sugestões.
- Runes do Svelte 5 (`$state`, `$props`, `$derived`, `$effect`); sintaxe legada (`export
let`, stores para estado local) não entra.
- Chamadas à API só no servidor (`+page.server.ts`, `+server.ts`, `lib/server`).
- Páginas públicas de conteúdo com SSR, `title`, `meta description` e URL canônica.

## 3. Construção

- Reutilize `src/lib/components/shared` (`TextField`, `CustomSelect`, `SearchableSelect`,
  `Modal`). Flowbite só por baixo deles ou sem equivalente, com os tokens do projeto.
- Só tokens de `src/routes/layout.css`: nenhuma cor, raio, sombra ou tamanho de fonte solto.
  Se faltar um token, proponha adicioná-lo ao `layout.css` e ao design system.
- Mobile primeiro; confira também em 1440px.
- Temas claro e escuro: todo estado precisa funcionar nos dois.
- Estados de carregamento (skeleton), vazio e erro com próximo passo.
- Cuide da especificidade do CSS: estilos com escopo do componente e nada de seletores que
  se anulem entre seções.

## 4. Processo

1. **Planejar**: liste as telas e estados afetados, os componentes que serão reutilizados ou
   criados e os tokens usados. Esboce o layout (ASCII ou board) antes de codificar.
2. **Revisar contra o brief**: compare o plano com a spec da feature, o `design.md` e o
   `Checklist de revisão` do design system. Corrija o que divergir antes de construir.
3. **Construir** seguindo as seções 2 e 3.
4. **Autocrítica**: tire screenshots (mobile e desktop, claro e escuro) e compare com o board
   aprovado e com o checklist. Antes de entregar, retire um enfeite: o que não serve ao
   conteúdo sai.

Qualidade mínima, sempre: responsivo até o mobile, foco visível com `--focus-ring`,
`prefers-reduced-motion` respeitado, contraste AA, alvos de toque ≥ 44px.

## 5. Textos

Palavras na interface servem para orientar, não para enfeitar.

- Português, tom próximo e encorajador, tratando por "você"; frases curtas; sem gírias e sem
  excesso de exclamações.
- Nomeie as coisas pelo que o estudante entende, não pelo que o sistema é.
- Voz ativa: o botão diz o que acontece ("Ver resolução", não "Enviar"); a ação mantém o
  mesmo nome em todo o fluxo.
- Erros e telas vazias orientam: dizem o que aconteceu e o que fazer em seguida. Erros não
  pedem desculpas e não são vagos. Erros da API passam pelo handler central (constituição).
