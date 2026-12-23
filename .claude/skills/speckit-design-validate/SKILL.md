---
name: "speckit-design-validate"
description: "Compara o Frontend implementado com o design aprovado no Penpot: captura as páginas, coloca ao lado dos boards, lista diferenças e conduz a validação do usuário."
argument-hint: "[#N]"
compatibility: "Requires spec-kit project structure with .specify/ directory, the local Penpot MCP (penpot) and Chrome"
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

Se o primeiro token for `#<N>`, `<N>` ou URL de issue, siga "Demais comandos com `#<N>`" do
`CLAUDE.md` antes do fluxo abaixo.

## Contexto

Roda como hook `after_implement` do `/speckit-implement` ou à mão. Fecha o ciclo do
princípio X da constituição: um PR com mudança visual no Frontend exige o `design.md` com
status `Validado`. A passagem do design para a raiz ("EstudaKi — Site") acontece depois do
merge, no próximo `/speckit-design`.

## Fluxo

1. **Feature**: rode `.specify/scripts/powershell/check-prerequisites.ps1 -Json -PathsOnly`
   e use `FEATURE_DIR`.
   - Sem `FEATURE_DIR/design.md`: imprima `Validação de design dispensada (sem design.md).`
     e termine.
   - Status `Dispensado`: imprima `Validação de design dispensada (design dispensado).` e
     termine.
   - Status `Rascunho`: avise que o design nunca foi aprovado e pare.
   - Status `Validado`: pergunte se é para validar de novo (houve mudança desde então).
   - Status `Promovido`: o PR já foi mesclado; avise e pare.

2. **Capturar** seguindo a seção "Captura" do `CLAUDE.md` (subir API e Frontend, script de
   tema temporário no `app.html`, screenshot com o Chrome sem janela), com estas regras:
   - Conexão: confira o MCP `penpot` (um `execute_code` simples; se falhar, siga
     "Penpot: conexão" do `CLAUDE.md` e pare) e abra o arquivo do link `**Penpot**:`.
   - Capture cada rota da tabela `Telas` em mobile (390px) e desktop (1440px), nos temas
     claro e escuro, e os estados que o design desenhou quando for possível reproduzi-los
     localmente. O que não puder ser capturado (largura, estado) vai para a seção
     "Validação" como limitação, nunca omitido.
   - Importe cada captura com `import_image` na página da rota, ao lado do board de design
     correspondente (mesmo `y`, `x` à direita do board), e renomeie o retângulo criado
     `implementado · mobile|desktop[ · escuro][ · <estado>]` (sem a rota: `/` no nome vira
     pasta). A captura escura é comparada com o board ativando o tema "Escuro".
   - Preencha a coluna "Board (implementado)" do `design.md` com o link de cada captura.

3. **Comparar** cada par design × implementado (`export_shape` do board e leitura da
   captura; para valores, `execute_code` nos nós do board): estrutura e ordem dos blocos,
   textos, cores e tokens, tipografia, espaçamentos, raios, estados, tema escuro. Aplique
   também o `Checklist de revisão` de `Frontend/docs/design-system.md` ao implementado.
   Desvios já registrados em "Desvios" não contam como diferença. Diferença de fonte
   (Inter no Penpot × Inter Variable no site) não conta.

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

5. **Pedir validação**: antes de terminar a vez, remova o script de tema de
   `Frontend/src/app.html` e confira que `git diff Frontend/src/app.html` está vazio (recoloque
   ao recapturar). Mostre a tabela com os links dos pares e pergunte o que corrigir e o que
   aceitar. Termine a vez aqui.
   - Correções: ajuste o código (seguindo a skill `frontend-design`), rode os portões do
     Frontend, recapture só as rotas afetadas (substituindo as capturas antigas) e atualize a
     tabela.
   - Diferença aceita: preencha "Decisão" com `aceita pelo usuário` e, se for permanente,
     mova para "Desvios".

6. **Validado** (quando o usuário aceitar tudo): status `Validado (<data de hoje>)`; no
   arquivo da cópia, `saveVersion("<branch> — implementado")`.

7. **Sempre ao terminar a vez, a etapa ou ao ser interrompido**: remova o script de tema de
   `Frontend/src/app.html` (confira com `git diff Frontend/src/app.html`, que deve ficar
   vazio) e pare apenas os servidores que esta etapa iniciou.
