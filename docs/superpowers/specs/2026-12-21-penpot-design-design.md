# Troca do Figma pelo Penpot no ciclo de design — design

**Data**: 2026-12-21
**Substitui**: o uso do Figma definido em `2026-12-20-figma-design-gate-design.md` (o ciclo
design → aprovação → implement → validação continua; muda a ferramenta e a organização dos
arquivos).

## Intenção

O ciclo de design criado em 20/12 depende do MCP do Figma, e o limite de chamadas do plano
Starter travou o trabalho no primeiro dia. O usuário não vai mais usar o Figma. O Penpot
(nuvem, `design.penpot.app`) não limita chamadas de MCP em nenhum plano e é gratuito.

Além da troca de ferramenta, o usuário quer **versionamento por issue**: uma raiz com o design
atual do site, uma cópia por issue em andamento e, quando a issue é mesclada, o design dela
passa para a raiz.

## Objetivos

- Ciclo de design (`/speckit-design`, portão, `/speckit-design-validate`) funcionando com o
  Penpot no lugar do Figma, sem mudar as regras do ciclo (status do `design.md`, aprovação
  antes do implement, validação antes do PR).
- Organização no Penpot (time "Estudaki"):

  ```
  Projeto "Raiz"
  ├── EstudaKi — Design System   biblioteca compartilhada: tokens (temas Claro/Escuro) e componentes
  └── EstudaKi — Site            todas as telas como estão na main
  Projeto "Em andamento"
  └── #<N> — <slug>               cópia do Site, uma por issue (ou <branch> em ajuste avulso)
  Projeto "Concluídas"
  └── #<N> — <slug>               arquivos de issues já promovidas (histórico)
  ```

- Promoção automática para a raiz: ao começar uma issue nova, o `/speckit-design` consulta o
  GitHub, promove o design das features já mescladas e só então duplica a raiz.
- Raiz completa desde o início: todas as rotas do site público recriadas antes de liberar o
  fluxo.
- Nenhuma referência ao Figma nas regras do projeto.

## Não-objetivos

- Backoffice (continua fora do ciclo).
- Migrar o histórico de telas do Figma (o arquivo fica lá como arquivo morto).
- Penpot hospedado localmente (Docker): decidido pela nuvem.
- Design versionado dentro do repositório (o Penpot guarda no servidor; o histórico é o do
  próprio Penpot e os registros em `design.md`).
- Merge automático de duas issues que mexem na mesma tela: a segunda é refeita sobre a raiz
  atualizada.

## Anti-objetivos

- Uma cópia por issue nascer de uma raiz desatualizada.
- A raiz representar algo diferente do que está na `main`.
- Restos do Figma (links, nomes de ferramenta, `capture.js`, `figmacapture`) nas skills,
  `CLAUDE.md`, constituição ou design system.
- Implementar UI sem design aprovado (regra que já existia).

## Restrições

- **MCP local obrigatório**: o servidor `npx -y @penpot/mcp@stable` roda na máquina (portas
  4400 plugin, 4401 HTTP, 4402 WebSocket), e o Claude Code se conecta em
  `http://localhost:4401/mcp`. O MCP remoto do Penpot não serve porque não importa imagens do
  disco (`import_image`), e a validação depende disso.
- **Aba do navegador aberta**: o MCP fala com o Penpot por um plugin
  (`http://localhost:4400/manifest.json`) que roda dentro da aba do arquivo. A aba MUST ficar
  aberta e acordada (Chrome: "Always keep these sites active" para `design.penpot.app`); cada
  arquivo precisa de "MCP → Connect". O Chrome pode bloquear `localhost` vindo de
  `design.penpot.app`: liberar o acesso à rede local (ou usar Firefox).
- **Ferramentas do MCP**: `execute_code` (API de plugins do Penpot), `high_level_overview`,
  `penpot_api_info`, `export_shape`, `import_image`. Toda escrita é por código.
- **Sem captura editável**: não há equivalente ao `capture.js` do Figma. A captura do site é
  screenshot importado como imagem.
- **Fonte**: Penpot tem Inter (Google Fonts); o site usa "Inter Variable". Nos designs, Inter.

## Abordagens consideradas

Ferramenta:

- **Penpot nuvem + MCP local** (escolhida pelo usuário): grátis, MCP ilimitado, sem servidor
  para manter; o MCP local habilita `import_image` para a validação.
- Penpot local (Docker): tudo na máquina, mas exige manter Penpot, PostgreSQL e backups, e não
  versiona no repositório.
- Pencil (pen.dev): `.pen` em JSON no repositório e captura pelo navegador embutido, mas o
  plano grátis limita a 5 dias/mês com agente (Pro: US$ 16/mês).

Quando promover para a raiz:

