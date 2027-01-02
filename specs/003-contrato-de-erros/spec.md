# Feature Specification: Contrato de erros localizados na API e exibição no Frontend e Backoffice

**Issue**: #3 — [Feature] Contrato de erros: Problem Details localizados na API e exibição no Frontend e Backoffice

**Feature Branch**: `feat/3-contrato-de-erros`

**Created**: 2027-01-02

**Status**: Draft

**Input**: Issue #3 — a API responde todos os erros 4xx/5xx em Problem Details (RFC 9457), com `code` estável, `traceId` e textos localizados; Frontend e Backoffice têm um handler central que exibe a mensagem recebida, sem dicionário próprio de erros da API. Segue a constituição 2.0.0 (princípio IX e "Erros da API").

## Clarifications

### Session 2027-01-02

- Q: No Backoffice, a falha de uma ação deve passar para o snackbar nas telas que já mostram o erro em texto fixo? → A: O snackbar avisa que a ação falhou, mas não é o único recurso: a tela complementa quando isso ajuda a entender o erro. Em erro de validação, o campo inválido também é destacado, com a sua mensagem.
- Q: Se a sessão expirar enquanto a pessoa edita algo no Backoffice e ela tentar salvar, como ela entra de novo? → A: O Backoffice vai direto para o login e depois volta à página. O que foi digitado se perde; é a única exceção à regra de preservar o conteúdo.
- Q: A API não valida o conteúdo da questão nem do texto de apoio. Como o destaque de campos funciona nesses editores? → A: A API passa a recusar o essencial: número da questão menor ou igual a zero, enunciado vazio, alternativa vazia e texto de apoio vazio (FR-030).
- Q: O que acontece se outro aviso chegar com o de erro 500 aberto? → A: O de erro 500 permanece; o mais recente dos novos aparece quando ele for fechado.
- Q: Como a tela de login mostra um e-mail ou uma senha recusados pela validação? → A: Junto do campo, como nos demais formulários. Credenciais inválidas continuam como mensagem geral da tela.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Saber que a operação falhou e por quê (Priority: P1)

A pessoa administradora salva, envia ou exclui algo no Backoffice. Se a operação falha, ela vê um aviso em português com o motivo. Hoje, salvar um texto de apoio inválido fecha o diálogo como se tivesse dado certo, e outras falhas não mostram nada.

**Why this priority**: uma falha apresentada como sucesso faz a pessoa perder trabalho sem perceber. É o problema mais grave da issue.

**Independent Test**: provocar uma falha em cada operação do Backoffice e conferir que todas avisam, com a mensagem enviada pela API, e que nenhuma é tratada como sucesso.

**Acceptance Scenarios**:

1. **Given** um texto de apoio que não existe mais, **When** a pessoa salva a edição dele, **Then** a API responde com erro de não encontrado, o diálogo continua aberto e o snackbar mostra o motivo.
2. **Given** uma operação recusada por uma regra de negócio, **When** a resposta chega, **Then** o snackbar mostra o `detail` recebido, sem texto alterado nem traduzido pelo Backoffice.
3. **Given** uma lista ou página que não consegue carregar os dados, **When** a consulta falha, **Then** a pessoa vê um aviso, e não uma lista vazia sem explicação.
4. **Given** que a API está fora do ar ou que a resposta não é um Problem Details válido, **When** uma operação falha, **Then** aparece a mensagem genérica do Backoffice, em português, sem o erro original.
5. **Given** uma tela cujo fluxo depende do tipo de erro (ex.: conflito de edição de um prompt), **When** esse erro ocorre, **Then** o fluxo continua como hoje, decidido pelo `code`.

---

### User Story 2 - Corrigir o formulário sem perder o que foi digitado (Priority: P1)

Quando a API recusa os dados de um formulário do Backoffice, o snackbar avisa que a operação falhou, e cada campo a corrigir fica destacado, com a sua mensagem. O diálogo continua aberto, com tudo o que ela digitou.

**Why this priority**: questões e textos de apoio são conteúdos longos; perdê-los por um erro de validação custa refazer o trabalho.

**Independent Test**: enviar dados recusados só pela API em cada diálogo de edição e conferir a mensagem no campo certo, o conteúdo preservado e o novo envio após a correção.

