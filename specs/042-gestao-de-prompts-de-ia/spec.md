# Feature Specification: Gestão de prompts de IA no Backoffice

**Issue**: #42 — [Feature] Gestão de prompts de IA no Backoffice

**Feature Branch**: `feat/42-gestao-de-prompts-de-ia`

**Created**: 2026-12-20

**Status**: Draft

**Input**: Issue #42 — adicionar ao menu **IA** do Backoffice (criado na #15) uma página **Prompts** para listar, visualizar, editar e formatar os prompts usados pelo processamento de IA (ex.: `review-question`), hoje cadastrados direto no banco de documentos. Pontos a definir: versionamento por hash do texto, validação e pré-visualização antes de salvar, histórico com volta a uma versão anterior e acesso restrito à administração.

## Clarifications

### Session 2026-12-20

- Q: Quem pode ver e editar os prompts: só Admin, ou também o perfil Backoffice? → A: O projeto ainda não trabalha com perfis distintos; os prompts seguem a mesma regra de acesso das demais telas do Backoffice (qualquer pessoa autenticada no painel).
- Q: O histórico recupera as versões usadas antes desta feature, a partir dos registros das consultas? → A: Não; o histórico começa com o texto atual de cada prompt como primeira versão. Consultas antigas com outro hash aparecem como "versão anterior ao histórico".
- Q: A página Uso de IA passa a mostrar a versão do prompt de cada consulta, com link? → A: Não; a ligação entre consulta e versão fica só no histórico de Prompts (contagem de consultas por versão) e a página Uso de IA não muda.

### Session 2026-12-31 (decisões da #49)

- Cada tipo de consulta de IA tem um único prompt **padrão**; os prompts desta feature são os padrões (`review-question` é o da revisão de questões).
- A #49 acrescentará prompts **complementares**, em qualquer quantidade, vinculados a uma categoria de prova e enviados depois do padrão. Eles ficam fora do escopo desta feature, que só não deve impedi-los.
- Cada prompt tem versões e hash próprios. O hash de uma versão é sempre o do texto daquele prompt, nunca o de textos combinados.

### Session 2026-12-31 (análise)

- Q: Como reativar um prompt inativo sem mudar o texto? → A: A tela do prompt inativo tem um botão "Reativar", com confirmação; a versão em uso continua a mesma.
- Q: Qual data e autoria aparecem com a versão em uso? → A: Quando e por quem ela entrou em uso (numa volta, a data da volta). Editar só a descrição não muda essa data.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Ver os prompts e o texto em uso (Priority: P1)

No menu lateral do Backoffice, sob **IA**, a pessoa administradora abre a página **Prompts**. Ela vê a lista de todos os prompts que o sistema usa: nome, descrição, para que serve, a versão em uso (identificador curto), quando e por quem ela foi definida, e a situação ("em uso" ou "não cadastrado"). Ao clicar em um prompt, vê o texto completo da versão em uso já formatado para leitura.

**Why this priority**: hoje ninguém consegue ver o prompt sem acessar o banco direto. Ver o texto em uso é o mínimo para entender por que a IA respondeu de certo jeito, e é a base para editar.

**Independent Test**: com o prompt `review-question` cadastrado, abrir a página Prompts e conferir que ele aparece com a versão em uso e que o texto exibido é idêntico ao usado pelas revisões por IA.

**Acceptance Scenarios**:

1. **Given** a pessoa administradora logada, **When** ela abre IA → Prompts, **Then** vê a lista de todos os prompts conhecidos pelo sistema, com nome, descrição, versão em uso, e quando e por quem ela entrou em uso.
2. **Given** um prompt usado pelo sistema que ainda não foi cadastrado, **When** a lista é exibida, **Then** ele aparece como "não cadastrado", com o aviso de que as consultas de IA que dependem dele falham até ele ser cadastrado.
3. **Given** um prompt na lista, **When** a pessoa o abre, **Then** vê o texto completo da versão em uso, formatado (títulos, listas, ênfases e blocos de código), com a opção de ver o texto puro.
4. **Given** uma pessoa não autenticada no Backoffice, **When** ela tenta abrir a página ou acessar os dados de prompts, **Then** o acesso é negado.

