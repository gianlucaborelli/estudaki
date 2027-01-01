# Feature Specification: Prompts complementares por categoria de prova na revisão por IA

**Issue**: #49 — [Feature] Prompts complementares por categoria de prova na revisão por IA

**Feature Branch**: `feat/49-prompts-complementares-por-categoria`

**Created**: 2027-01-01

**Status**: Draft

**Input**: Issue #49 — manter um prompt padrão por tipo de consulta de IA e poder vincular a ele prompts complementares por categoria de prova. Na revisão, o padrão continua cuidando da estrutura do texto e os complementos acrescentam as orientações da categoria (ex.: as áreas e subáreas do edital da OAB). Levantamento de 31/12/2026: das 1.360 questões da OAB, 723 estão sem área e as 637 classificadas têm todas a área "Direito"; há 426 subáreas diferentes, 312 usadas uma única vez.

## Clarifications

### Session 2027-01-01

- Q: Uma questão pode estar em editais de categorias diferentes? → A: Não. Uma questão pertence a um único edital; ela pode estar em vários cadernos (provas) desse edital. Vale a categoria do edital da questão. (Substitui a resposta anterior, que supunha questões em mais de um edital.)
- Q: Um complemento criado por engano pode ser apagado? → A: Só se nenhuma consulta de IA o usou; depois do primeiro uso, ele só pode ser desativado.
- Q: Editar um complemento inativo o ativa? → A: Não; ele continua inativo até a pessoa ativá-lo.
- Q: A página Prompts mostra o texto completo que a IA vai receber em cada categoria? → A: Sim, só para leitura.
- Q: O que acontece se a categoria do edital não for reconhecida? → A: A revisão acontece só com o prompt padrão.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Cadastrar um complemento e vê-lo valer na revisão (Priority: P1)

Em IA → Prompts, a pessoa administradora abre o prompt padrão da revisão de questões e cria um complemento: escolhe a categoria de prova (ex.: Exame da Ordem), dá um título ("Áreas e subáreas da OAB") e escreve o texto com as áreas do edital. Depois, ao revisar questões de um edital daquela categoria, a IA recebe o prompt padrão seguido do complemento, e a sugestão de área e subárea segue as orientações dele. Editais de outras categorias continuam como hoje.

**Why this priority**: é o objetivo da issue. Um único complemento já resolve o caso da OAB.

**Independent Test**: cadastrar um complemento ativo para Exame da Ordem, revisar uma questão da OAB e uma de concurso público, e conferir nos registros que só a primeira recebeu o complemento, depois do texto do padrão.

**Acceptance Scenarios**:

1. **Given** o prompt padrão da revisão de questões, **When** a pessoa cria um complemento com categoria, título e texto válidos, **Then** ele passa a aparecer na categoria escolhida, com a sua primeira versão.
2. **Given** um complemento ativo para Exame da Ordem, **When** uma questão de um edital dessa categoria é revisada, **Then** a IA recebe o texto do padrão seguido do texto do complemento.
3. **Given** o mesmo complemento, **When** uma questão de um edital de outra categoria é revisada, **Then** a IA recebe só o prompt padrão, como hoje.
4. **Given** um edital com várias questões, **When** a pessoa pede a revisão do edital inteiro, **Then** todas as revisões usam os complementos ativos da categoria daquele edital.
5. **Given** um complemento cujas orientações de área e subárea divergem do padrão, **When** a consulta é enviada, **Then** a IA recebe a instrução explícita de que, para área e subárea, vale o complemento, e de que as regras de estrutura do texto e o formato da resposta são os do padrão.
6. **Given** que o prompt padrão não está cadastrado ou está inativo, **When** uma questão é revisada, **Then** a revisão falha como hoje, mesmo havendo complementos ativos.
7. **Given** uma revisão feita com complementos, **When** a IA responde, **Then** as sugestões continuam aguardando o aceite da pessoa administradora, item a item.

---

### User Story 2 - Manter os complementos: editar, ativar, desativar e ordenar (Priority: P2)

Na página Prompts, a pessoa vê os complementos de cada prompt padrão agrupados por categoria, na ordem em que são enviados à IA. Ela edita cada um com a mesma edição, validação e histórico dos prompts padrão, ativa ou desativa um sem mexer nos outros e muda a ordem dos complementos de uma categoria.

