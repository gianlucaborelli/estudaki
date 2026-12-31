# Feature Specification: Detectar e unificar questões repetidas entre as provas de um edital

**Issue**: #48 — [Feature] Detectar e unificar questões repetidas entre as provas de um edital

**Feature Branch**: `feat/48-unificar-questoes-repetidas`

**Created**: 2026-12-31

**Status**: Draft

**Input**: Issue #48 (corpo completo; sem comentários em 2026-12-31).

## Clarifications

### Session 2026-12-31

- Q: Se A é parecida com B e B com C, mas A e C ficam abaixo do nível, as três entram no mesmo grupo? → A: Não; todas as questões do grupo precisam atingir o nível entre si.
- Q: O grupo já abre com uma versão marcada para ser mantida? → A: Não; a pessoa escolhe a versão em todos os grupos.
- Q: A conferência mostra os textos de apoio das questões? → A: Não; mostra só enunciado, alternativas e imagens.
- Q: O sistema avisa quando a versão mantida está sem gabarito e uma das excluídas já tem? → A: Não; vale o que estiver na versão mantida.
- Q: Excluir questão publicada sem redirecionamento, apesar do princípio V? → A: Sim, exceção confirmada para esta issue.
- Q: Como medir o acerto da análise? → A: Com um novo levantamento, só leitura. A feature é genérica: os editais da issue são só exemplos de uso.
- Q: O que acontece se o texto de uma questão mudar entre a conferência e a confirmação? → A: A unificação é recusada, nada é alterado e a tela pede para conferir de novo.
- Q: E se a versão mantida for antiga, em várias provas e sem origem registrada? → A: A unificação segue e a tela informa que a prova de origem não está registrada.
- Q: Ao retirar uma questão do grupo, similaridade e avisos mudam? → A: Não; continuam os do grupo original, com essa indicação.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Ver as prováveis repetidas do edital já agrupadas (Priority: P1)

No bloco do edital, em "Gerenciar exames", a pessoa administradora clica em "Unificar Questões". O sistema compara as questões de todas as provas do edital e mostra as prováveis repetidas em grupos, com a similaridade, a prova e o número de cada questão. O gabarito não precisa ter sido lançado.

**Why this priority**: encontrar as repetidas é hoje o trabalho mais demorado, feito questão por questão. Só a lista de grupos já o elimina.

**Independent Test**: abrir a análise em um edital com repetidas conhecidas e conferir se os grupos correspondem a elas, sem unificar nada.

**Acceptance Scenarios**:

1. **Given** um edital com a mesma questão em três provas, com pequenas falhas de OCR, **When** a pessoa abre a análise, **Then** as três aparecem em um único grupo, com similaridade, prova e número de cada uma.
2. **Given** duas questões iguais exceto por acentos, pontuação, espaços, formatação ou ordem das alternativas, **When** a análise roda, **Then** a similaridade entre elas é de 100%.
3. **Given** duas questões iguais, uma delas com o rodapé do caderno no texto (ex.: "PMRP2501 | 001-AgenteAdministrativo"), **When** a análise roda, **Then** o rodapé não reduz a similaridade.
4. **Given** duas questões muito parecidas da mesma prova, **When** a análise roda, **Then** elas nunca aparecem no mesmo grupo.
5. **Given** questões sem alternativa correta marcada, **When** a análise roda, **Then** elas são comparadas normalmente e nada sobre o gabarito é exigido.
6. **Given** um edital sem repetidas no nível escolhido, **When** a análise termina, **Then** a tela informa que nenhuma foi encontrada nesse nível.
7. **Given** a tela "Gerenciar exames", **When** a pessoa olha os cards, **Then** "Unificar Questões" está no bloco do edital e não existe mais no card do exame.

---

### User Story 2 - Unificar um grupo com confirmação (Priority: P1)

A pessoa escolhe qual versão fica, retira do grupo as questões que não são repetidas e confirma. A questão mantida passa a pertencer a todas as provas do grupo, com o número em cada uma, e as demais são excluídas.

**Why this priority**: é o objetivo da feature; reduz o número de questões em que o gabarito será lançado à mão.

**Independent Test**: unificar um grupo de três questões e conferir que resta uma, vinculada às três provas com os números corretos e com a prova de origem registrada.

**Acceptance Scenarios**:

1. **Given** um grupo com as questões 5 da prova A, 8 da prova B e 12 da prova C, **When** a pessoa mantém a versão da prova B e confirma, **Then** resta só essa versão, vinculada a A (5), B (8) e C (12), com a prova B registrada como origem.
2. **Given** um grupo sem versão escolhida, **When** a pessoa tenta unificar, **Then** a ação não está disponível.
3. **Given** um grupo de quatro questões, **When** a pessoa retira uma e confirma, **Then** a retirada continua intacta em sua prova e as outras três são unificadas.
4. **Given** um grupo em que restou só uma questão, **When** a pessoa olha o grupo, **Then** não é possível unificá-lo.
5. **Given** um grupo pronto, **When** a pessoa cancela a confirmação, **Then** nada é alterado.
6. **Given** que uma questão do grupo foi excluída depois da análise, **When** a pessoa confirma, **Then** nenhuma questão é alterada ou excluída e a tela informa o erro.
7. **Given** um grupo unificado, **When** a operação termina, **Then** ele sai da lista e os demais continuam disponíveis, com os ajustes já feitos.

---

### User Story 3 - Conferir as diferenças antes de decidir (Priority: P1)

Em cada grupo, a pessoa vê o texto das questões com as diferenças destacadas. Um alerta chama a atenção para diferenças em palavras que invertem o sentido; a ordem diferente das alternativas aparece apenas como informação.

**Why this priority**: similaridade alta não garante repetição ("assinale a correta" e "assinale a incorreta" diferem em duas letras), e a exclusão não pode ser desfeita.

**Independent Test**: abrir um grupo com uma troca "correta"/"incorreta" e outro só com alternativas reordenadas e conferir o destaque, o alerta e a informação.

**Acceptance Scenarios**:

1. **Given** duas questões do grupo com uma palavra diferente, **When** a pessoa abre o grupo, **Then** a diferença está destacada no texto.
2. **Given** que uma versão diz "correta" e a outra "incorreta", **When** o grupo é exibido, **Then** há um alerta que indica as palavras.
3. **Given** que todas as versões dizem "incorreta", **When** o grupo é exibido, **Then** não há alerta por causa dessa palavra.
4. **Given** as mesmas alternativas em outra ordem, **When** o grupo é exibido, **Then** isso aparece como informação, sem alerta, e as alternativas são comparadas com suas correspondentes, não pela letra.

---

### User Story 4 - Ajustar o nível de similaridade (Priority: P2)

A análise começa em 90%. A pessoa pode trocar para 75%, 80%, 85% ou 95%, e os grupos são recalculados.

**Why this priority**: há repetidas verdadeiras abaixo de 90%, mas o padrão já cobre a grande maioria.

**Independent Test**: em um edital com um par de 77%, conferir que ele não aparece em 90% e aparece em 75%.

**Acceptance Scenarios**:

1. **Given** a análise recém-aberta, **When** a pessoa olha o seletor, **Then** o nível é 90% e as opções são 75%, 80%, 85%, 90% e 95%.
2. **Given** um par com 77% de similaridade, **When** a pessoa muda de 90% para 75%, **Then** os grupos são recalculados e o par aparece.

---

### User Story 5 - Ser avisado ao excluir questões publicadas (Priority: P2)

Se a unificação for excluir questões já publicadas, a confirmação lista quais são e avisa que a URL delas deixará de existir. A pessoa decide se continua.

**Why this priority**: o uso previsto é antes da publicação, mas a perda de uma página pública precisa ser consciente.

**Independent Test**: unificar um grupo em que uma questão a excluir está publicada e conferir o aviso, o cancelamento e a exclusão após confirmar.

**Acceptance Scenarios**:

1. **Given** um grupo em que uma questão a excluir está publicada, **When** a pessoa pede a unificação, **Then** o aviso identifica a questão e informa que a URL deixará de existir.
2. **Given** esse aviso, **When** a pessoa confirma, **Then** a unificação é feita e a questão publicada é excluída.
3. **Given** que só a versão mantida está publicada, **When** a pessoa pede a unificação, **Then** o aviso de URL não aparece.
4. **Given** que uma questão a excluir foi publicada depois da análise, **When** a pessoa confirma sem ter visto o aviso, **Then** nada é alterado e o aviso é apresentado para nova confirmação.

### Edge Cases