---

### User Story 2 - Editar um prompt com validação e pré-visualização (Priority: P1)

A pessoa abre um prompt e clica em "Editar". Ela altera o texto num editor de texto puro, com pré-visualização lado a lado da formatação, e pode ajustar a descrição. Antes de salvar, vê o que mudou em relação à versão em uso e os avisos de validação. Ao salvar, o texto vira uma nova versão, que passa a ser usada nas próximas consultas de IA; consultas já feitas continuam ligadas à versão que usaram. Para um prompt "não cadastrado", a mesma tela cria a primeira versão.

**Why this priority**: é o objetivo da issue — ajustar o prompt sem acesso ao banco e sem risco de quebrar a IA com um texto inválido.

**Independent Test**: editar o `review-question`, salvar, disparar uma revisão por IA e conferir que a consulta registrada aponta para a nova versão, enquanto as consultas anteriores continuam apontando para a versão antiga.

**Acceptance Scenarios**:

1. **Given** um prompt em uso, **When** a pessoa edita o texto, **Then** a pré-visualização formatada é atualizada enquanto ela digita.
2. **Given** um texto editado, **When** a pessoa pede para salvar, **Then** o Backoffice mostra as diferenças em relação à versão em uso (trechos removidos e incluídos) e pede confirmação.
3. **Given** a confirmação, **When** o texto é salvo, **Then** é criada uma nova versão, identificada pelo hash do texto, que passa a ser a versão em uso; a anterior continua no histórico.
4. **Given** um texto vazio ou só com espaços, ou acima do tamanho máximo, **When** a pessoa tenta salvar, **Then** o salvamento é recusado com a mensagem do motivo em português e nada muda.
5. **Given** um texto idêntico ao da versão em uso, **When** a pessoa salva, **Then** nenhuma versão nova é criada e ela é avisada de que o texto não mudou; se só a descrição mudou, só a descrição é atualizada.
6. **Given** que outra pessoa salvou uma versão nova depois que a edição começou, **When** a primeira pessoa tenta salvar, **Then** o salvamento é recusado com aviso de que o prompt mudou, e ela pode recarregar a versão nova sem perder o texto que digitou.
7. **Given** uma revisão por IA em andamento quando uma nova versão é salva, **When** a consulta termina, **Then** ela continua registrada com a versão que de fato usou.

---

### User Story 3 - Histórico de versões e volta a uma versão anterior (Priority: P2)

Na tela do prompt, a pessoa abre o histórico e vê todas as versões, da mais recente para a mais antiga: identificador, data, autoria, se é a versão em uso e quantas consultas de IA a usaram. Ela pode abrir qualquer versão, comparar com a versão em uso e escolher "Voltar para esta versão". A volta faz aquela versão passar a ser a versão em uso, sem apagar nada do histórico.

**Why this priority**: dá segurança para editar — se uma mudança piorar as respostas da IA, dá para desfazer em segundos. Depende da edição existir.

**Independent Test**: salvar duas versões, voltar para a primeira e conferir que a próxima consulta de IA usa a primeira versão e que o histórico mostra as duas versões e o registro da volta.

**Acceptance Scenarios**:

1. **Given** um prompt com três versões, **When** a pessoa abre o histórico, **Then** vê as três, com a em uso destacada, cada uma com data, autoria e número de consultas que a usaram.
2. **Given** uma versão antiga, **When** a pessoa a abre, **Then** vê o texto formatado e a comparação com a versão em uso.
3. **Given** uma versão antiga, **When** a pessoa escolhe "Voltar para esta versão" e confirma, **Then** ela passa a ser a versão em uso, o histórico registra quem voltou e quando, e nenhuma versão é apagada.
4. **Given** uma consulta de IA feita depois do início do histórico, **When** se procura a versão usada por ela, **Then** o texto daquela versão está disponível no histórico do prompt.
5. **Given** uma consulta de IA anterior a esta feature, cujo hash não está no histórico, **When** se procura a versão usada por ela, **Then** ela é indicada como "versão anterior ao histórico".

---

### Edge Cases