**Acceptance Scenarios**:

1. **Given** um diálogo de edição com um campo inválido, **When** a API recusa o envio, **Then** o snackbar avisa da falha, o campo fica destacado com a sua mensagem e o diálogo mantém tudo o que foi digitado.
2. **Given** um erro de validação de um campo que não existe no formulário, **When** a resposta chega, **Then** a mensagem aparece no snackbar.
3. **Given** uma resposta com erros de campos do formulário e de outros campos, **When** ela é exibida, **Then** nenhuma das mensagens é omitida.
4. **Given** um erro já exibido em um campo, **When** a pessoa corrige o valor e envia de novo com sucesso, **Then** o destaque e a mensagem somem e a operação termina normalmente.
5. **Given** uma sessão expirada, **When** a pessoa executa qualquer ação ou consulta no Backoffice, **Then** ela vai para o login, com o aviso de que a sessão expirou, e volta à mesma página depois de entrar.
6. **Given** uma questão com o enunciado ou uma alternativa sem conteúdo, **When** a pessoa salva, **Then** a API recusa, o campo correspondente fica destacado e nada é gravado.

---

### User Story 3 - Estudante entende por que o envio não foi aceito (Priority: P2)

Ao enviar o formulário de contato ou sinalizar um problema em uma questão, o estudante vê a mensagem da API. Hoje, uma mensagem de contato curta demais, recusada só pela API, resulta em "Não foi possível enviar sua mensagem. Tente novamente.", e tentar de novo não resolve.

**Why this priority**: melhora os dois únicos formulários públicos, mas o estudo de questões não depende deles.

**Independent Test**: enviar cada formulário com dados que só a API recusa e conferir a mensagem junto do campo, com os valores preservados.

**Acceptance Scenarios**:

1. **Given** uma mensagem de contato com menos de 10 caracteres, **When** o estudante envia, **Then** o motivo aparece junto do campo da mensagem e os valores preenchidos continuam no formulário.
2. **Given** uma sinalização recusada pela API por um campo inválido, **When** a resposta chega, **Then** a mensagem aparece junto do campo correspondente.
3. **Given** que o estudante passou do limite de envios, **When** tenta de novo, **Then** vê a mensagem da API sobre o limite.
4. **Given** um erro interno da API, **When** o estudante envia um formulário, **Then** vê a mensagem genérica da API, sem o `traceId` nem detalhes técnicos.
5. **Given** uma falha de rede entre o site e a API, **When** o estudante envia um formulário, **Then** vê a mensagem genérica do site, em português.

---

### User Story 4 - Todo erro da API chega no mesmo formato (Priority: P2)

Quem mantém o Frontend e o Backoffice trata qualquer erro da API do mesmo jeito, porque todos têm o mesmo formato, um código estável e um identificador de rastreio, seja qual for a origem do erro.

**Why this priority**: é o que permite um handler único em cada aplicação. As histórias 1 a 3 precisam dele nas operações que cobrem; esta história o estende a todas as respostas de erro.

**Independent Test**: provocar cada tipo de erro em toda a API e conferir formato, `code`, `traceId` e status.

**Acceptance Scenarios**:

1. **Given** uma requisição sem autenticação a um recurso protegido, **When** a API responde, **Then** o status é 401, sem redirecionamento, no formato do contrato.
2. **Given** uma pessoa autenticada sem permissão, **When** acessa o recurso, **Then** recebe 403 no formato do contrato.
3. **Given** uma rota inexistente, um corpo de requisição inválido ou o limite de requisições excedido, **When** a API responde, **Then** o erro (404, 400 ou 429) segue o mesmo formato.
4. **Given** uma falha inesperada fora do ambiente de desenvolvimento, **When** a API responde, **Then** o status é 500, com mensagem genérica e sem detalhes internos.
5. **Given** um `code` que já existia antes desta feature, **When** o mesmo erro ocorre, **Then** o `code` é o mesmo de antes.

---

### User Story 5 - Informar o erro interno ao suporte (Priority: P3)

Quando ocorre um erro interno no Backoffice, a pessoa administradora vê o `traceId` junto da mensagem e pode copiá-lo para quem vai investigar.