**Why this priority**: com um complemento por categoria, a US1 já entrega valor; manter vários, trocar a ordem e desligar um que piorou as respostas vem em seguida.

**Independent Test**: com dois complementos ativos na mesma categoria, inverter a ordem, revisar uma questão e conferir a nova ordem no registro; desativar um deles, revisar de novo e conferir que só o outro foi enviado.

**Acceptance Scenarios**:

1. **Given** vários complementos, **When** a pessoa abre a página, **Then** os vê agrupados por categoria, na ordem de envio, com título, situação (ativo ou inativo), versão em uso, e quando e por quem ela entrou em uso.
2. **Given** dois complementos ativos da mesma categoria, **When** uma questão é revisada, **Then** os dois são enviados, na ordem definida.
3. **Given** dois ou mais complementos da mesma categoria, **When** a pessoa muda a ordem, **Then** a nova ordem vale para as próximas consultas e nenhum texto ganha versão nova.
4. **Given** um complemento ativo, **When** a pessoa o desativa e confirma, **Then** ele deixa de ser enviado nas próximas consultas, os demais não mudam, e o texto, o histórico e a posição dele são mantidos.
5. **Given** um complemento inativo, **When** a pessoa o edita, **Then** a nova versão é salva e ele continua inativo até ser ativado.
6. **Given** um complemento, **When** a pessoa edita o texto, **Then** valem a pré-visualização, a comparação antes de salvar, a recusa por conflito e a volta a uma versão anterior, como nos prompts padrão.
7. **Given** um complemento que nenhuma consulta usou, **When** a pessoa o apaga e confirma, **Then** ele sai da lista e os demais mantêm a ordem entre si.
8. **Given** um complemento já usado por alguma consulta, **When** a pessoa o abre, **Then** a opção de apagar não está disponível e a tela informa que ele só pode ser desativado.
9. **Given** uma categoria com complementos ativos e inativos, **When** a pessoa escolhe "Ver texto final", **Then** vê, só para leitura, o mesmo texto de instruções que a IA receberia agora: o padrão e os complementos ativos, na ordem, sem os inativos.

---

### User Story 3 - Saber quais complementos uma revisão usou (Priority: P3)

Ao abrir uma revisão no modal "Revisar com IA", a pessoa vê quais prompts foram aplicados: o padrão e cada complemento, com título e versão, na ordem em que foram enviados. Assim ela entende por que a IA sugeriu aquela área e sabe qual texto ajustar.

**Why this priority**: ajuda a melhorar os textos com o tempo, mas as revisões já funcionam sem essa informação na tela.

**Independent Test**: revisar uma questão com dois complementos ativos, editar um deles depois e conferir que a revisão continua mostrando as versões que usou.

**Acceptance Scenarios**:

1. **Given** uma revisão concluída com dois complementos, **When** a pessoa a abre, **Then** vê o prompt padrão e os dois complementos, com a versão de cada um, na ordem de envio.
2. **Given** uma revisão concluída sem complementos, inclusive as anteriores a esta feature, **When** a pessoa a abre, **Then** vê que só o prompt padrão foi usado.
3. **Given** uma revisão já feita, **When** um complemento que ela usou é editado, renomeado ou desativado, **Then** a revisão continua mostrando o título e a versão do momento da consulta.
4. **Given** o histórico de um complemento, **When** a pessoa o abre, **Then** vê quantas consultas usaram cada versão dele.

---

### Edge Cases

- **Questão em vários cadernos do mesmo edital**: todos têm a mesma categoria, a do edital; os complementos são enviados uma única vez.
- **Edital sem categoria ou com categoria desconhecida**: a revisão usa só o prompt padrão.
- **Todos os complementos da categoria inativos**: a revisão usa só o prompt padrão.
- **Complemento alterado, desativado ou reordenado durante a revisão de um edital**: cada consulta usa o que estiver em vigor quando ela começa; por isso, questões do mesmo lote podem usar versões diferentes, e cada revisão mostra as suas.
- **Categoria do edital alterada depois da revisão**: as revisões feitas não mudam; as próximas usam a categoria nova.
- **Dois complementos com o mesmo texto na mesma categoria**: é permitido; cada um tem histórico e contagem próprios.
- **Dois complementos que se contradizem**: o sistema não detecta; os dois são enviados na ordem definida.
- **Título já usado por outro complemento da mesma categoria e do mesmo tipo de consulta**: a gravação é recusada com o motivo.
- **Duas pessoas mudando o mesmo complemento, ou a ordem da mesma categoria, ao mesmo tempo**: a segunda gravação é recusada com aviso de que houve mudança, sem perder o texto digitado.
- **Complemento usado por uma consulta enquanto a pessoa confirma a exclusão**: a exclusão é recusada com aviso de que ele já foi usado.
- **Área fora da lista escrita no complemento**: a IA pode sugeri-la; o sistema não bloqueia, e o aceite da pessoa administradora é a proteção.
- **Complemento cadastrado com o prompt padrão ausente ou inativo**: é permitido, com aviso de que nada será usado até o padrão estar em uso.