- **Voltar para a versão que já está em uso**: a ação não aparece para ela.
- **Salvar um texto igual a uma versão antiga** (não a atual): não cria versão duplicada; aquela versão volta a ser a em uso e o histórico registra o evento, como numa volta.
- **Prompt cadastrado no banco que o sistema não usa mais** (nome desconhecido pelo código): aparece na lista como "não usado pelo sistema", só para consulta.
- **Texto com formatação malformada** (ex.: bloco de código sem fechamento): é aceito, porque o provedor de IA recebe o texto puro; a pré-visualização mostra como o texto ficará e um aviso não bloqueante é exibido.
- **Prompt atual inativo** (situação herdada do cadastro direto no banco): aparece como "inativo" com o mesmo aviso de "não cadastrado"; salvar uma versão o reativa, e o botão "Reativar" faz o mesmo sem mudar o texto.
- **Falha ao salvar** (rede ou servidor): nada muda, a pessoa vê uma mensagem genérica em português e o texto digitado continua no editor.
- **Pessoa sai da tela com alterações não salvas**: o Backoffice pede confirmação antes de descartar.

## Requirements *(mandatory)*

### Functional Requirements

**Acesso e navegação**

- **FR-001**: O Backoffice MUST oferecer a página **Prompts** no item **IA** do menu lateral, ao lado de **Uso de IA**.
- **FR-002**: A página e todas as operações de prompts (listar, ver, editar, histórico, voltar versão) MUST seguir a mesma regra de acesso das demais telas do Backoffice: exigem pessoa autenticada no painel; acessos sem autenticação MUST ser negados.

**Listagem e visualização**

- **FR-003**: O sistema MUST listar todos os prompts que o código usa, mesmo os ainda não cadastrados, e também os cadastrados que o código não usa mais, com situação "em uso", "não cadastrado", "inativo" ou "não usado pelo sistema".
- **FR-004**: Cada prompt MUST exibir nome, descrição, versão em uso (identificador curto derivado do hash), e a data e a autoria de quando essa versão entrou em uso. Mudar só a descrição MUST NOT alterar essa data.
- **FR-005**: O texto de qualquer versão MUST poder ser visto formatado (títulos, listas, ênfases, blocos de código) e como texto puro.

**Edição e versionamento**

- **FR-006**: A pessoa MUST poder editar o texto e a descrição de um prompt, com pré-visualização formatada atualizada durante a digitação.
- **FR-007**: Antes de salvar, o Backoffice MUST mostrar as diferenças entre o texto editado e a versão em uso e pedir confirmação.
- **FR-008**: O identificador de cada versão MUST ser o hash do texto, calculado do mesmo jeito que o hash já registrado nas consultas de IA, de modo que toda consulta feita a partir do início do histórico localize a versão que usou.
- **FR-009**: Salvar um texto diferente da versão em uso MUST criar uma nova versão e torná-la a versão em uso; salvar um texto igual a uma versão existente MUST NOT duplicar a versão.
- **FR-010**: Versões MUST NOT ser apagadas nem alteradas depois de criadas; o histórico é só de inclusão.
- **FR-011**: O salvamento MUST ser recusado, com motivo em português no Backoffice, quando o texto estiver vazio/só com espaços ou passar do tamanho máximo (ver Assumptions).
- **FR-012**: O salvamento MUST ser recusado quando a versão em uso tiver mudado desde o início da edição, sem perder o texto digitado.
- **FR-013**: Formatação malformada MUST gerar aviso não bloqueante, não recusa.
- **FR-014**: A nova versão em uso MUST valer para toda consulta de IA iniciada depois do salvamento; consultas já iniciadas MUST continuar registradas com a versão que usaram.
- **FR-015**: Para um prompt "não cadastrado" ou "inativo", o salvamento MUST criar a versão e deixar o prompt em uso. Um prompt "inativo" MUST também poder ser reativado sem editar, por um botão na tela dele, com confirmação e sem criar versão.

**Histórico e volta de versão**