**Why this priority**: encurta a investigação, mas não impede nenhuma tarefa.

**Independent Test**: provocar um erro 500, copiar o `traceId` e localizar com ele o erro nos registros do servidor.

**Acceptance Scenarios**:

1. **Given** um erro 500, **When** o aviso aparece, **Then** ele mostra o `traceId` e uma ação para copiá-lo.
2. **Given** um `traceId` copiado, **When** ele é buscado nos registros do servidor, **Then** leva ao erro que ocorreu.
3. **Given** um erro 4xx, **When** o aviso aparece, **Then** ele não mostra o `traceId`.

---

### User Story 6 - Preparar os erros para outros idiomas (Priority: P3)

A API escolhe o idioma da mensagem pela preferência enviada na requisição. Por enquanto só existe `pt-BR`, mas um novo idioma entra sem mexer nas regras que geram os erros.

**Why this priority**: o ganho é futuro; hoje todo o público usa `pt-BR`.

**Independent Test**: pedir idiomas suportado, não suportado e nenhum, conferindo o idioma da resposta; em teste, registrar um segundo idioma só com recursos de texto.

**Acceptance Scenarios**:

1. **Given** uma requisição que pede `pt-BR`, **When** ocorre um erro, **Then** as mensagens vêm em `pt-BR` e a resposta informa esse idioma.
2. **Given** uma requisição sem idioma ou com um não suportado, **When** ocorre um erro, **Then** a resposta vem em `pt-BR` e informa `pt-BR`.
3. **Given** um `code` sem texto em `pt-BR`, **When** os testes automatizados rodam, **Then** eles falham e apontam o `code`.

### Edge Cases

- A resposta tem o formato do contrato, mas sem `detail` ou `code`, ou vem em HTML de um proxy: é tratada como resposta inválida e cai na mensagem genérica do cliente.
- Erro de validação sem nenhum item em `errors`: o cliente mostra o `detail`.
- Um campo tem mais de uma mensagem de validação: todas são exibidas.
- Enunciado, alternativa ou texto de apoio só com imagem ou fórmula: tem conteúdo e é aceito. Só marcação HTML sem texto, imagem ou fórmula conta como vazio.
- Um aviso chega enquanto o de erro 500 está aberto: ele espera o fechamento; se chegarem vários, aparece o mais recente.
- Um erro de validação em item de lista (ex.: uma alternativa da questão) sem campo correspondente na tela vai para o snackbar.
- Uma falha reúne erros de regra de negócio e de validação: a resposta usa o erro de negócio, com o seu `code` e status.
- A sessão expira com um diálogo de edição aberto: o diálogo fecha, o conteúdo digitado se perde e a pessoa vai para o login.
- Várias requisições recebem 401 ao mesmo tempo: há um só redirecionamento e um só aviso.
- Login com e-mail ou senha errados também responde 401, mas não é sessão expirada: a mensagem aparece na própria tela de login, sem redirecionamento.
- Várias consultas da mesma página falham juntas: a pessoa recebe o aviso, sem uma fila de mensagens idênticas.
- Reenvio ao IndexNow em que a questão foi publicada, mas o aviso falhou (503): a mensagem deixa claro que a publicação foi feita, e a tela a mostra como publicada, como hoje.
- A requisição foi cancelada pela própria pessoa (saiu da página): não há aviso de erro.
- O erro ocorre depois que a resposta começou a ser enviada (ex.: acompanhamento das revisões em tempo real): o formato não pode mais ser aplicado; a conexão é encerrada e o erro fica registrado.
- Preferência com vários idiomas e pesos: vale o idioma suportado de maior peso. Outras variantes do português recebem `pt-BR`.

## Requirements *(mandatory)*

### Functional Requirements

**API: contrato**