- **No início do `/speckit-design` de uma issue nova** (escolhida pelo usuário): consulta o
  GitHub e promove o que já foi mesclado antes de duplicar a raiz. Não depende de lembrar.
- Comando próprio após o merge: depende de lembrar de rodar.
- Na abertura do PR: a raiz ganharia um design que ainda pode mudar ou nem ser mesclado.

Como a raiz começa:

- **Tudo de uma vez** (escolhida pelo usuário): todas as rotas antes de liberar o fluxo.
- Sob demanda, rota a rota, na primeira issue que a tocasse.

Como criar as telas da raiz:

- **Recriar pelo código com a captura como gabarito** (escolhida pelo usuário): telas
  editáveis e ligadas à biblioteca, conferidas contra um screenshot do site real; testa o
  fluxo de captura que a validação usa.
- Recriar só pelo código: sem referência visual, erros passam.
- Só screenshots: não editáveis, não servem de base para cópias.

## Design

### 1. Configuração (uma vez)

- Usuário: conta em `design.penpot.app`, time "Estudaki" e projetos "Raiz", "Em andamento" e
  "Concluídas" (já criados em 2026-12-21); Chrome com o site sempre ativo.
- Projeto: `claude mcp add penpot -s project -t http http://localhost:4401/mcp`, gravado em
  `.mcp.json` e versionado (só aponta para `localhost`, sem segredo; decisão do agente), e
  documentação de como subir o servidor e conectar o plugin, no `CLAUDE.md`.
- O conector do Figma no claude.ai é do usuário; ele remove se quiser.

### 2. Biblioteca "EstudaKi — Design System"

- Tokens recriados a partir de `Frontend/src/routes/layout.css` (a fonte de verdade),
  com os nomes do código sem `--`: cores, `radius-control`, `radius-card`, `radius-pill`,
  `type-*`, `shadow-float`. Isso já aplica as pendências de 20/12 (raios renomeados,
  `warning` `#7a4f00`, `warning-soft` `#e0d8c7`).
- Cores em dois conjuntos de tokens ("Cor/Claro", "Cor/Escuro") e dois temas ("Claro",
  "Escuro") que ativam cada um; raios, tipografia e sombra num conjunto "Base" ativo nos dois.
  Acaba a gambiarra das coleções duplicadas do Figma.
- Componentes: os de `src/lib/components/shared` (`TextField`, `CustomSelect`,
  `SearchableSelect`, `Modal`) e os padrões repetidos (botão primário/secundário, AppBar,
  Footer, card de questão, alternativa com estados), ligados aos tokens.
- Publicada como biblioteca compartilhada e usada pelo "Site".

### 3. Arquivo "EstudaKi — Site" (raiz)

- Uma página por rota: `/`, `/about`, `/contact`, `/questions`, `/questions/[id]`.
- Em cada página, boards mobile (390px) e desktop (1440px), temas claro e escuro, e os estados
  que a rota tem no código (vazio, erro, carregando; em `/questions/[id]` também alternativa
  selecionada, correta e incorreta; em `/contact` erro de campo e sucesso).
- Nome dos boards: `<rota> — <descrição> · mobile|desktop[ · escuro][ · <estado>]`.
- A raiz representa **o código da main como está**, inclusive a "Dívida conhecida" do design
  system; corrigir a dívida é trabalho das features, pelo ciclo normal.
- Processo por rota: subir API e Frontend, capturar a rota (mesmo procedimento da validação,
  seção 6), importar a captura como camada de referência ao lado do board, recriar o board
  pelo `.svelte` + design system usando a biblioteca, comparar e remover a referência.
- Ao terminar: versão nomeada "Raiz inicial".

### 4. `/speckit-design` (reescrito)

Mesma estrutura e mesmas regras de status de hoje, com estes passos novos:

1. **Promover pendências** (antes de qualquer cópia): para cada `specs/*/design.md` e
   `specs/adhoc/*/design.md` da `main` com status `Validado`, descobrir o PR pela linha
   `**Branch**:` (`gh pr list --state merged --head <branch> --json number,mergedAt`). Mesclado
   → promover:
   - levar para o "Site" as telas alteradas (as da tabela `Telas`): o agente recria pelo
     MCP a partir do arquivo da issue e mostra ao usuário lado a lado; se não ficar fiel,
     indica quais boards o usuário copia com Ctrl+C/Ctrl+V entre os arquivos;
   - componentes e tokens novos já estão na biblioteca (ver passo 3), então só telas sobem;
   - versão nomeada no "Site": `#<N> — merge` (ou `<branch> — merge`);
   - arquivo da issue movido para "Concluídas";
   - status do `design.md` → `Promovido (AAAA-MM-DD)`, gravado na branch atual (única
     exceção à regra de não gravar na pasta de outra feature).
   Não mesclado (aberto ou fechado sem merge) → nada a fazer.