- **FR-016**: O histórico MUST listar todas as versões de um prompt, da mais recente para a mais antiga, com identificador, data, autoria, indicação da versão em uso e número de consultas de IA que usaram cada versão.
- **FR-017**: A pessoa MUST poder abrir qualquer versão e compará-la com a versão em uso.
- **FR-018**: A pessoa MUST poder voltar para uma versão anterior, após confirmação; a versão escolhida passa a ser a em uso.
- **FR-019**: O sistema MUST registrar cada troca da versão em uso (nova versão, volta, reuso de texto antigo) com autoria e data.

**Erros**

- **FR-020**: Erros das operações de prompts MUST ser exibidos ao usuário em português, a partir do código do erro; erros sem tradução MUST cair em mensagem genérica.

### Key Entities *(include if feature involves data)*

- **Prompt**: instrução usada pelo processamento de IA, identificada por um nome estável conhecido pelo código (ex.: `review-question`). Nesta feature, cada prompt conhecido é o padrão, único, de um tipo de consulta. Tem descrição, situação e aponta para a versão em uso.
- **Versão do prompt**: texto imutável de um prompt, identificado pelo hash do texto; guarda data e autoria da criação. Um prompt tem uma ou mais versões.
- **Troca de versão**: registro de que a versão em uso de um prompt mudou: de qual para qual, por quê (nova versão, volta, reuso), por quem e quando.
- **Consulta de IA** (já existe, #15): continua registrando o nome do prompt e o hash da versão usada; é por esse hash que se liga à versão do prompt e se conta o uso de cada versão.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Uma pessoa administradora consegue alterar um prompt e ter a mudança em vigor em menos de 3 minutos, sem acesso direto ao banco.
- **SC-002**: 100% das consultas de IA feitas a partir do início do histórico têm o texto da versão de prompt que usaram disponível no histórico.
- **SC-003**: Voltar um prompt para uma versão anterior leva menos de 30 segundos e vale para a consulta de IA seguinte.
- **SC-004**: Nenhum texto vazio ou acima do limite chega a ser usado numa consulta de IA.
- **SC-005**: Nenhuma pessoa sem autenticação no Backoffice consegue ver ou alterar prompts.

## Assumptions

- **Perfil de acesso**: o projeto ainda não diferencia perfis; o "acesso restrito à administração" da issue é atendido pela autenticação do Backoffice, como nas demais telas. Restringir por perfil fica para quando houver perfis distintos.
- **Prompts conhecidos**: o conjunto de prompts é definido pelo código (os nomes já centralizados no sistema). Nesta feature, a página não cria prompts com nomes novos nem apaga prompts: um padrão novo só faz sentido quando o código passa a usá-lo. A criação de complementares virá com a #49.
- **Formato do texto**: o prompt é texto puro com marcação Markdown; a formatação é só para leitura no Backoffice. O provedor de IA continua recebendo o texto exatamente como salvo.
- **Hash**: o identificador da versão é o mesmo SHA-256 do texto já gravado nas consultas pela #15; o identificador curto exibido são os primeiros caracteres do hash.
- **Tamanho máximo**: 50.000 caracteres por versão, folgado para os prompts atuais e baixo o bastante para evitar colagens acidentais.
- **Início do histórico**: na entrada da feature, o texto atual de cada prompt cadastrado vira a primeira versão do histórico. Versões usadas antes disso não são recuperadas (o texto delas continua no registro completo de cada consulta, guardado pela #15); consultas com esses hashes aparecem como "versão anterior ao histórico".
- **Validação semântica**: não há teste automático do prompt contra a IA antes de salvar (custaria tokens); a validação é estrutural (vazio, tamanho, formatação).
- **Edição concorrente**: é rara (equipe pequena); basta detectar e recusar o salvamento em conflito, sem edição colaborativa.
- **Dependência**: requer o menu **IA**, a página **Uso de IA** e o registro de consultas com hash do prompt, entregues na #15.
- **Fora de escopo**: mudanças na página Uso de IA (ela não mostra a versão do prompt de cada consulta), prompts complementares por categoria de prova (#49), criar ou apagar prompts, testar prompts contra a IA, variáveis/marcadores no texto do prompt, e configuração de modelo ou parâmetros da IA por prompt.