- **Questão que já está em várias provas** (unificação anterior): participa da análise, mas não é agrupada com outra que compartilhe alguma prova com ela, salvo a exceção do FR-007. Ao unificar, todos os vínculos são preservados.
- **Duas questões da mesma prova parecidas com uma terceira de outra prova**: só a de maior similaridade entra no grupo.
- **A parecida com B e B com C, mas A e C abaixo do nível**: as três não ficam no mesmo grupo; B fica com a mais parecida.
- **Questão sem texto comparável** (vazia ou só com imagem): não é sugerida.
- **Questões com imagens**: as imagens não entram na similaridade, mas aparecem na conferência, pois o texto pode ser igual e a imagem não.
- **Questões abertas e redações**: são comparadas só pelo enunciado, e apenas com questões do mesmo tipo.
- **Edital com uma prova ou nenhuma questão**: a tela informa que não há o que comparar.
- **Duas pessoas unificam o mesmo grupo**: a segunda recebe o erro de questão inexistente e nada é alterado.
- **Falha durante a unificação**: nenhuma prova pode ficar sem a questão; o erro é informado e a pessoa pode tentar de novo. Se sobrar uma cópia já substituída (mesma prova e mesmo número da mantida), ela não conta como outra questão da prova: volta a aparecer na análise e pode ser unificada.
- **Texto editado depois da conferência**: a unificação é recusada e nada é alterado; a pessoa confere o grupo de novo.
- **Falha na análise**: a tela informa o erro e permite tentar de novo.

## Requirements *(mandatory)*

### Functional Requirements

**Acesso**

- **FR-001**: A ação "Unificar Questões" MUST ficar no bloco do edital e MUST ser removida do card do exame.
- **FR-002**: Analisar e unificar MUST ser permitido somente a quem já administra questões no Backoffice.

**Análise**

- **FR-003**: Ao abrir, o sistema MUST comparar as questões das diferentes provas do edital e apresentar as prováveis repetidas em grupos de duas ou mais.
- **FR-004**: A similaridade MUST considerar enunciado e alternativas e ignorar acentos, maiúsculas/minúsculas, pontuação, espaços, formatação e a ordem das alternativas.
- **FR-005**: Textos de rodapé do caderno presentes na extração MUST NOT influenciar a similaridade, sem depender da banca ou do formato do rodapé.
- **FR-006**: O gabarito MUST NOT ser comparado nem exigido.
- **FR-007**: Questões que compartilhem alguma prova MUST NOT ser colocadas no mesmo grupo, exceto quando têm o mesmo número nela (sobra de uma unificação interrompida).
- **FR-008**: Um grupo MUST conter somente questões que atinjam o nível escolhido entre si, e cada questão MUST aparecer em no máximo um grupo.
- **FR-009**: O nível MUST iniciar em 90% e aceitar apenas 75%, 80%, 85%, 90% e 95%; trocá-lo MUST recalcular os grupos.
- **FR-010**: A análise MUST NOT alterar nenhuma questão.
- **FR-011**: A tela MUST indicar quando a análise está em andamento, quando não há repetidas e quando houve falha.

**Conferência**

- **FR-012**: Cada grupo MUST mostrar sua similaridade (a menor entre as questões do grupo) e, para cada questão, a prova e o número. Retirar uma questão MUST NOT mudar a similaridade nem os avisos, e a tela MUST indicar que eles se referem ao grupo original.
- **FR-013**: As diferenças de texto entre as questões do grupo MUST ser destacadas, comparando cada alternativa com sua correspondente mesmo em outra posição.
- **FR-014**: O grupo MUST exibir um alerta quando a diferença entre versões envolver palavras que invertem o sentido: ao menos correta/incorreta, certo/errado, verdadeiro/falso, "exceto" e "não".
- **FR-015**: Ordem diferente das alternativas MUST ser exibida como informação, não como alerta.
- **FR-016**: As imagens das questões MUST ser visíveis na conferência.

**Unificação**

- **FR-017**: A pessoa MUST escolher a versão mantida, sem versão pré-selecionada, e MUST poder retirar questões do grupo.
- **FR-018**: Nada MUST ser unificado sem confirmação explícita, feita grupo a grupo.
- **FR-019**: A questão mantida MUST ficar vinculada a todas as provas das questões do grupo, com o número em cada uma, e as demais MUST ser excluídas.
- **FR-020**: O sistema MUST registrar de qual prova veio a versão mantida, e essa informação MUST estar disponível a quem for lançar o gabarito. Se a mantida já estava em várias provas sem origem registrada, a tela MUST informar que a origem não está registrada.
- **FR-021**: O conteúdo da versão mantida MUST NOT ser alterado, incluindo a ordem das alternativas.
- **FR-022**: Se alguma questão a excluir estiver publicada, o sistema MUST listar quais são e avisar que a URL delas deixará de existir; se a pessoa confirmar, MUST excluí-las.
- **FR-023**: Se alguma questão do grupo não existir mais, o sistema MUST NOT alterar nada e MUST informar o erro.
- **FR-024**: O sistema MUST recusar a unificação de questões que não sejam do edital analisado ou que compartilhem alguma prova (salvo a exceção do FR-007), sem alterar nada.
- **FR-025**: Uma falha durante a unificação MUST NOT deixar prova sem a questão, e a operação MUST poder ser repetida, mesmo que parte das questões já tenha sido excluída.
- **FR-026**: Se o texto de alguma questão do grupo mudar entre a conferência e a confirmação, o sistema MUST NOT alterar nada e MUST pedir nova conferência.
- **FR-027**: A análise MUST funcionar para qualquer edital, sem regra específica de banca ou edital.