## Requirements *(mandatory)*

### Functional Requirements

**Prompt padrão**

- **FR-001**: Cada tipo de consulta de IA MUST ter um único prompt padrão. O prompt atual `review-question` MUST ser o padrão da revisão de questões, sem recadastro e sem perda do histórico.

**Cadastro de complementos**

- **FR-002**: A pessoa MUST poder criar quantos complementos quiser para um tipo de consulta, cada um com título, categoria de prova e texto, inclusive mais de um para a mesma categoria.
- **FR-003**: A categoria MUST ser uma das cinco existentes: Vestibular, Concurso público, Exame da Ordem (OAB), ENEM ou Exames escolares.
- **FR-004**: O tipo de consulta e a categoria MUST NOT mudar depois da criação; o título e o texto MUST poder ser editados.
- **FR-005**: O título MUST ser obrigatório, ter até 100 caracteres e ser único entre os complementos do mesmo tipo de consulta e categoria, sem diferenciar maiúsculas de minúsculas.
- **FR-006**: O texto MUST seguir as regras dos prompts padrão (#42): não vazio, tamanho máximo, versões imutáveis, pré-visualização, comparação antes de salvar, recusa por conflito, histórico e volta de versão.
- **FR-007**: Na criação, a pessoa MUST poder escolher se o complemento já começa ativo; a opção vem marcada como ativo.
- **FR-008**: Cada complemento MUST poder ser ativado e desativado separadamente, com confirmação, sem criar versão e sem afetar os demais. Editar um complemento ou voltar uma versão dele MUST NOT mudar se ele está ativo.
- **FR-008a**: A pessoa MUST poder apagar, com confirmação, um complemento que nenhuma consulta de IA usou. O sistema MUST recusar a exclusão de um complemento já usado, com o motivo; prompts padrão MUST NOT ser apagados.
- **FR-009**: A pessoa MUST poder definir a ordem dos complementos de cada categoria. Um complemento novo entra no fim; ativar e desativar MUST NOT mudar a posição.
- **FR-010**: Criação, edição, ativação, desativação, ordenação e volta de versão MUST valer para as consultas iniciadas depois delas.

**Uso na consulta**

- **FR-011**: Ao revisar uma questão, o sistema MUST enviar à IA o prompt padrão seguido de todos os complementos ativos da categoria da prova, na ordem definida.
- **FR-012**: A categoria MUST ser a do edital da questão, tanto na revisão de uma questão quanto na do edital inteiro.
- **FR-013**: Sem complemento ativo para a categoria, ou sem categoria reconhecida, a consulta MUST ser igual à de hoje, só com o texto do prompt padrão.
- **FR-014**: Um complemento MUST NOT ser usado sem o prompt padrão: se o padrão não estiver em uso, a revisão MUST falhar com o mesmo motivo de hoje.
- **FR-015**: Quando houver complementos, o sistema MUST instruir a IA, de forma explícita e independente do texto cadastrado, de que o complemento prevalece sobre área e subárea e de que as regras de estrutura do texto e o formato da resposta são os do prompt padrão.
- **FR-016**: As sugestões MUST continuar dependendo do aceite da pessoa administradora, pelas regras da #15.

**Registro e exibição**

- **FR-017**: Cada consulta enviada à IA MUST registrar a versão do prompt padrão e, na ordem de envio, cada complemento usado, com título e versão do momento. O registro completo de uma consulta concluída MUST conter o texto exato enviado.
- **FR-018**: A versão de cada prompt MUST ser identificada só pelo texto dele, nunca pelo texto combinado, para que a contagem de consultas por versão do prompt padrão continue correta.
- **FR-019**: O Backoffice MUST mostrar, em cada revisão concluída, o prompt padrão e os complementos aplicados, com a versão de cada um, ou a indicação de que só o padrão foi usado.
- **FR-020**: O histórico de cada complemento MUST mostrar quantas consultas usaram cada versão dele.

**Telas, acesso e erros**

- **FR-021**: A página Prompts MUST mostrar os complementos junto do prompt padrão a que pertencem, agrupados por categoria e na ordem de envio, com título, situação, versão em uso, e data e autoria de quando ela entrou em uso. As categorias sem complemento MUST NOT ocupar a página: aparecem só ao escolher o tipo de prova em "Adicionar complemento".
- **FR-021a**: Para cada categoria com complementos, a página MUST oferecer "Ver texto final", só para leitura: o texto de instruções exato que uma consulta iniciada naquele momento enviaria, incluindo a instrução do FR-015. Sem complemento ativo, MUST mostrar só o texto do padrão; sem o padrão em uso, MUST avisar que as consultas falham.
- **FR-022**: Todas as operações MUST exigir pessoa autenticada no Backoffice, como nas demais telas.
- **FR-023**: Os erros MUST ser exibidos em português, a partir do código do erro; erros sem tradução MUST cair em mensagem genérica.

### Key Entities *(include if feature involves data)*

- **Prompt padrão** (já existe, #42): instrução única de um tipo de consulta de IA; define a estrutura do texto e o formato da resposta.
- **Complemento**: orientação adicional de um tipo de consulta para uma categoria de prova. Tem título, texto com versões próprias, situação (ativo ou inativo) e posição na ordem da categoria. Nunca é usado sozinho.
- **Categoria de prova** (já existe): característica do edital que define quais complementos se aplicam.
- **Consulta de IA** (já existe, #15): passa a registrar também os complementos usados, com título, versão e ordem.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Uma pessoa administradora cadastra um complemento com texto já escrito e o tem em vigor em menos de 3 minutos, sem acesso ao banco.
- **SC-002**: 100% das revisões pedidas em editais de uma categoria com complementos ativos usam todos eles, na ordem definida, e nenhum de outra categoria.
- **SC-003**: Em categorias sem complemento ativo, 100% das consultas enviam o mesmo texto de prompt que enviariam antes desta feature.
- **SC-004**: Para qualquer revisão concluída, a pessoa identifica em menos de 30 segundos, pela tela, quais complementos e versões foram usados.
- **SC-005**: Numa amostra de 50 questões da OAB revisadas com um complemento que liste as áreas do edital, pelo menos 90% das sugestões de área e subárea estão na lista. É medido pela pessoa administradora depois de cadastrar o texto, pois depende dele e da resposta da IA.

## Assumptions

- **Exclusão limitada**: só complementos nunca usados são apagados; assim as revisões antigas continuam ligadas às versões que usaram.
- **Categoria fixa**: um complemento criado na categoria errada é apagado (ou desativado, se já foi usado) e recriado na certa; trocar a categoria misturaria o histórico.
- **Edital da questão**: uma questão pertence a um único edital e pode aparecer em vários cadernos dele. Por isso a revisão avulsa já identifica o edital certo, e o pedido de revisão não muda para quem usa.
- **Tamanho**: cada complemento tem o mesmo limite dos prompts padrão (50.000 caracteres). Não há limite para a soma nem para a quantidade; mais texto significa mais tokens por revisão.
- **Conteúdo dos complementos**: o texto da OAB, com as áreas do edital, é escrito e cadastrado pela pessoa administradora depois da entrega; a feature não traz complementos prontos.
- **Tipos de consulta**: hoje só existe a revisão de questões; os complementos valem para tipos futuros sem exigir telas novas agora.
- **Dependência**: a #42 (tela de Prompts, edição e histórico) já está na `main`. Esta feature muda dois pontos dela: a consulta deixa de usar uma única versão de prompt, e passa a ser possível criar prompts novos, só como complementos.
- **Fora de escopo**: cadastro de áreas por categoria e bloqueio de áreas fora da lista; correção de gabarito; reclassificação automática das questões já revisadas; complementos por outro critério que não a categoria; testar prompts contra a IA antes de salvar; mudanças na página Uso de IA e no site público.