- **FR-001**: Toda resposta de erro 4xx/5xx da API MUST seguir o Problem Details, com `Content-Type: application/problem+json` e os campos `type`, `title`, `status`, `detail`, `instance`, `code` e `traceId`. Isso inclui 401, 403, 404 de rota, 429 e corpo de requisição inválido.
- **FR-002**: A geração das respostas de erro MUST ser centralizada no projeto de composição; nenhum controller MUST montar resposta de erro por conta própria.
- **FR-003**: Um comando que falha MUST NOT resultar em resposta de sucesso. O status MUST corresponder ao erro: 400 para dados inválidos, 404 para recurso inexistente e 409 para conflito com o estado atual.
- **FR-004**: Os erros que já usam outro status adequado (ex.: 403 e 423 no login, 503 no reenvio ao IndexNow) MUST mantê-lo.
- **FR-005**: Erros de validação MUST usar `code` = `validation.failed` e trazer em `errors` as mensagens por campo, identificado pelo nome usado na requisição.
- **FR-030**: A API MUST recusar, com `validation.failed`, a criação e a edição de questão com número menor ou igual a zero, enunciado vazio ou alternativa vazia, e de texto de apoio vazio. Imagem e fórmula contam como conteúdo. Tipo, áreas e quantidade de alternativas MUST NOT ganhar validação nova.
- **FR-006**: Exceções não tratadas MUST virar 500 com mensagem genérica; stack trace e detalhes internos MUST NOT aparecer fora do ambiente de desenvolvimento.
- **FR-007**: Uma requisição sem autenticação a um recurso protegido MUST receber 401, e sem permissão, 403; nenhuma das duas MUST ser redirecionada.
- **FR-008**: Os `code` existentes MUST NOT mudar. Erros que hoje não têm `code` MUST ganhar um, estável e específico o bastante para o cliente distinguir os casos.
- **FR-009**: O `traceId` da resposta MUST permitir localizar o erro nos registros do servidor.
- **FR-010**: As respostas de sucesso MUST manter o formato atual.

**API: localização**

- **FR-011**: `detail` e as mensagens de `errors` MUST vir de recursos de localização; nenhum texto de erro destinado ao usuário MUST ficar fixo em handlers, validators ou controllers.
- **FR-012**: As mensagens em `pt-BR` MUST ser próprias para exibição: dizem o que aconteceu e, quando houver, o que fazer, sem termos técnicos nem nomes internos de campos. Mensagens com limites MUST informar o valor (ex.: o máximo de caracteres).
- **FR-013**: `title` MUST ser em inglês e estável por `code`; os logs MUST continuar em inglês.
- **FR-014**: O idioma MUST ser negociado pelo `Accept-Language` e informado no `Content-Language` das respostas de erro; idioma ausente ou não suportado MUST resultar em `pt-BR`.
- **FR-015**: Um teste automatizado MUST falhar quando algum `code` não tiver texto em `pt-BR`.
- **FR-016**: Incluir um idioma MUST exigir apenas os novos recursos de texto e o registro do idioma.

**Backoffice**

- **FR-017**: Um handler central MUST exibir no snackbar o `detail` recebido quando uma ação falha. A tela MAY complementar o aviso no próprio conteúdo quando isso ajudar a entender ou resolver o erro. Todo carregamento que falha também MUST resultar em aviso visível.
- **FR-018**: Em erro de validação, além do aviso no snackbar, cada campo inválido que existe no formulário MUST ser destacado, com a sua mensagem junto dele. As mensagens de campos que não existem no formulário MUST aparecer no snackbar.
- **FR-019**: Diálogos de edição MUST continuar abertos, com o conteúdo digitado, quando a operação falha, e permitir novo envio. A única exceção é a sessão expirada (FR-029).
- **FR-029**: Quando a API responde que não há sessão válida (401), o Backoffice MUST levar a pessoa ao login, avisar que a sessão expirou e, depois do login, voltar à página em que ela estava. O 401 de credenciais inválidas no login MUST NOT ter esse efeito; a distinção MUST usar o `code`.
- **FR-020**: Em erro 500, o aviso MUST mostrar o `traceId`, com uma ação para copiá-lo, e ficar visível até a pessoa fechá-lo. Um aviso que chegue nesse intervalo MUST esperar o fechamento; se houver vários, aparece o mais recente.
- **FR-021**: Os textos próprios para erros da API (os dicionários do `ApiErrorService` e as mensagens por status nas telas, como login, envio de arquivos e reenvio ao IndexNow) MUST ser removidos.
- **FR-022**: Fluxos que dependem do tipo de erro MUST usar o `code`, nunca o texto da mensagem.

**Frontend**