### Key Entities

- **Edital**: reúne as provas analisadas; é o limite da comparação.
- **Prova**: exame de um cargo ou fase do edital; cada questão tem um número nela.
- **Questão**: enunciado, alternativas, imagens e situação de publicação; pode pertencer a várias provas e registra a prova de origem.
- **Grupo de repetidas**: resultado temporário da análise, com as questões, a similaridade, os alertas e as informações. Não é guardado.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: No edital de São José do Rio Preto 01/2025 (53 provas, 1.853 questões), em 90%, pelo menos 95% das questões repetidas do novo levantamento aparecem em um grupo com suas repetidas.
- **SC-002**: No edital Vunesp 146-2025, em 90%, pelo menos 95% dos pares do novo levantamento são encontrados.
- **SC-003**: No edital CNU 2 (541 questões, já unificado), nenhum grupo é sugerido em nenhum dos níveis disponíveis.
- **SC-004**: No maior edital de calibração, os grupos aparecem em até 30 segundos, tanto na abertura quanto na troca de nível.
- **SC-005**: Em 100% das unificações, o total de vínculos entre questões e provas é o mesmo antes e depois, descontadas as cópias que repetiam a mesma prova e o mesmo número.
- **SC-006**: A pessoa consegue conferir e unificar um grupo de duas questões sem sair da tela de análise e em menos de 1 minuto.
- **SC-007**: Nenhuma questão é excluída sem confirmação da pessoa.
- **SC-008**: Em um edital que não foi usado nos ajustes, de preferência de outra banca, o acerto em 90% também é de pelo menos 95% das repetidas do levantamento.

## Assumptions

- **Formação dos grupos**: exigir o nível entre todas as questões do grupo pode dividir um conjunto de repetidas em dois grupos; a calibração deve confirmar que isso é raro.
- **Palavras que invertem o sentido**: o alerta trata de diferenças entre versões; a mesma palavra em todas não gera alerta. A lista pode crescer na calibração.
- **Troca de nível**: descarta as escolhas e retiradas ainda não confirmadas, pois os grupos mudam.
- **Textos de apoio**: não entram na comparação nem são exibidos na conferência; a questão mantida conserva os seus. Questões quase iguais que se refiram a textos diferentes não geram aviso.
- **Gabarito já lançado**: vale o que estiver na versão mantida, mesmo que ela esteja sem gabarito e uma das excluídas já o tenha; não há aviso sobre isso.
- **Publicação**: a versão mantida conserva sua situação de publicação.
- **Histórico das questões excluídas** (estatísticas, relatos de problema, revisões por IA): não é transferido para a mantida; segue o comportamento atual da exclusão de questões.
- **Editais de calibração**: os da issue são exemplos de uso e servem para medir, não para definir regras. São José do Rio Preto e Vunesp 146-2025 não devem ser unificados antes da calibração.
- **Levantamento de referência**: será refeito só com leitura, por um método independente do sistema, com conferência de uma amostra pela pessoa responsável.
- **Rodapé raro**: um rodapé que aparece em menos de três questões da prova pode não ser reconhecido e reduzir um pouco a similaridade.
- **Tamanho do grupo**: cada unificação aceita até 200 questões, acima do número de provas dos editais conhecidos.
- **Exceção ao princípio V da constituição**: excluir uma questão publicada sem redirecionamento foi decidido na issue e confirmado em 2026-12-31; a justificativa consta no plano e deve constar no PR.

### Fora de escopo

- Unificação automática, sem confirmação.
- Comparação e lançamento de gabarito.
- Comparação entre editais diferentes.
- Redirecionamento da URL de questões publicadas excluídas.
- Lembrar grupos descartados entre uma análise e outra.
- Unificar textos de apoio duplicados.
- Mudanças no site público.
