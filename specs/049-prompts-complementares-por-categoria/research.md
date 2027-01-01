# Research: Prompts complementares por categoria de prova (#49)

Base: código da `main` em 2027-01-01, com a #42 mesclada.

## R1. Onde guardar os complementos

- **Decision**: na mesma coleção `ai_prompts`, como `AIPrompt` com um campo opcional `Complement` (tipo de consulta, categoria, título). O `Name`, que é a chave já usada pelas consultas e pelas rotas, é gerado: `{nome do padrão}-{guid sem hífens}` (48 caracteres para `review-question`; o limite é 80).
- **Rationale**: versões, trocas, `Revision`, volta de versão, histórico, comparação e contagem por hash valem para os dois sem duplicar código. O título pode mudar porque não é chave.
- **Alternatives considered**: coleção e entidade próprias (duplica todo o versionamento da #42); complementos embutidos no documento do padrão (todo complemento disputaria a mesma `Revision`, e a #42 apagaria o campo ao salvar).

## R2. Situação do complemento × do padrão

- **Decision**: em `AIPrompt`, só a escrita de um prompt **padrão** reativa. Com `Complement` preenchido, `SaveComplement` e `Revert` mantêm `IsActive`; `SetActive` é a única forma de mudá-lo, incrementa `Revision` e não cria versão nem troca.
- **Rationale**: FR-008. Hoje `Touch` sempre ativa, o que continua certo para o padrão.

## R3. Ordem dos complementos

- **Decision**: um documento por tipo de consulta e categoria na coleção `ai_prompt_complement_orders`, com `_id` = `QuestionReview:BarExam`, `Names` (ordem) e `Revision`. A ordem efetiva é: os que estão em `Names`, na ordem; depois os demais, por `CreatedAt` e `Name`. Nomes que não existem mais são ignorados.
- **Rationale**: reordenar é uma única escrita atômica, com recusa por conflito (`Revision`). Criar e apagar complemento não precisam mexer na ordem: o novo já aparece no fim. Na primeira gravação, duas pessoas disputam o mesmo `_id`, e a segunda recebe chave duplicada, tratada como conflito.
- **Alternatives considered**: campo `Position` em cada complemento (reordenar vira várias escritas, com falha parcial e sem detecção de conflito entre pessoas); transação do MongoDB (exige replica set, não garantido pelo projeto); ordem no documento do padrão (gera conflito falso na edição do texto).

## R4. Como a categoria chega ao módulo de IA

- **Decision**: `AiConsultationRequested` ganha `Category` (`string?`), e `RunAiConsultationCommand` também, sem validação. O módulo Questions envia `PublicNotice.ExamCategory`. Para o módulo de IA, é um texto que só seleciona complementos.
- **Rationale**: mantém o módulo de IA sem conhecer questões (princípio I, FR-012 da #15). Mensagem antiga na fila chega sem o campo e usa só o padrão. O mesmo vale para uma categoria não reconhecida: recusá-la no consumidor deixaria a revisão pendente até expirar.
- **Alternatives considered**: ler a categoria do JSON de entrada (acopla o módulo ao formato da questão e a enviaria à IA); consultar o edital pelo `Reference` (um módulo lendo dados do outro).

## R5. Lista de categorias válidas

- **Decision**: `AiConsultationPrompts.Categories(type)`, em `Commons.Core`, devolve as cinco categorias da revisão de questões. Um teste em `Estudaki.Modules.Questions.Tests` garante que são iguais às de `ExamCategories`.
- **Rationale**: o cadastro precisa validar a categoria (FR-003) e o módulo de IA não pode referenciar `Questions.Domain`. O teste impede que as listas se separem.
- **Alternatives considered**: mover `ExamCategories` para `Commons.Core` (muda muitos arquivos sem ganho para a feature); aceitar qualquer texto (um erro de digitação criaria um complemento nunca usado).

## R6. Montagem do texto enviado

- **Decision**: `AIPromptAssembler` (Application do módulo de IA) lê o padrão ativo, os complementos ativos da categoria e a ordem, e monta o texto. É usado pela consulta **e** pelo "Ver texto final". Sem complemento ativo, devolve o texto do padrão sem nenhuma alteração. Com complementos:

  ```text
  {texto do padrão}

  # ORIENTAÇÕES COMPLEMENTARES

  {regra de precedência do tipo de consulta}

  ## Complemento 1

  {texto}

  ## Complemento 2

  {texto}
  ```

- **Rationale**: uma única montagem garante que a prévia é o que a IA recebe (FR-021a) e que nada muda nas categorias sem complemento (SC-003). O título não é enviado: é só um rótulo, e renomear não pode mudar as respostas sem criar versão.
- **Alternatives considered**: uma mensagem de sistema por prompt (o peso relativo varia entre provedores e o registro teria várias partes); montar no módulo Questions (ele não conhece prompts).

## R7. Regra de precedência

- **Decision**: texto fixo em português, por tipo de consulta, em `AiConsultationPrompts.ComplementRule(type)`. Para a revisão de questões: os complementos abaixo prevalecem sobre qualquer instrução anterior **na escolha de `MainArea` e `SubAreas`**, inclusive a quantidade mínima de subáreas e a regra de não remover nem renomear as existentes; continuam valendo o limite de 120 caracteres por nome, as recusas de `ReviewNotes`, todas as regras de estrutura do texto e o formato da resposta.
- **Rationale**: o prompt padrão atual diz "no mínimo três SubAreas" e "não remova nem renomeie SubAreas existentes". Sem citar essas regras, a IA manteria as 426 subáreas atuais da OAB mesmo com a lista do edital no complemento. Os itens que continuam valendo são limites do próprio sistema.
- **Alternatives considered**: deixar a regra para quem escreve o complemento (FR-015 exige que não dependa do texto cadastrado).

## R8. Registro dos complementos usados

- **Decision**: tabela nova `Ai.ConsultationComplements` (consulta, posição, nome, título, hash), filha de `Ai.Consultations`, com índice por nome e hash. `Consultations.PromptHash` continua sendo o do padrão. O uso é gravado **antes** da chamada ao provedor; uma retomada substitui as linhas pelas do novo texto.
- **Rationale**: FR-017, FR-018 e a contagem por versão (FR-020) pedem uma consulta simples. Gravar antes faz a consulta em andamento já contar como uso e impedir a exclusão do complemento (FR-008a). Hoje o hash só é gravado no fim; passa a ser gravado junto, com um `UPDATE` a mais por consulta.
- **Alternatives considered**: coluna JSON em `Consultations` (contagem por versão mais difícil de consultar e indexar); só no bucket (não dá para contar).

## R9. Registro completo no bucket

- **Decision**: `AiConsultationRecord` ganha `Complements` (`PromptName`, `Title`, `PromptHash`) e `Instructions` (texto exato enviado; `null` quando é igual a `PromptText`). `PromptText` e `PromptHash` continuam sendo os do padrão.
- **Rationale**: registros antigos abrem com lista vazia, o que significa "só o padrão" (US3-2). A relação "hash do `PromptText` = `PromptHash`" continua verdadeira.

## R10. Exibição na revisão

- **Decision**: `GET /api/questions/reviews/{id}` ganha `prompts` (padrão e complementos), lido do registro do bucket; `null` enquanto pendente ou em falha. Título e versão são os do momento da consulta.
- **Rationale**: o módulo Questions já lê o registro; não precisa consultar o módulo de IA (princípio I).

## R11. Edital da revisão avulsa

- **Decision**: o pedido `POST /api/questions/{id}/reviews` não muda. O handler continua usando o edital da questão (`question.Exams`), passa a ler esse edital e envia a `ExamCategory` dele. Edital não encontrado → categoria nula, só o padrão.
- **Rationale**: uma questão pertence a um único edital; suas várias entradas em `Exams` são cadernos desse edital, e a unificação de editais (`UnifyPublicNoticeCommandHandler`) move todas para o que fica. Ler o edital usa a mesma fonte nas duas revisões.
- **Alternatives considered**: receber o edital no corpo do pedido (só faria sentido com questões em mais de um edital); usar a cópia da categoria em `Exams` (segunda fonte para o mesmo dado).

## R12. Exclusão

- **Decision**: o handler conta os usos no Postgres e, se for zero, apaga no Mongo com filtro por `Revision`. Um uso em qualquer situação da consulta (em andamento, concluída ou falha) impede.
- **Rationale**: são dois bancos, sem transação. Sobra uma janela de milissegundos entre uma consulta ler o complemento e gravar o uso. Se a exclusão cair nela, a revisão continua mostrando título e versão, e o texto exato continua no registro do bucket; perde-se só o histórico do complemento. Aceito e documentado no README.
- **Alternatives considered**: marcar como apagado e limpar depois (mais estados para um caso raro).

## R13. Rotas

- **Decision**: leitura de um complemento (detalhe, versões, texto de versão) e volta de versão reutilizam `/api/ai/prompts/{name}`. Criar, editar, ativar, apagar, listar, ordenar e prévia ficam em um controller próprio, `/api/ai/prompt-complements`. `PUT /api/ai/prompts/{name}` continua só para os padrões e responde `ai_prompt.read_only` para um complemento.
- **Rationale**: o corpo e as regras de gravação são diferentes (título obrigatório, sem descrição, não ativa); a leitura é a mesma.

## R14. Telas

- **Decision**: os complementos ficam na tela do prompt padrão (`/ai/prompts/:name`), numa seção por categoria. A tela e o editor da #42 são reutilizados para o complemento. A ordem muda com botões "Mover para cima" e "Mover para baixo", que gravam na hora.
- **Rationale**: FR-021 pede os complementos junto do padrão. Botões funcionam com teclado e leitor de tela sem código extra.
- **Alternatives considered**: arrastar e soltar do Angular CDK (precisaria dos botões de qualquer forma, por acessibilidade).

## R15. Título único

- **Decision**: conferido no handler, sem diferenciar maiúsculas e sem espaços nas pontas, entre ativos e inativos do mesmo tipo e categoria. Sem índice único.
- **Rationale**: dois cadastros no mesmo instante poderiam repetir o título, sem efeito no funcionamento (a chave é o `Name`). Mesma escolha da #42 para o primeiro cadastro.

## R16. Publicação e volta da versão

- **Decision**: uma migration aditiva (`AddConsultationComplements`), com script idempotente em `Backend/docs/049-prompts-complementares-por-categoria/AiDbContext.sql`, aplicada **antes** do merge. Voltar a imagem não exige passo algum.
- **Rationale**: o merge publica automaticamente, e sem a tabela toda consulta de IA falharia. A versão anterior convive com a tabela nova, ignora campos extras do Mongo (R16 da #42) e mostra os complementos como "não usado pelo sistema", só para leitura.

## R17. Leitura antiga de prompts

- **Decision**: remover `GetPromptAsync` e `GetPromptOrDefaultAsync` de `IAIService` e de `OpenAIChatService`, com a dependência do repositório de prompts nesse serviço e os testes deles.
- **Rationale**: o `AIPromptAssembler` passa a ser o único caminho; o antigo ignoraria os complementos.

## R18. Bibliotecas

- **Decision**: nenhuma nova.