2. **Cópia da issue**: duplicar o "Site" para "Em andamento" com o nome `#<N> — <slug>` (ou
   `<branch>` em ajuste avulso). Se já existir para esta issue, reutilizar.
3. **Desenhar** na cópia: alterar só os boards das rotas afetadas; rota nova vira página nova.
   Componentes ou tokens novos vão para a biblioteca (que todos os arquivos usam), registrados
   em "Decisões de design".
4. **Revisar** com `export_shape` (PNG) de cada board e o checklist do design system.
5. **Registrar** no `design.md`: linhas `**Status**:`, `**Branch**:`, `**Penpot**:` (link do
   arquivo da issue); tabela `Telas` com links dos boards.
6. **Aprovação**: reler os boards (o usuário pode ter editado), status `Aprovado`, versão
   nomeada `<branch> — design aprovado` no arquivo da issue, comentário na issue.

### 5. Portão (`speckit-design-gate`)

Mesmas regras. Status que liberam: `Aprovado`, `Validado`, `Promovido`. A referência visual
de cada tarefa de UI passa a ser: `high_level_overview`/`execute_code` para ler a estrutura
do board e `export_shape` para a imagem, sempre lidos na hora.

### 6. Validação (`speckit-design-validate`)

- Captura: subir API e Frontend como hoje; script temporário de tema no `app.html` (o mesmo de
  hoje, sem o `capture.js`); screenshot de página inteira com o Chrome sem janela, por rota,
  largura (390 e 1440) e tema (`?tema=claro|escuro`), salvo no scratchpad.
- Importar cada captura com `import_image` no arquivo da issue, ao lado do board aprovado,
  nomeada `<rota> — implementado · mobile|desktop[ · escuro][ · <estado>]`.
- Comparar por imagem (`export_shape` do board × captura) e pelo checklist; registrar na
  tabela "Validação" como hoje.
- Validado: status `Validado`, versão nomeada `<branch> — implementado`.
- Remover o script do `app.html` (portão `git diff Frontend/src/app.html` vazio continua).

### 7. Documentos e regras

- Constituição, princípio X: "design no Penpot (time Estudaki: biblioteca 'EstudaKi — Design
  System' e arquivo 'EstudaKi — Site', cópia por issue)"; PR com mudança visual MUST ter
  `design.md` `Validado` (ou `Promovido`/`Dispensado`). Emenda MINOR → 1.4.0, com o relatório
  de impacto no topo.
- `CLAUDE.md`: seção "Frontend: design system e Penpot" (organização, ciclo com promoção,
  como subir o MCP e conectar o plugin) e "Captura" reescrita para screenshots; o portão do
  Frontend troca `git grep -nE "figmacapture|capture\.js"` por
  `git grep -n "get('tema')" -- Frontend/src` sem resultado (o script de tema é o único
  temporário que sobra; decisão do agente).
- `Frontend/docs/design-system.md`: troca o parágrafo do Figma pelo do Penpot (conjuntos e
  temas de tokens); "frames" vira "boards"; "Inter no Figma" vira "Inter no Penpot".
- Skill `frontend-design`: referência visual lida do Penpot.
- `.specify/extensions.yml`: extensão `penpot-design`, descrições sem Figma.
- Specs/planos de 20/12 em `docs/superpowers/`: mantidos como histórico, com uma linha no topo
  apontando para este documento.
- Memórias: `figma-integration` substituída por uma de Penpot; `design-gate-handoff`
  atualizada; `frontend-design-rules` sem Figma.

### 8. Onde fica o trabalho

Na branch local `feat/etapa-design-figma` (sem push), em commits novos sobre `f75bb25`. O
Figma nunca chega à `main`. O nome da branch fica (mudar é decisão do usuário ao abrir o PR).

## Deixado para quem implementa

- Confirmar com `penpot_api_info` o que a API de plugins cobre: criar/aplicar tokens e temas,
  duplicar arquivos, mover entre projetos, salvar versão nomeada, conectar dois arquivos ao
  mesmo tempo. O que não der por MCP vira passo pedido ao usuário na skill (ex.: "duplique o
  Site para Em andamento com o nome X"), com instrução curta. Para tokens, alternativa:
  gerar um JSON de tokens a partir do `layout.css` e o usuário importa no painel de tokens.
- Formato exato dos links do Penpot (arquivo e board) a gravar no `design.md`.
- Comando do Chrome sem janela para screenshot de página inteira na largura certa (ou outra
  ferramenta já disponível), e onde o Chrome está instalado.
- Estados reproduzíveis localmente para a raiz (ex.: erro da API derrubando a API; vazio por
  filtro sem resultado).
