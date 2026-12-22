---
name: "speckit-design-gate"
description: "Portão do implement: exige design aprovado no Penpot quando a feature altera o Frontend e carrega os boards como referência visual das tarefas de UI."
argument-hint: "(sem argumentos; roda como hook before_implement)"
compatibility: "Requires spec-kit project structure with .specify/ directory and the local Penpot MCP (penpot)"
metadata:
  author: "estudaki"
  version: "2.0.0"
user-invocable: true
disable-model-invocation: false
---

## Contexto

Roda como hook `before_implement` do `/speckit-implement` (ou à mão, para depurar). Aplica o
princípio X da constituição: código visual do Frontend só é escrito a partir de um design
aprovado no Penpot.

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
     > `/speckit-design` e aprove os boards no Penpot antes de implementar.

     Encerre o `/speckit-implement` aqui: não siga para o Outline nem execute nenhuma tarefa
     do `tasks.md`, nem as de backend. O usuário decide se quer seguir só com elas e, nesse
     caso, deve dizê-lo explicitamente. Se o usuário afirmar que as tarefas do Frontend não
     mudam a interface, rode `/speckit-design` para registrar a dispensa.
   - `Dispensado (...)`: confira se as tarefas do Frontend continuam sem mudança visual
     (dados, SEO, analytics). Se sim, imprima `Design dispensado — portão liberado.` e
     termine. Se alguma tarefa agora muda a interface, pare como no caso `Rascunho`.
   - `Aprovado (...)`, `Validado (...)` ou `Promovido (...)`: siga para o passo 4.

4. **Referência para o restante do implement**: leia a tabela `Telas` do `design.md` e
   imprima a ligação rota → boards → arquivos. Depois, valem estas regras até o fim do
   `/speckit-implement`:
   - Antes da primeira tarefa que toca um arquivo da coluna "Arquivos do Frontend" (ou
     qualquer `.svelte`/`.css` do `Frontend/`): carregue a skill `frontend-design`; confira a
     conexão do MCP `penpot` (um `execute_code` simples; se falhar, siga a seção
     "Penpot: conexão" do `CLAUDE.md` e pare até o usuário reconectar) e abra o arquivo do
     link `**Penpot**:` do `design.md`.
   - Antes de cada uma dessas tarefas: leia os boards da rota correspondente, sempre agora
     (o usuário pode ter ajustado o Penpot depois da aprovação):
     `execute_code` com `penpotUtils.shapeStructure(board)`, os textos, os tokens aplicados
     (`shape.tokens`) e, quando ajudar, `penpot.generateStyle([board], { type: "css", withChildren: true })`;
     e `export_shape` do board (PNG no scratchpad) para ver a imagem. O board é a referência
     visual; adapte ao código e aos tokens do projeto, não copie o CSS gerado.
   - Divergência necessária (limitação técnica, acessibilidade, dado inexistente): adicione
     uma linha em "Desvios" do `design.md` com tarefa, board e motivo. Divergência silenciosa
     não é permitida.
   - Arquivo do Frontend tocado pela tarefa sem board correspondente na tabela: pare e
     pergunte ao usuário se a mudança é visual (e precisa de design) ou não.
