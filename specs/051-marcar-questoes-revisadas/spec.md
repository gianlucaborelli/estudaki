# Feature Specification: Marcar questões como revisadas no Backoffice

**Issue**: #51 — [Feature] Marcar questões como revisadas e mostrar a situação na lista do Backoffice

**Feature Branch**: `feat/51-marcar-questoes-revisadas`

**Created**: 2026-12-31

**Status**: Draft

**Input**: Issue #51 (corpo completo), com as colunas da tabela incluídas no escopo pelo responsável em 2026-12-31.

## Clarifications

### Session 2026-12-31

- Q: "Salvar" em uma questão já revisada mantém ou remove a marcação? → A: Mantém.
- Q: Dá para desmarcar uma questão marcada por engano? → A: Sim, no modal de edição.
- Q: Há regra de revisão na unificação de questões repetidas (#48)? → A: Não se aplica; a unificação não altera a marcação da questão mantida.
- Q: É preciso registrar quem revisou e quando? → A: Não.
- Q: "Salvar como Revisado" aparece ao criar uma questão? → A: Sim.
- Q: O que mostram "Qt. Alt" e "C. Alt"? → A: A quantidade de alternativas e a quantidade de alternativas corretas.
- Q: Como a tabela mostra revisão e publicação? → A: Em duas colunas novas com ícones: verde para publicada ou revisada, vermelho para não publicada ou não revisada.
- Q: A correção da caixa "Questão anulada", que hoje não é gravada, entra nesta feature? → A: Sim.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Marcar a questão como revisada e ver isso na lista (Priority: P1)

A pessoa administradora confere uma questão no modal de edição e clica em "Salvar como Revisado". Na tabela lateral, o ícone de revisão da questão passa de vermelho para verde. Ao abrir outra prova que tenha a mesma questão, o ícone também está verde, e ela não precisa conferi-la de novo.

**Why this priority**: é o problema da issue. Sem isso, a mesma questão é revisada mais de uma vez.

**Independent Test**: marcar como revisada uma questão que está em duas provas e conferir o ícone verde na lista das duas.

**Acceptance Scenarios**:

1. **Given** uma questão não revisada aberta no modal, **When** a pessoa clica em "Salvar como Revisado", **Then** as alterações são salvas, o modal fecha e o ícone de revisão da linha fica verde sem recarregar a página.
2. **Given** uma questão que está nas provas A e B, **When** ela é marcada como revisada pela prova A, **Then** o ícone fica verde também na lista da prova B.
3. **Given** uma questão não revisada, **When** a pessoa clica em "Salvar", **Then** as alterações são salvas e ela continua não revisada.
4. **Given** uma questão já revisada, **When** a pessoa altera algo e clica em "Salvar", **Then** as alterações são salvas e a marcação é mantida.
5. **Given** o modal aberto com alterações, **When** a pessoa clica em "Cancelar", **Then** nada é salvo e a marcação não muda.
6. **Given** o modal de edição ou de criação, **When** a pessoa olha o rodapé, **Then** vê, da direita para a esquerda, "Salvar", "Salvar como Revisado" e "Cancelar".
7. **Given** questões cadastradas antes desta feature, **When** a lista é aberta, **Then** elas aparecem como não revisadas, com o ícone vermelho.

---

### User Story 2 - Ver a situação de cada questão na tabela (Priority: P2)

Ao percorrer a tabela lateral, a pessoa vê em cada linha quantas alternativas a questão tem, quantas estão marcadas como corretas, se está publicada e se foi revisada. Assim localiza o que falta fazer sem abrir questão por questão.

**Why this priority**: a coluna "C. Alt" mostra hoje um número errado (repete o total de alternativas), o que esconde questões sem gabarito, e a publicação não aparece na tabela.

**Independent Test**: abrir uma prova com questões com e sem gabarito, publicadas e não publicadas, e conferir as quatro colunas em cada linha.

**Acceptance Scenarios**:

1. **Given** uma questão com 5 alternativas e 1 correta, **When** a lista é aberta, **Then** "Qt. Alt" mostra 5 e "C. Alt" mostra 1.
2. **Given** uma questão com alternativas e sem gabarito lançado, **When** a lista é aberta, **Then** "C. Alt" mostra 0.
3. **Given** uma questão publicada e outra não publicada, **When** a lista é aberta, **Then** a coluna de publicação mostra ícone verde na primeira e vermelho na segunda.
4. **Given** uma questão não publicada, **When** ela é publicada por "Republicar", **Then** o ícone fica verde sem recarregar a página.
5. **Given** qualquer ícone das duas colunas, **When** a pessoa passa o mouse ou usa um leitor de tela, **Then** recebe o texto da situação: "Publicada", "Não publicada", "Revisada" ou "Não revisada".

---

### User Story 3 - Saber no modal que a questão já foi revisada e desfazer um engano (Priority: P2)

Ao abrir uma questão já revisada, o modal informa isso. Se a marcação foi um engano, a pessoa a remove ali mesmo.

**Why this priority**: evita conferir de novo uma questão aberta diretamente e permite corrigir enganos, mas depende da marcação da história 1.

**Independent Test**: abrir uma questão revisada, conferir o aviso, remover a marcação, salvar e ver que o ícone voltou a vermelho em todas as provas.

**Acceptance Scenarios**:

1. **Given** uma questão revisada, **When** o modal de edição abre, **Then** ele informa que ela já passou por revisão.
2. **Given** uma questão não revisada, **When** o modal abre, **Then** o aviso e a ação de remover a marcação não aparecem.
3. **Given** uma questão revisada, **When** a pessoa remove a marcação e clica em "Salvar", **Then** ela volta a não revisada em todas as provas.
4. **Given** uma questão revisada cuja marcação foi removida no modal, **When** a pessoa clica em "Cancelar", **Then** ela continua revisada.

---

### User Story 4 - Criar uma questão já revisada (Priority: P3)

Ao cadastrar uma questão que já conferiu, a pessoa usa "Salvar como Revisado" e ela entra na lista marcada.

**Why this priority**: poupa reabrir a questão recém-criada só para marcá-la; o caso é menos frequente que a edição.

**Independent Test**: criar uma questão com cada um dos dois botões de salvar e comparar as linhas na lista.

**Acceptance Scenarios**:

1. **Given** o modal de criação preenchido, **When** a pessoa clica em "Salvar como Revisado", **Then** a questão é criada e aparece na lista como revisada.
2. **Given** o modal de criação preenchido, **When** a pessoa clica em "Salvar", **Then** a questão é criada como não revisada.

---

### User Story 5 - Gravar a questão como anulada (Priority: P2)

A pessoa marca "Questão anulada" no modal e salva. Ao abrir a questão de novo, a caixa continua marcada. Hoje a escolha se perde sem aviso.

**Why this priority**: é um defeito que descarta uma informação digitada, no mesmo modal e no mesmo salvamento desta feature.

**Independent Test**: marcar "Questão anulada", salvar, reabrir a questão em outra prova e conferir a caixa.

**Acceptance Scenarios**:

1. **Given** uma questão não anulada, **When** a pessoa marca "Questão anulada" e usa qualquer um dos botões de salvar, **Then** ela aparece anulada ao ser reaberta, em todas as provas em que está.
2. **Given** uma questão anulada, **When** a pessoa desmarca a caixa e salva, **Then** ela deixa de estar anulada.
3. **Given** o modal de criação com "Questão anulada" marcada, **When** a pessoa salva, **Then** a questão é criada anulada.
4. **Given** uma mudança na caixa, **When** a pessoa clica em "Cancelar", **Then** a anulação não muda.

### Edge Cases

- **Falha ao salvar**: o modal continua aberto com o que foi digitado, uma mensagem informa o erro e a marcação não muda.
- **Clique repetido**: durante o salvamento, os dois botões de salvar ficam indisponíveis, para não gravar nem criar em dobro.
- **Duas pessoas na mesma questão**: se outra pessoa marcou a questão depois que o modal foi aberto, "Salvar" não remove essa marcação. Só a remoção explícita a desfaz.
- **Marcação removida e, em seguida, "Salvar como Revisado"**: a questão fica revisada; vale o botão usado.
- **Questão dissertativa ou redação**: sem alternativas, "Qt. Alt" e "C. Alt" mostram 0.
- **Questão com mais de uma alternativa correta**: "C. Alt" mostra a quantidade real.
- **Questão existente adicionada a outra prova**: mantém a marcação que já tinha.
- **Correção da revisão por IA aplicada**: não marca nem desmarca a questão.
- **Unificação de repetidas**: a questão mantida conserva a própria marcação; a das excluídas se perde com elas.

## Requirements *(mandatory)*

### Functional Requirements

**Marcação**

- **FR-001**: O sistema MUST guardar, para cada questão, se ela foi revisada. A marcação é da questão e vale em todas as provas em que ela está.
- **FR-002**: Questões existentes MUST ser tratadas como não revisadas até serem marcadas, sem ação manual sobre a base.
- **FR-003**: A marcação MUST mudar somente por "Salvar como Revisado" ou pela remoção explícita no modal. Salvar, revisão por IA, inclusão em outra prova, publicação e unificação MUST NOT alterá-la.

**Lista de questões**

- **FR-004**: A tabela lateral MUST ter uma coluna de revisão, com ícone verde para questão revisada e vermelho para não revisada.
- **FR-005**: As situações MUST NOT depender só da cor: o ícone MUST ter forma diferente em cada uma e descrição acessível em texto.
- **FR-006**: Depois de salvar ou publicar, a tabela MUST refletir a nova situação sem recarregar a página.
- **FR-016**: A tabela lateral MUST ter uma coluna de publicação, com ícone verde para questão publicada e vermelho para não publicada.
- **FR-017**: "Qt. Alt" MUST mostrar a quantidade de alternativas da questão, e "C. Alt", a quantidade marcada como correta.

**Modal de questão**

- **FR-007**: O rodapé MUST ter três botões, da direita para a esquerda: "Salvar", "Salvar como Revisado" e "Cancelar", na edição e na criação.
- **FR-008**: "Salvar como Revisado" MUST gravar as alterações e a marcação juntas: ou as duas são salvas, ou nenhuma.
- **FR-009**: "Salvar" MUST gravar as alterações e manter a marcação atual, a menos que a pessoa a tenha removido no modal.
- **FR-010**: "Cancelar" MUST descartar tudo, inclusive a remoção da marcação.
- **FR-011**: Ao abrir uma questão revisada, o modal MUST informar que ela já passou por revisão e oferecer a remoção da marcação, aplicada ao salvar.
- **FR-012**: As validações MUST ser as mesmas nos dois botões de salvar.
- **FR-013**: Se o salvamento falhar, o modal MUST continuar aberto com os dados digitados e mostrar uma mensagem em português.
- **FR-014**: Durante o salvamento, os botões de salvar MUST ficar indisponíveis.

**Questão anulada**

- **FR-018**: Os dois botões de salvar MUST gravar a caixa "Questão anulada", na edição e na criação. A anulação é da questão e vale em todas as provas em que ela está.
- **FR-019**: Marcar ou desmarcar a anulação MUST NOT alterar a marcação de revisada, nem o contrário.

**Limites**

- **FR-015**: A marcação MUST NOT ser exposta no site público nem ser exigida para publicar.

### Key Entities

- **Questão**: já existente; pode pertencer a várias provas. Passa a ter a informação de revisada ou não revisada, única para todas elas. A informação de anulada já existe e também é única.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Em 100% das provas que compartilham uma questão revisada, a lista a mostra como revisada.
- **SC-002**: A pessoa identifica se uma questão da lista está revisada, publicada e com gabarito sem abri-la.
- **SC-003**: Marcar uma questão aberta no modal como revisada exige um único clique, com as alterações salvas junto.
- **SC-004**: Nenhuma questão existente aparece como revisada antes de alguém marcá-la.
- **SC-005**: Nenhuma marcação se perde ao usar "Salvar" em uma questão revisada, sem remoção explícita.
- **SC-006**: Em 100% das questões da lista, "C. Alt" é igual à quantidade de alternativas corretas da questão.
- **SC-007**: Em 100% dos salvamentos, a situação de anulada ao reabrir a questão é a que a pessoa escolheu.

## Assumptions

- Quem já pode editar questões no Backoffice pode marcar e desmarcar; não há permissão nova.
- A remoção da marcação só vale depois de "Salvar", para que "Cancelar" descarte tudo, como pede a issue.
- A coluna de publicação só mostra a situação que já existe; publicar continua como hoje.
- Filtro, ordenação e contagem por revisão ou publicação não foram pedidos.

### Fora de escopo

- Mostrar a anulação no site público ou na tabela lateral.
- Anular a questão em apenas uma das provas.
- Mostrar no site público que a questão foi revisada.
- Mudar a "Revisar com IA".
- Exigir revisão para publicar.
- Registrar quem revisou e quando.
- Regra de revisão na unificação de questões repetidas (#48).