- **FR-023**: Os formulários de contato e de sinalização MUST exibir as mensagens da API: as de validação junto do campo, as demais na área de erro geral do formulário, preservando os valores preenchidos.
- **FR-024**: O `traceId` MUST NOT aparecer para o estudante, nem na tela nem nos dados enviados ao navegador por esses formulários.

**Frontend e Backoffice**

- **FR-025**: Todas as chamadas à API MUST enviar `Accept-Language: pt-BR`, inclusive as feitas pelos servidores das aplicações.
- **FR-026**: Sem um Problem Details válido, a aplicação MUST exibir uma mensagem genérica própria, em português; o erro original MAY ir para o log, mas MUST NOT aparecer na interface.
- **FR-027**: A validação feita no próprio formulário, antes do envio, MUST continuar com textos do cliente.

**Testes**

- **FR-028**: Testes automatizados MUST cobrir pelo menos `validation.failed`, erros `*.not_found`, 401, 500 e o fallback de idioma.

### Key Entities

- **Erro da API**: resposta padronizada a uma requisição que falhou. Tem status, `code`, título em inglês, mensagem localizada, `traceId` e, na validação, as mensagens por campo.
- **Código de erro (`code`)**: identificador estável do tipo de erro, usado pelos clientes para decidir o fluxo. Cada um tem um título e um texto por idioma suportado.
- **Recurso de localização**: conjunto de textos de erro e de validação de um idioma. `pt-BR` é o padrão e sempre está completo.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: 100% das respostas de erro da API seguem o contrato, com `code`, `traceId` e mensagem em português.
- **SC-002**: Nenhuma operação que falha é apresentada como sucesso, e 100% das operações do Backoffice que falham mostram um aviso.
- **SC-003**: Nenhum diálogo de edição perde conteúdo digitado por causa de um erro, exceto quando a sessão expira.
- **SC-004**: 100% dos `code` têm texto em `pt-BR`, com verificação automática.
- **SC-005**: Nenhuma tela do Frontend ou do Backoffice exibe texto em inglês ou detalhe técnico vindo de um erro; a única exceção é o `traceId` no Backoffice.
- **SC-006**: Mudar o texto de um erro da API exige alteração em um único lugar, sem mexer no Frontend nem no Backoffice.
- **SC-007**: Com o `traceId` informado, quem investiga localiza o erro nos registros do servidor em uma única busca.

## Assumptions

- No Backoffice, login e carregamento de página ou painel podem mostrar a mensagem da API no lugar do conteúdo, como já fazem hoje, em vez do snackbar. No login, os erros de validação aparecem junto dos campos.
- A validação de conteúdo (FR-030) vale também ao editar questões e textos antigos: quem editar um registro incompleto precisa completá-lo para salvar.
- O `traceId` aparece nos erros 500, como pede a issue; os demais erros 5xx (ex.: 503) mostram só a mensagem.
- Falhas da verificação de sessão em segundo plano e do logout não geram aviso: levam ao login, como hoje. Telas que já pedem confirmação antes de descartar alterações (ex.: editor de prompts) continuam pedindo, também na ida ao login por sessão expirada.
- No Frontend, o envio de estatísticas em segundo plano continua sem aviso ao estudante. A página de erro do site mantém os textos próprios.
- As mensagens aparecem nas áreas de erro que os formulários do Frontend já têm, sem mudança de layout. A etapa de design confirma se há escopo visual.
- A descrição da sinalização passa a ser opcional também na API, com até 500 caracteres, como o formulário já informa. Hoje a API a exige, e a mensagem de erro contradiria o rótulo "Descrição (opcional)".
- Os workers não respondem requisições e não mudam, salvo por textos de validação que compartilhem com a API.
- API, Frontend e Backoffice são os únicos consumidores e são publicados juntos, em um único PR; não é preciso manter o formato antigo.
- A dependência da emenda 2.0.0 da constituição foi atendida pelo merge do PR #57 em 02/01/2027.

### Fora de escopo

- Textos de erro em outros idiomas além de `pt-BR`.
- i18n das telas do Frontend (#56).
- Tradução do conteúdo de questões e editais.
- Motivos de falha de uma revisão por IA (`timeout`, `provider_error` etc.): são estado da revisão, e os rótulos continuam no Backoffice.
