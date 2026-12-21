---
name: "speckit-design-gate"
description: "Portão do implement: exige design aprovado no Figma quando a feature altera o Frontend e carrega os frames como referência visual das tarefas de UI."
argument-hint: "(sem argumentos; roda como hook before_implement)"
compatibility: "Requires spec-kit project structure with .specify/ directory and the Figma MCP"
metadata:
  author: "estudaki"
  version: "1.0.0"
user-invocable: true
disable-model-invocation: false
---

## Contexto

Roda como hook `before_implement` do `/speckit-implement` (ou à mão, para depurar). Aplica o
princípio X da constituição: código visual do Frontend só é escrito a partir de um design
aprovado no Figma.

## Fluxo

1. **Feature**: rode `.specify/scripts/powershell/check-prerequisites.ps1 -Json -PathsOnly`
   e use `FEATURE_DIR`.

2. **Escopo de Frontend**: procure em `FEATURE_DIR/tasks.md` (e, se não houver, em
   `plan.md`) caminhos sob `Frontend/`. Considere escopo visual quando algum desses caminhos
   for `.svelte`, `.css`, ou arquivo de rota/componente com mudança de interface descrita na
   tarefa.
   - Sem escopo: imprima `Sem escopo de Frontend — portão liberado.` e termine.

3. **Status do design**: leia a linha `**Status**:` de `FEATURE_DIR/design.md`.
   - Arquivo ausente ou status `Rascunho`: **PARE o implement**. Imprima:

     > Esta feature altera o Frontend e o design ainda não foi aprovado. Rode
     > `/speckit-design` e aprove os frames no Figma antes de implementar.

     Encerre o `/speckit-implement` aqui: não siga para o Outline nem execute nenhuma tarefa
     do `tasks.md`, nem as de backend. O usuário decide se quer seguir só com elas e, nesse
     caso, deve dizê-lo explicitamente. Se o usuário afirmar que as tarefas do Frontend não
     mudam a interface, rode `/speckit-design` para registrar a dispensa.
   - `Dispensado (...)`: confira se as tarefas do Frontend continuam sem mudança visual
     (dados, SEO, analytics). Se sim, imprima `Design dispensado — portão liberado.` e
     termine. Se alguma tarefa agora muda a interface, pare como no caso `Rascunho`.
   - `Aprovado (...)` ou `Validado (...)`: siga para o passo 4.

4. **Referência para o restante do implement**: leia a tabela `Telas` do `design.md` e
   imprima a ligação rota → frames → arquivos. Depois, valem estas regras até o fim do
   `/speckit-implement`:
   - Antes da primeira tarefa que toca um arquivo da coluna "Arquivos do Frontend" (ou
     qualquer `.svelte`/`.css` do `Frontend/`): carregue a skill `frontend-design` e
     `figma:figma-design-to-code`; `create_session` com o `fileKey`
     `ALRKyASuq9JaqbPCQr4DhB`.
   - Antes de cada uma dessas tarefas: `get_design_context` e `get_screenshot` dos frames da
     rota correspondente, sempre lidos agora (o usuário pode ter ajustado o Figma depois da
     aprovação). O frame é a referência visual; adapte ao código e aos tokens do projeto, não
     copie o código gerado.
   - Divergência necessária (limitação técnica, acessibilidade, dado inexistente): adicione
     uma linha em "Desvios" do `design.md` com tarefa, frame e motivo. Divergência silenciosa
     não é permitida.
   - Arquivo do Frontend tocado pela tarefa sem frame correspondente na tabela: pare e
     pergunte ao usuário se a mudança é visual (e precisa de design) ou não.
