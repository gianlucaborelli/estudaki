---
name: "speckit-design-validate"
description: "Compara o Frontend implementado com o design aprovado no Figma: captura as páginas, coloca lado a lado, lista diferenças e conduz a validação do usuário."
argument-hint: "[#N]"
compatibility: "Requires spec-kit project structure with .specify/ directory, the Figma MCP and Chrome"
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

Se o primeiro token for `#<N>`, `<N>` ou URL de issue, siga "Demais comandos com `#<N>`" do
`CLAUDE.md` antes do fluxo abaixo.

## Contexto

Roda como hook `after_implement` do `/speckit-implement` ou à mão. Fecha o ciclo do
princípio X da constituição: um PR com mudança visual no Frontend exige o `design.md` com
status `Validado`.

## Fluxo

1. **Feature**: rode `.specify/scripts/powershell/check-prerequisites.ps1 -Json -PathsOnly`
   e use `FEATURE_DIR`.
   - Sem `FEATURE_DIR/design.md`: imprima `Validação de design dispensada (sem design.md).`
     e termine.
   - Status `Dispensado`: imprima `Validação de design dispensada (design dispensado).` e
     termine.
   - Status `Rascunho`: avise que o design nunca foi aprovado e pare.
   - Status `Validado`: pergunte se é para validar de novo (houve mudança desde então).

2. **Capturar** seguindo a seção "Captura" do `CLAUDE.md` (subir API e Frontend, script
   `capture.js` temporário no `app.html`, `generate_figma_design`, Chrome `--new-window`,
   uma página por vez, troca de "Inter Variable" por "Inter"), com estas diferenças:
   - Destino: a página de design da feature (link "Figma" do `design.md`), não uma página
     nova.
   - Capture cada rota da tabela `Telas` em mobile (390px) e desktop (1440px), nos temas
     claro e escuro (passo "Tema e largura" da seção "Captura"), e os estados que o design
     desenhou quando for possível reproduzi-los localmente. O que não puder ser capturado
     (largura, estado) vai para a seção "Validação" como limitação, nunca omitido.
   - Posicione cada captura ao lado do frame de design correspondente e nomeie
     `<rota> — implementado · mobile|desktop[ · <estado>]`.
   - Preencha a coluna "Frame (implementado)" do `design.md`.

3. **Comparar** cada par design × implementado (`get_screenshot` dos dois e inspeção dos
   nós): estrutura e ordem dos blocos, textos, cores e tokens, tipografia, espaçamentos,
   raios, estados, tema escuro. Aplique também o `Checklist de revisão` de
   `Frontend/docs/design-system.md` ao implementado. Desvios já registrados em "Desvios" não
   contam como diferença.

4. **Registrar** na seção "Validação" do `design.md`:

   ```markdown
   ## Validação

   Capturado em <AAAA-MM-DD>.

   | Rota | Diferença | Severidade | Decisão |
   | ---- | --------- | ---------- | ------- |
   | /questions · mobile | Espaço entre filtros 24px no design, 16px no site | corrigir | — |
   ```

   Severidade: `corrigir` (quebra o design aprovado ou uma regra do design system) ou
   `aceitar?` (diferença menor, decisão do usuário). Sem diferenças: escreva
   `Sem diferenças.`

5. **Pedir validação**: antes de terminar a vez, remova os scripts temporários de
   `Frontend/src/app.html` e confira que `git diff Frontend/src/app.html` está vazio (recoloque
   ao recapturar). Mostre a tabela com os links dos pares e pergunte o que corrigir e o que
   aceitar. Termine a vez aqui.
   - Correções: ajuste o código (seguindo a skill `frontend-design`), rode os portões do
     Frontend, recapture só as rotas afetadas e atualize a tabela.
   - Diferença aceita: preencha "Decisão" com `aceita pelo usuário` e, se for permanente,
     mova para "Desvios".

6. **Validado** (quando o usuário aceitar tudo): status `Validado (<data de hoje>)`;
   `save_file_version` com título `<branch> — implementado` e descrição das telas.

7. **Sempre ao terminar a vez, a etapa ou ao ser interrompido**: remova o `capture.js` e o
   script de tema de
   `Frontend/src/app.html` (confira com `git diff Frontend/src/app.html`, que deve ficar
   vazio) e pare apenas os servidores que esta etapa iniciou.
