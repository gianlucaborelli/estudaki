# Feature Specification: Correção de questões por IA com aceite humano e controle de tokens

**Issue**: #15 — [Feature] Correção de questões por IA com histórico no S3 e consumo de tokens no PostgreSQL

**Feature Branch**: `feat/15-correcao-de-questoes-por-ia`

**Created**: 2026-12-19

**Status**: Draft

**Input**: Issue #15 (corpo refinado e comentário de 2026-12-19, que trouxe para o escopo a aplicação de correções **aceitas pelo usuário**).

## Clarifications

### Session 2026-12-19

- Q: O que acontece com uma revisão que fica "pendente" para sempre (pedido perdido ou processamento caído)? → A: Passado um prazo configurável (padrão 30 min) sem conclusão, ela vira "falha" com motivo "tempo esgotado" e deixa de bloquear novos pedidos.
- Q: Ao revisar de novo um edital, questões com revisão já "decidida" são reenviadas à IA? → A: Sim; só são puladas as com revisão pendente ou aguardando decisão (revisões decididas ou com falha não bloqueiam).
- Q: Se a pessoa aceita a área principal e recusa as subáreas (ou o contrário) e a combinação fica inválida? → A: Os itens continuam separados; o aceite que resultar em classificação inválida é recusado com mensagem explicando o motivo e o item segue pendente.
- Q: Imagens de uma questão são enviadas à IA? → A: Não; só o texto é enviado e cada imagem entra como marcador ("[imagem]"), sem o conteúdo.
- Q: O Backoffice pede confirmação antes de disparar a revisão de um edital? → A: Sim, mostrando quantas questões serão enviadas e quantas serão puladas por estarem em andamento.
- Q: Onde e como a revisão é exibida no Backoffice? → A (definido pelo usuário): botão "Revisar com IA" na toolbar da aba Questões de "Gerenciar exames", que abre um modal com todas as questões do edital; nele se dispara "Revisar tudo" ou a revisão de uma questão, se vê a última revisão da questão clicada (vazio se não houver), se consulta o histórico e se aceitam/recusam os itens.
- Q: A tela espera todas as revisões terminarem? → A (definido pelo usuário): não; cada revisão concluída atualiza o modal em tempo real (proposta: WebSocket), permitindo decidir uma questão enquanto as outras ainda estão na IA.
- Q: Alterações que não viram item aplicável (gabarito, letras, estrutura, imagens) são mostradas? → A: A revisão é só de forma (OCR, digitação, pontuação): o texto das alternativas pode ser corrigido, mas a revisão não julga se a alternativa está certa nem altera o gabarito, as letras, a ordem ou o sentido; alterações desse tipo são descartadas sem aviso.
- Q: Onde fica a tela de uso de IA no Backoffice? → A: Novo item "IA" no menu lateral, com a página "Uso de IA"; a edição de prompts (também sob "IA") fica para a issue #42.
- Q: Há ações "Aceitar todos"/"Recusar todos" no painel da revisão? → A: Não; cada item é aceito ou recusado individualmente.
- Q: E quando um mesmo campo tem várias correções (ex.: alternativa com dois erros, um a corrigir e outro que está assim no caderno oficial)? → A (definido pelo usuário): cada correção dentro do campo é uma **mudança** decidida separadamente; a pessoa decide todas as mudanças do campo e confirma o campo de uma vez. Não há "aceitar/recusar tudo" nem no campo. Desenho em `design-revisao-por-mudanca.md`.
- Q: Como evitar que a IA sugira de novo uma correção recusada porque o erro está no caderno original? → A (definido pelo usuário): a mudança pode ser **recusada com observação**; a observação fica guardada, vai para a IA nas próximas revisões e, se a IA repetir exatamente a mesma sugestão, ela é escondida automaticamente.
- Q: Como perceber diferenças sutis (ex.: `”` → `"`)? → A (definido pelo usuário, absorve a #44): cada mudança é destacada (removido/incluído), com etiqueta para caracteres parecidos e para "Só pontuação/tipografia"; mudanças de tipografia continuam sendo decididas uma a uma.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Revisar um edital inteiro com IA (Priority: P1)

Em "Gerenciar exames", aba Questões, a pessoa administradora clica no botão "Revisar com IA" da toolbar. Abre-se o modal de revisão, com a lista de todas as questões do edital e a situação da revisão mais recente de cada uma. Ela clica em "Revisar tudo"; antes do disparo, o Backoffice pede confirmação mostrando quantas questões serão enviadas e quantas serão puladas por já estarem em andamento. Confirmado, o sistema dispara uma revisão por questão do edital, sem travar a tela, e mostra o andamento: quantas estão aguardando a IA, quantas falharam, quantas aguardam decisão e quantas já foram decididas. Questões que já têm uma revisão em andamento são puladas e contadas como "já em andamento". Cada revisão que termina atualiza o modal na hora (situação da questão na lista e contadores), sem recarregar a página e sem esperar as demais.

**Why this priority**: é o uso principal — editais importados têm muitos erros de OCR, digitação e classificação, e revisar questão a questão à mão é inviável. Sem o disparo e o acompanhamento, nada mais acontece.

**Independent Test**: pedir a revisão de um edital com N questões e verificar que o andamento evolui de "aguardando IA" para "aguardando decisão"/"decidida"/"falhou", somando N (menos as puladas), sem que nenhuma questão seja alterada.

**Acceptance Scenarios**:

1. **Given** a aba Questões de "Gerenciar exames" de um edital, **When** a pessoa clica em "Revisar com IA" na toolbar, **Then** abre o modal de revisão com todas as questões do edital e a situação da revisão mais recente de cada uma ("sem revisão" quando não houver).
2. **Given** um edital com 30 questões, 4 delas com revisão em andamento, **When** a pessoa clica em "Revisar tudo" no modal, **Then** o Backoffice pede confirmação informando 26 a enviar e 4 puladas; se a pessoa cancelar, nada é criado.
3. **Given** um edital com 30 questões sem revisão em andamento, **When** a pessoa confirma "Revisar tudo", **Then** o sistema registra 30 revisões pendentes, responde de imediato e o andamento passa a mostrar 30 aguardando a IA.
4. **Given** um edital em que 5 questões já têm revisão pendente ou aguardando decisão, **When** a pessoa pede a revisão do edital, **Then** só as demais são enviadas e a resposta informa 5 "já em andamento".
5. **Given** que o envio de alguns pedidos falhou, **When** o disparo termina, **Then** essas revisões ficam como falhas com o motivo "não foi possível enviar o pedido" e a resposta informa quantas falharam.
6. **Given** que a IA falhou em uma questão (erro do provedor, resposta inválida ou prompt inexistente), **When** a falha é registrada, **Then** só aquela revisão fica como falha e as demais seguem normalmente.
7. **Given** que a IA não sugeriu nenhuma mudança para uma questão, **When** a revisão termina, **Then** ela já aparece como decidida, sem exigir ação.
8. **Given** o modal aberto com revisões aguardando a IA, **When** a revisão de uma questão termina (com sugestões, sem mudanças ou com falha), **Then** a situação daquela questão e os contadores são atualizados no modal em poucos segundos, sem recarregar; se aquela questão estiver aberta, a revisão dela é carregada.
9. **Given** que a atualização em tempo real caiu (conexão perdida), **When** ela volta ou a pessoa reabre o modal, **Then** o modal mostra a situação atual de todas as questões, sem perder nenhuma conclusão.

---

### User Story 2 - Aceitar ou recusar cada correção sugerida (Priority: P1)

No modal de revisão, a pessoa clica em uma questão da lista. Se ela não tem revisão, nada é mostrado além da opção de revisar; se tem, carrega a revisão mais recente, com a lista de mudanças campo a campo — enunciado, cada texto de apoio, cada alternativa, área principal e subáreas (todas as subáreas juntas como um item) — com o antes e o depois, mais os defeitos apontados pela IA (tipo, descrição, severidade) e o resumo como justificativa. Dentro de cada item, cada correção é uma mudança destacada no texto; para cada mudança ela aceita, recusa ou recusa com observação (ex.: "está assim no caderno oficial") e então confirma o item. Só as mudanças aceitas são aplicadas na questão; as recusadas não mudam nada, e as observações evitam que a mesma sugestão volte em revisões futuras.

**Why this priority**: é o valor da feature — a IA só sugere, e o aceite item a item permite aproveitar as correções boas sem engolir as erradas.

**Independent Test**: abrir uma revisão com 3 campos alterados, aceitar 2 e recusar 1; verificar que a questão passou a ter exatamente os 2 valores aceitos e que a revisão ficou decidida. Numa alternativa com 2 mudanças, aceitar uma e recusar a outra com observação; verificar que só a aceita foi aplicada e que, numa nova revisão em que a IA repita a recusada, ela não aparece.

**Acceptance Scenarios**:

1. **Given** uma questão sem nenhuma revisão, **When** a pessoa a clica no modal, **Then** o painel da questão não mostra revisão, só a opção de revisá-la.
2. **Given** uma questão com várias revisões, **When** a pessoa a clica no modal, **Then** é carregada a revisão mais recente.
3. **Given** uma revisão aguardando decisão, **When** a pessoa a abre, **Then** vê um item por campo que mudou, com o antes e o depois, e os defeitos e o resumo da IA; campos que não mudaram não aparecem.
4. **Given** um item de enunciado, alternativa, área ou subáreas, **When** a pessoa o aceita, **Then** o novo valor é gravado na questão pelo mesmo caminho de uma edição normal.
5. **Given** um item recusado, **When** a decisão é gravada, **Then** a questão não muda e o item fica registrado como recusado, com quem decidiu e quando.
6. **Given** que todos os itens de uma revisão foram decididos, **When** a última decisão é gravada, **Then** a revisão passa a decidida.
7. **Given** um item cujo valor atual na questão já não é igual ao valor original da revisão (a questão foi editada depois, ou outra revisão já corrigiu o mesmo texto de apoio), **When** a pessoa abre a revisão ou tenta aceitar o item, **Then** o item aparece como desatualizado e não pode ser aplicado.
8. **Given** um item de texto de apoio usado por várias questões, **When** a pessoa o vê, **Then** a tela avisa quantas questões usam aquele texto; ao aceitar, a correção vale para todas elas.
9. **Given** que a IA alterou o gabarito, a letra de uma alternativa ou a estrutura da questão, **When** a lista de mudanças é montada, **Then** essas alterações são descartadas: não viram itens nem avisos, e uma revisão que só tinha esse tipo de alteração fica como decidida.
10. **Given** a alternativa E com "com os o países ... da UniãoEuropéia" corrigida para "com os países ... da União Européia", **When** a pessoa abre o item, **Then** vê duas mudanças destacadas separadamente ("remove 'o'" e "UniãoEuropéia → União Européia").
11. **Given** essas duas mudanças, **When** a pessoa aceita a segunda, recusa a primeira com a observação "Está assim no caderno oficial." e confirma o item, **Then** a questão passa a ter "com os o países ... da União Européia", o item fica parcialmente aceito e a observação é guardada com quem e quando.
12. **Given** um item com mudanças ainda sem decisão, **When** a pessoa tenta confirmá-lo, **Then** a confirmação não é permitida até todas as mudanças do item estarem decididas.
13. **Given** a observação do cenário 11, **When** uma nova revisão da questão é feita e a IA sugere de novo exatamente a mesma remoção, no mesmo lugar, **Then** a observação foi enviada à IA, a mudança repetida não aparece, e o item mostra "1 sugestão repetida escondida" com a observação; se não sobrar mudança no campo, o item não aparece.
14. **Given** uma mudança que só troca `”` por `"`, **When** a pessoa a vê, **Then** a mudança mostra uma etiqueta com o caractere de cada lado e o nome ("aspas curvas → aspas retas") e o item indica "Só pontuação/tipografia".

---

### User Story 3 - Revisar uma questão avulsa e consultar o histórico (Priority: P2)

No modal de revisão, com uma questão selecionada, a pessoa pede a revisão só daquela questão e, quando houver revisões anteriores, abre o histórico de revisões dela (datas, quem pediu, situação e decisões tomadas), podendo abrir qualquer revisão anterior para consulta, e vê as observações registradas para a questão e seus textos de apoio.

**Why this priority**: útil para corrigir uma questão específica depois da revisão em lote ou após uma edição, mas o lote por edital já entrega a maior parte do valor.

**Independent Test**: pedir a revisão de uma questão, aguardar a conclusão e ver a revisão no histórico da questão.

**Acceptance Scenarios**:

1. **Given** uma questão sem revisão em andamento, **When** a pessoa pede a revisão, **Then** uma revisão pendente é criada para ela.
2. **Given** uma questão com revisão pendente ou aguardando decisão do mesmo tipo, **When** a pessoa pede outra, **Then** o pedido é recusado com mensagem em português explicando que já há revisão em andamento.
3. **Given** uma questão com revisões anteriores, **When** a pessoa abre o histórico, **Then** vê todas, da mais recente para a mais antiga, com a situação de cada uma.
4. **Given** uma questão sem revisões, **When** ela é selecionada no modal, **Then** a opção de histórico não aparece (ou aparece desabilitada).

---

### User Story 4 - Acompanhar o gasto de tokens (Priority: P3)

A pessoa administradora abre, no menu lateral do Backoffice, o item "IA" → "Uso de IA" e vê, para um período, o total de consultas e de tokens de entrada e de saída, agrupado por dia (horário de Brasília) e por modelo, podendo filtrar por tipo de consulta, modelo e edital.

**Why this priority**: controle de custo é necessário, mas não bloqueia o fluxo de revisão; pode chegar depois das revisões funcionarem.

**Independent Test**: após revisar um edital, filtrar a tela de uso por aquele edital e período e conferir que o total de consultas bate com as revisões concluídas e que os tokens são somados.

**Acceptance Scenarios**:

1. **Given** consultas feitas em dias diferentes, **When** a pessoa escolhe um período, **Then** vê os totais e a quebra por dia no fuso de Brasília e por modelo.
2. **Given** um filtro por edital, **When** aplicado, **Then** só as consultas originadas daquele edital entram nos totais.
3. **Given** que o mesmo pedido foi reentregue pela fila, **When** o gasto é consultado, **Then** a consulta aparece e é paga uma única vez.

---

### Edge Cases

- Pedido reentregue para o processamento de IA: se a consulta já foi concluída, só se repete o aviso de conclusão, sem nova chamada ao provedor; se falhou, nada é feito (um novo pedido usa outro identificador); se estava em processamento, ela é retomada.
- Aviso de conclusão repetido ou de outro tipo de consulta: é ignorado pela revisão de questões, sem duplicar efeitos.
- Edital sem questões: o disparo responde com zero enviadas e não cria revisões.
- Questão excluída ou inexistente ao abrir/decidir uma revisão: a operação é recusada com erro claro, sem aplicar nada.
- Decisão enviada para um item já decidido ou inexistente: é recusada.
- Aceite de área principal ou subáreas que deixaria a classificação inválida (ex.: aceitar a nova área e recusar as novas subáreas): o aceite é recusado com mensagem explicando o motivo, nada é aplicado e o item continua pendente (a pessoa pode aceitar o outro item primeiro ou recusar este).
- Duas pessoas decidindo a mesma revisão ao mesmo tempo: o primeiro aceite vale; o segundo vê o item como desatualizado ou já decidido.
- Resposta da IA que não segue o formato esperado: a consulta é registrada como falha (resposta inválida), sem lançar erro para as demais.
- Provedor de IA lento ou instável: falhas transitórias são retentadas com limite de tempo; esgotadas as tentativas, a consulta falha.
- Muitas questões ao mesmo tempo: o número de consultas simultâneas ao provedor é limitado por configuração.
- Revisão pendente que nunca recebe o aviso de conclusão (pedido perdido, processamento caído): passado o prazo configurável (padrão 30 min), ela vira falha com o motivo "tempo esgotado"; um aviso que chegue depois é ignorado.
- Conexão de tempo real perdida com o modal aberto: ao reconectar, o modal recarrega a situação das questões; conclusões ocorridas no intervalo não se perdem.
- Revisão concluída com o modal fechado ou aberto em outro edital: nada é exibido; ao abrir o modal daquele edital, a situação já aparece atualizada.
- Duas pessoas com o modal do mesmo edital aberto: as duas recebem as atualizações; decisões concorrentes seguem a regra de item desatualizado/já decidido.
- Revisão que falhou: a pessoa pode pedir uma nova revisão daquela questão (ela não conta como "em andamento").
- Confirmação de um item com lista de mudanças incompleta, com mudança desconhecida ou repetida, ou com observação em mudança aceita: é recusada sem aplicar nada.
- "Recusar com observação" sem texto ou com mais de 500 caracteres: é recusado com mensagem explicando o motivo.
- Item cujas mudanças foram todas recusadas: a questão não muda e o item fica recusado.
- Observação em texto de apoio: vale para todas as questões que usam aquele texto.
- IA sugere uma mudança parecida com uma já recusada com observação, mas em outro lugar do texto ou com outro conteúdo: ela aparece normalmente (só a repetição exata, no mesmo contexto, é escondida).
- Observação gravada por engano: nesta entrega não pode ser editada nem apagada; fica visível no histórico.

## Requirements *(mandatory)*

### Functional Requirements

**Pedido de revisão**

- **FR-001**: O sistema MUST permitir que pessoas administradoras peçam a revisão por IA de todas as questões de um edital.
- **FR-001a**: Antes de disparar a revisão de um edital, o Backoffice MUST pedir confirmação mostrando quantas questões serão enviadas e quantas serão puladas por já estarem em andamento; sem confirmação, nada é criado.
- **FR-002**: O sistema MUST permitir que pessoas administradoras peçam a revisão por IA de uma questão específica.
- **FR-003**: Cada pedido MUST criar uma revisão por questão, com situação inicial "pendente", e responder sem esperar a IA terminar.
- **FR-004**: O sistema MUST recusar o pedido avulso quando a questão já tiver revisão do mesmo tipo pendente ou aguardando decisão; no pedido por edital, essas questões MUST ser puladas e contadas como "já em andamento". Questões cujas revisões anteriores estão "decididas" ou em "falha" MUST ser enviadas novamente (cada pedido por edital consome tokens de todas as questões não puladas).
- **FR-005**: Quando o envio de um pedido para processamento falhar, a revisão MUST ficar como falha com o motivo "não foi possível enviar o pedido", e a resposta do disparo MUST informar quantas foram enviadas, puladas e falharam.

**Processamento pela IA**

- **FR-006**: A IA MUST apenas sugerir; nenhuma questão ou texto de apoio MUST ser alterado sem o aceite explícito de uma pessoa.
- **FR-007**: Cada consulta à IA MUST ter um identificador único, o mesmo da revisão, usado em todo o fluxo; um pedido reentregue com o mesmo identificador MUST NOT gerar nova cobrança.
- **FR-007a**: A entrada enviada à IA MUST conter só o texto da questão; cada imagem (do enunciado, de um texto de apoio ou de uma alternativa) MUST ser representada por um marcador ("[imagem]") na sua posição, sem enviar o conteúdo da imagem.
- **FR-008**: O sistema MUST guardar o registro completo de cada consulta — prompt e versão usados, modelo, entrada, resposta bruta, resposta interpretada, tokens e datas — para leitura posterior.
- **FR-009**: Falhas definitivas (erro do provedor, resposta inválida, prompt inexistente) MUST marcar só aquela consulta e sua revisão como falha, com o motivo, sem interromper as demais.
- **FR-010**: Chamadas ao provedor MUST ter limite de tempo e retentativa para falhas transitórias, e o número de consultas simultâneas MUST ser configurável (padrão 20).
- **FR-011**: Ao concluir uma consulta, a revisão MUST passar a "aguardando decisão" quando houver mudanças sugeridas, a "decidida" quando não houver nenhuma, ou a "falha" quando a consulta falhar. Avisos repetidos MUST NOT alterar uma revisão já atualizada.
- **FR-011a**: Uma revisão "pendente" sem conclusão após um prazo configurável (padrão 30 minutos desde o pedido) MUST passar a "falha" com o motivo "tempo esgotado", deixando de contar como "em andamento". Um aviso de conclusão que chegue depois disso MUST NOT reabrir a revisão.
- **FR-012**: O processamento de IA MUST ser genérico: não conhece questões nem editais; recebe um tipo de consulta, uma entrada e uma referência livre (para a revisão, o edital de origem), que guarda para filtrar o gasto.

**Lista de mudanças e decisão**

- **FR-013**: Ao abrir uma revisão, o sistema MUST montar a lista de itens comparando a questão enviada com a questão corrigida pela IA, campo a campo: enunciado, cada texto de apoio, cada alternativa, área principal e subáreas (um item só). A lista MUST vir da comparação, não do que a IA diz ter alterado.
- **FR-013a**: Cada item de texto (enunciado, texto de apoio, alternativa) MUST ser dividido em **mudanças**, palavra por palavra: trechos diferentes vizinhos formam uma mudança e trechos iguais as separam. Cada mudança MUST ter um identificador estável, calculado só a partir do registro da consulta (mesmo registro ⇒ mesmas mudanças). Área principal e subáreas MUST ter uma mudança só (o valor inteiro).
- **FR-014**: Cada item MUST mostrar o valor antes e depois, com cada mudança destacada (removido e incluído), sem depender só da cor; a revisão MUST mostrar os defeitos apontados (tipo, descrição, severidade) e o resumo como justificativa. O destaque MUST vir das mudanças calculadas pelo sistema (FR-013a): o que se vê é o que se decide.
- **FR-014a**: Mudanças com caracteres parecidos (aspas curvas e retas, hífen/meia-risca/travessão, espaço comum/espaço que não quebra linha/espaço duplo, espaço no fim e quebras de linha, acentos com representação Unicode diferente) MUST mostrar uma etiqueta com o caractere de cada lado e o nome dele; mudanças só de espaço MUST deixar o espaço visível. O item cujo antes e depois ficam iguais depois de igualar esses caracteres MUST ter a etiqueta "Só pontuação/tipografia". Essas mudanças continuam sendo decididas como as demais.
- **FR-015**: A revisão é só de forma (erros de OCR, digitação, pontuação e classificação): ela MUST NOT avaliar se uma alternativa está certa nem mudar o sentido da questão. Alterações no gabarito, nas letras ou na ordem das alternativas, na estrutura ou em imagens MUST ser descartadas na comparação, sem virar item nem aviso; o texto de cada alternativa continua podendo ser corrigido.
- **FR-016**: A pessoa MUST decidir cada mudança individualmente — aceitar, recusar ou recusar com observação — e confirmar o item com todas as suas mudanças decididas, numa única operação. Não há ação em lote ("aceitar/recusar todos"), nem na revisão nem no item.
- **FR-016a**: Ao confirmar um item, o sistema MUST aplicar só as mudanças aceitas sobre o valor original (com as imagens de volta) numa única gravação; se nenhuma for aceita, a questão MUST NOT mudar. O item fica aceito (todas aceitas), recusado (todas recusadas) ou parcialmente aceito.
- **FR-017**: Antes de aplicar um item aceito, o sistema MUST conferir se o valor atual do campo ainda é igual ao original da revisão; se não for, o item MUST ser marcado como desatualizado e MUST NOT ser aplicado; recusá-lo continua permitido.
- **FR-018**: Itens aceitos MUST ser aplicados pelas mesmas regras de uma edição normal da questão; a correção de um texto de apoio MUST ser aplicada no texto compartilhado. Área principal e subáreas MUST continuar sendo itens separados; a área ou subárea aceita que ainda não estiver no cadastro de áreas MUST ser cadastrada com o tipo certo; quando o aceite de um deles resultar em classificação inválida (nome vazio ou longo demais para o cadastro), o aceite MUST ser recusado com mensagem em português explicando o motivo, nada é aplicado e o item MUST continuar pendente de decisão.
- **FR-019**: Itens de texto de apoio MUST indicar quantas questões usam aquele texto.
- **FR-020**: Cada decisão MUST registrar o campo, o resultado do item (aceito, recusado ou parcialmente aceito), quem decidiu e quando, e a decisão de cada mudança (aceita ou recusada, com o trecho removido e incluído); o antes e o depois completos MUST continuar vindo do registro da consulta.
- **FR-021**: A revisão MUST passar a "decidida" quando todos os seus itens estiverem decididos.

**Observações de revisão**

- **FR-034**: "Recusar com observação" MUST exigir um texto de 1 a 500 caracteres e MUST guardar a observação com o campo, o trecho removido e incluído, alguns tokens de contexto antes e depois, a revisão de origem, quem e quando. A observação pertence à questão; num texto de apoio, ao próprio texto de apoio (vale para todas as questões que o usam).
- **FR-035**: Ao pedir uma revisão, o sistema MUST enviar à IA, junto com a questão, as observações da questão e dos seus textos de apoio; elas MUST ficar no registro da consulta.
- **FR-036**: Uma mudança cujo campo, trecho removido, trecho incluído e contexto batem exatamente com uma observação enviada naquela consulta MUST ficar escondida: não é exibida, não é aplicada e não gera decisão. O item MUST informar quantas sugestões repetidas foram escondidas e as observações correspondentes; um item sem mudanças visíveis MUST NOT aparecer.
- **FR-037**: As observações MUST aparecer no histórico de revisões da questão (FR-023). Nesta entrega elas não podem ser editadas nem apagadas.

**Tela de revisão (Backoffice)**

- **FR-028**: A aba Questões de "Gerenciar exames" MUST ter, na toolbar, um botão "Revisar com IA" que abre o modal de revisão do edital aberto.
- **FR-029**: O modal MUST listar todas as questões do edital, cada uma com a situação da sua revisão mais recente ("sem revisão", pendente, falha, aguardando decisão, decidida), e oferecer "Revisar tudo" (pedido por edital, FR-001/FR-001a) e a revisão da questão selecionada (FR-002).
- **FR-030**: Ao selecionar uma questão no modal, o sistema MUST carregar a revisão mais recente dela, com a lista de mudanças e os controles de aceite/recusa (FR-013 a FR-021); se a questão não tiver revisão, MUST mostrar só a opção de revisá-la.
- **FR-031**: Quando a questão tiver revisões, o modal MUST oferecer o histórico (FR-023) e permitir abrir qualquer revisão anterior para consulta.
- **FR-032**: Cada revisão que termina (aguardando decisão, decidida ou falha) MUST ser refletida no modal aberto em tempo real — situação da questão na lista, contadores do andamento e, se a questão estiver aberta, a própria revisão — sem recarregar a página, permitindo decidir uma questão enquanto as demais ainda estão na IA.
- **FR-033**: A atualização em tempo real MUST ser só uma conveniência: se a conexão cair, o modal MUST se reconectar e recarregar a situação atual das questões, e reabrir o modal MUST sempre mostrar o estado correto. Só pessoas autenticadas com perfil de administração MUST receber essas atualizações.

**Consulta e acompanhamento**

- **FR-022**: O sistema MUST mostrar o andamento das revisões de um edital por situação (pendente, falha, aguardando decisão, decidida).
- **FR-023**: O sistema MUST mostrar o histórico de revisões de uma questão.
- **FR-024**: O sistema MUST mostrar o gasto de IA em um período: total de consultas, tokens de entrada e de saída, agrupado por dia (fuso `America/Sao_Paulo`) e por modelo, com filtros por tipo de consulta, modelo e referência (edital).
- **FR-024a**: O Backoffice MUST ter no menu lateral um item "IA" com a página "Uso de IA" (FR-024); o item MUST aparecer só para perfis de administração e ficar pronto para receber outras páginas de IA (ex.: prompts, em issue futura).
- **FR-025**: O gasto MUST ser medido só em tokens; nenhum valor em dinheiro é calculado.

**Acesso e textos**

- **FR-026**: Todas as funções desta feature MUST exigir autenticação e perfil de administração.
- **FR-027**: Todos os textos e mensagens de erro exibidos no Backoffice MUST ser em português, traduzidos a partir do código do erro.

### Key Entities *(include if feature involves data)*

- **Revisão de questão (marca)**: o pedido de revisão de uma questão. Identificador (o mesmo da consulta de IA), questão, edital, tipo, situação (pendente, falha, aguardando decisão, decidida), motivo da falha, quem pediu e datas de pedido, conclusão e decisão. Pertence ao módulo de questões.
- **Decisão de item**: uma linha por campo decidido de uma revisão — campo (enunciado, alternativa, texto de apoio X, área principal, subáreas), aceito, recusado ou parcialmente aceito, quem e quando. Não copia o antes e o depois completos.
- **Mudança**: uma correção dentro de um item, calculada a partir do registro da consulta (não persistida): identificador estável, trecho removido, trecho incluído, posição, contexto e etiquetas.
- **Decisão de mudança**: a decisão (aceita ou recusada) de cada mudança de um item decidido, com o trecho removido e incluído.
- **Observação de revisão**: o motivo de uma recusa, preso à questão (ou ao texto de apoio): campo, trecho removido e incluído, contexto, texto da observação, revisão de origem, quem e quando. Enviada à IA nas revisões seguintes e usada para esconder a repetição exata.
- **Consulta de IA**: uma chamada ao provedor. Identificador, tipo, referência livre, prompt e sua versão, modelo, tokens de entrada e de saída, situação (processando, concluída, falha), erro, tentativas, quem pediu, datas e duração. Pertence ao módulo de IA.
- **Registro da consulta**: o documento completo de cada consulta (prompt, entrada, resposta bruta e interpretada, tokens, datas), fonte do antes e depois na tela de revisão.
- **Sugestão de revisão**: a questão corrigida pela IA, se há defeitos, o resumo e a lista de defeitos (tipo, descrição, severidade). Cada conteúdo da entrada (enunciado, texto de apoio, alternativa) leva identificador e tipo (texto ou imagem; imagens vão só como marcador, sem o conteúdo), para permitir a comparação campo a campo.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Pedir a revisão de um edital de até 200 questões leva menos de 5 segundos de espera na tela, independentemente do tempo da IA.
- **SC-002**: 100% das alterações em questões vindas da IA passam por um aceite humano registrado (quem e quando).
- **SC-003**: 0 itens desatualizados são aplicados.
- **SC-004**: Pedidos reentregues não geram cobrança adicional: o número de consultas cobradas é igual ao número de revisões pedidas e enviadas.
- **SC-005**: A falha de uma questão não impede a conclusão das demais: em um edital com falhas parciais, todas as outras revisões chegam a "aguardando decisão" ou "decidida".
- **SC-006**: A pessoa administradora consegue responder "quantos tokens gastamos com o edital X no mês Y?" em menos de 1 minuto pela tela de uso.
- **SC-007**: Revisar e decidir uma questão com até 5 itens alterados leva menos de 2 minutos para a pessoa administradora.
- **SC-008**: Com o modal aberto, a conclusão de uma revisão aparece na tela em até 5 segundos, sem recarregar; a pessoa consegue decidir a primeira questão concluída antes de o lote inteiro terminar.
- **SC-009**: 0 mudanças aplicadas sem decisão explícita da pessoa; uma sugestão recusada com observação e repetida exatamente pela IA é exibida 0 vezes nas revisões seguintes.

## Assumptions

- As decisões de arquitetura da issue #15 (comunicação só por fila nos dois sentidos, processamento de IA hospedado na própria API, contrato neutro compartilhado, registro completo no armazenamento de objetos, entidades no banco relacional de cada módulo, nomes de tabelas, rotas e configuração) são restrições fixas e serão detalhadas no `plan.md`; esta spec descreve o comportamento.
- Só existe hoje o tipo de consulta "revisão de questão"; a geração de questões por IA virá depois como novo tipo.
- O prompt `review-question` continua cadastrado diretamente no banco e a lista de mudanças continua vindo da comparação, não da resposta declarada da IA. O texto do prompt MUST ser atualizado na implantação para explicar as observações enviadas (FR-035); é um passo manual, pelo cadastro de prompts existente.
- A versão do prompt é identificada por um hash do seu texto.
- Uma revisão que falhou não bloqueia um novo pedido para a mesma questão; o novo pedido usa outro identificador.
- Itens de uma revisão podem ser decididos em vários momentos; a revisão fica "aguardando decisão" até o último.
- Um item desatualizado não pode ser aceito, mas pode ser recusado; assim a revisão sempre consegue chegar a "decidida".
- Os perfis de administração e a autenticação do Backoffice já existentes são reutilizados.
- A tecnologia de tempo real foi decidida no `plan.md`: Server-Sent Events (SSE), no lugar da proposta inicial de WebSocket, confirmada pelo usuário em 2026-12-19. Ela não exige biblioteca nova nem emenda da constituição; o proxy `/api` do `server.ts` passa a repassar respostas em streaming, e um notificador em memória leva o aviso do worker aos modais conectados (ver `research.md`, R1 e R2).

### Fora de escopo

- Aplicar correções sem o aceite do usuário.
- Valor em dinheiro do gasto (tabela de preços).
- Geração de questões por IA.
- Telas ou endpoints de cadastro e edição de prompts (issue #42, como página do menu "IA").
- Avaliar se o gabarito ou uma alternativa está correto, ou revisar o conteúdo/sentido da questão.
- Filtrar questões pelo resultado da revisão (ex.: "só as com defeito").
- Editar ou apagar observações de revisão.
- Editar livremente o texto sugerido antes de aceitar.
- Processamento de IA em processo separado.

### Dependências

- Infraestrutura de fila, armazenamento de objetos e provedor de IA já configurados no projeto (#4 para o padrão de worker e fila, #9 para resiliência).
- Caminho de edição de questões e textos de apoio já existente no módulo de questões.
