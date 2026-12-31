# Research: Gestão de prompts de IA no Backoffice (#42)

Base: o que a #15 entregou no módulo AI (`AIPrompt` no MongoDB, coleção `ai_prompts`;
`AiConsultation` no Postgres, schema `Ai`, com `PromptName` e `PromptHash`).

## R1. Onde guardar as versões

- **Decision**: no próprio documento `AIPrompt` do MongoDB, como listas embutidas
  `Versions` (texto imutável por hash) e `Changes` (trocas da versão em uso). `Content`
  continua sendo o texto da versão em uso, para que `GetPromptOrDefaultAsync` e o
  `RunAiConsultationCommandHandler` não mudem.
- **Rationale**: um documento por prompt dá escrita atômica (versão nova + troca + texto
  em uso numa só `ReplaceOne`), sem transação entre coleções nem migration. Volume
  pequeno: poucos prompts, dezenas de versões de até 50.000 caracteres, longe do limite
  de 16 MB do documento.
- **Alternatives considered**: coleção `ai_prompt_versions` separada (exige transação ou
  aceitar falha parcial entre versão e ponteiro); tabelas no Postgres `Ai` (migration,
  migração dos dados do Mongo e dois lugares para o mesmo prompt).

## R2. Hash da versão (FR-008)

- **Decision**: SHA-256 do texto em UTF-8, hexadecimal minúsculo, num único ponto do
  domínio (`PromptHash.Compute`, em `Ai.Domain`). O `RunAiConsultationCommandHandler`
  deixa de ter o `Sha256` privado e passa a usar esse método. Identificador curto exibido:
  12 primeiros caracteres.
- **Rationale**: o mesmo cálculo para versão e consulta garante a ligação (SC-002); um só
  ponto evita divergência futura.
- **Alternatives considered**: manter dois cálculos iguais (risco de divergir sem teste
  pegar); hash com normalização de espaços (quebraria a ligação com as consultas da #15).

## R3. Quebras de linha

- **Decision**: o servidor normaliza `\r\n` e `\r` para `\n` ao salvar uma versão nova. A
  versão de início do histórico guarda o texto exatamente como está no banco (o hash
  precisa bater com o das consultas já feitas). Texto recebido com o mesmo hash do em uso não é
  normalizado: assim, reativar um prompt legado com `\r\n` não cria versão.
- **Rationale**: o `<textarea>` do navegador já envia `\n`; normalizar no servidor torna o
  hash estável independentemente do cliente. Um prompt legado com `\r\n` gera uma versão
  nova na primeira edição, mesmo sem mudança visível; é um evento único e aceitável.
- **Alternatives considered**: não normalizar (hash dependeria do cliente); normalizar o
  texto legado (mudaria o hash e desligaria as consultas antigas).

## R4. Início do histórico (Assumption "Início do histórico")

- **Decision**: preguiçoso. Um `AIPrompt` sem `Versions` é tratado pelo domínio como tendo
  uma versão inicial derivada de `Content` (autoria desconhecida, data = `UpdatedAt ??
  CreatedAt`, motivo `HistoryStart`). A leitura já a mostra; a primeira escrita a grava.
- **Rationale**: sem job de carga, sem script manual, sem passo de deploy. O resultado
  visível é o mesmo de uma carga no deploy.
- **Alternatives considered**: `IHostedService` de carga na subida (código que roda uma
  vez e fica para sempre); script Mongo manual (passo de deploy esquecível).

## R5. Edição concorrente (FR-012)

- **Decision**: campo `Revision` (inteiro) no `AIPrompt`, incrementado a cada escrita. O
  Backoffice envia `expectedRevision` (0 para prompt não cadastrado); o handler compara e
  o repositório grava com `ReplaceOne` filtrado por `Id` + `Revision` antigo. Nada casou →
  `409 ai_prompt.conflict`.
- **Documento legado**: ele não tem o campo `Revision`, e no Mongo `{ Revision: 0 }` não casa com
  campo ausente. Com `expectedRevision = 0`, o filtro MUST aceitar `Revision` igual a 0 **ou**
  ausente; sem isso, a primeira edição do `review-question` daria sempre conflito. O fake em
  memória não reproduz esse caso: testar o filtro renderizado pelo driver, como em
  `QuestionRepositoryUpdateTests`.
- **Rationale**: cobre também troca só de descrição e volta de versão, que não mudam o
  hash em uso; o filtro na escrita fecha a janela entre ler e gravar.
- **Alternatives considered**: comparar só o hash em uso (perde edições de descrição e
  não protege a janela de corrida); ETag/If-Match HTTP (mesmo efeito, mais cerimônia nos
  controllers e no service Angular).
- **Limite conhecido**: dois cadastros simultâneos de um prompt "não cadastrado" podem,
  em tese, inserir dois documentos (não há índice único em `name` no projeto). Risco
  aceito (equipe pequena, operação rara); o repositório lê sempre o primeiro por nome.

## R6. Catálogo de prompts conhecidos (FR-003)

- **Decision**: o catálogo é o conjunto de `AiConsultationPrompts.PromptName(type)` para
  cada valor de `AiConsultationType` (hoje só `QuestionReview → review-question`), exposto
  por `AiConsultationPrompts.KnownPrompts`. A situação vem do cruzamento com o banco:
  conhecido + ativo = `InUse`; conhecido sem documento = `NotRegistered`; conhecido
  inativo = `Inactive`; documento cujo nome não está no catálogo = `NotUsed` (só leitura).
- **Rationale**: "usado pelo código" = usado por algum tipo de consulta. As constantes
  `generate-questions`, `correct-answer` e `summarize-content` de `AIPromptNames` não são
  usadas por nenhum fluxo; ficam fora do catálogo e só aparecem como `NotUsed` se houver
  documento no banco.
- **Alternatives considered**: listar todas as constantes de `AIPromptNames` (mostraria
  como "não cadastrado" prompts que nada usa, com aviso falso de falha).
- **"Para que serve"**: a API devolve o `consultationType` de cada prompt conhecido; o
  Backoffice traduz para o português (ex.: `QuestionReview` → "Revisão de questões por
  IA"). A `description` editável é conteúdo de domínio, em português.

## R7. Contagem de consultas por versão (FR-016, US3-5)

- **Decision**: novo método `CountByPromptHashAsync(promptName)` em
  `IAiConsultationRepository`: `GROUP BY PromptHash` em `Ai.Consultations` filtrando por
  `PromptName` e `PromptHash IS NOT NULL`, todos os status. Hashes contados que não estão
  em `Versions` voltam no histórico como `preHistory` ("versão anterior ao histórico").
- **Rationale**: as duas fontes estão no mesmo módulo (princípio I respeitado). Volume de
  consultas é baixo; sem índice novo, sem migration.
- **Alternatives considered**: índice `(PromptName, PromptHash)` (migration manual para
  ganho que hoje não existe; fica para quando o volume pedir); contador no documento do
  prompt (escrita a mais em cada consulta, acoplando o fluxo da #15).

## R8. Autoria

- **Decision**: gravar `User.Identity.Name` (nome de usuário do Identity, hoje o e-mail),
  com queda para `NameIdentifier`. O controller resolve e passa ao command, como em
  `QuestionReviewsController.CurrentUser()`.
- **Rationale**: o histórico precisa mostrar quem mudou de forma legível; o id do usuário
  não diz nada a quem lê. Não vai para logs (princípio VII).
- **Alternatives considered**: guardar só o id e resolver o nome pelo módulo Identity
  (viola o princípio I ou exige contrato novo em Commons, sem necessidade).

## R9. Formatação Markdown no Backoffice (FR-005, FR-006, FR-013)

- **Decision**: parser próprio e pequeno de um subconjunto de Markdown (títulos `#`,
  listas `-`/`*`/`1.`, `**negrito**`, `*itálico*`, `` `código` `` e blocos cercados por
  ```` ``` ````), que devolve uma árvore de blocos/trechos renderizada por template Angular
  (`@for`/`@switch`), sem `innerHTML`. O mesmo parser detecta bloco de código sem
  fechamento e devolve um aviso não bloqueante.
- **Rationale**: o Backoffice não tem biblioteca de Markdown; renderizar por template
  elimina XSS sem sanitizador. O subconjunto cobre o que a spec pede ("títulos, listas,
  ênfases e blocos de código"). Testável com Vitest.
- **Alternatives considered**: `marked` + `DOMPurify` (duas dependências novas, exigem
  aprovação pelo princípio VIII e sanitização); `ngx-markdown` (puxa `marked`, `prismjs`
  etc.). Fica registrado como caminho se o subconjunto não bastar.

## R10. Diferenças entre textos (FR-007, FR-017)

- **Decision**: diff por linha próprio (LCS com corte de prefixo e sufixo comuns), que
  devolve linhas `equal | added | removed`, exibido com cores e marcadores `+`/`-`.
- **Rationale**: prompts têm centenas de linhas; LCS por linha é trivial nesse tamanho
  (≤ ~1.000 × 1.000 após o corte). Sem dependência nova.
- **Alternatives considered**: `diff` (jsdiff) — dependência nova sem ganho real aqui.

## R11. Código existente de CRUD de prompts

- **Decision**: remover `Create/Update/DeleteAIPromptCommand`, seus handlers,
  `GetAllAIPromptsQuery` e `AIPromptDto`, e os testes deles em
  `Estudaki.Modules.Questions.Tests/StateChangingHandlersTests.cs`. Nenhum controller os
  usa. Substituídos pelos commands e queries desta feature.
- **Rationale**: o `Update` sobrescreve o texto sem versão e o `Delete` apaga prompt; ambos
  contradizem FR-010 e o escopo ("não apaga prompts"). Deixá-los é convite a regressão.
- **Alternatives considered**: manter sem uso (código morto que viola a regra de negócio).

## R12. Saída da tela com alterações não salvas

- **Decision**: guard funcional `CanDeactivateFn` na rota de edição + `beforeunload` no
  componente enquanto houver alteração.
- **Rationale**: padrão do Angular Router, sem dependência.

## R13. Compatibilidade com prompts complementares (#49)

- **Decision**: nada de complementares nesta feature, mas o hash é sempre por prompt (texto
  de um único `AIPrompt`). `Consultations.PromptName`/`PromptHash` ficam reservados ao
  prompt padrão do tipo de consulta.
- **Rationale**: a #49 enviará o padrão seguido de vários complementares. Com hash por
  prompt, cada um mantém histórico e contagem próprios, e a #49 só acrescenta o registro
  dos complementares usados, sem refazer o histórico criado aqui.
- **Alternatives considered**: hash do texto combinado (nenhuma versão do histórico
  corresponderia à consulta); já criar aqui a lista de prompts por consulta (migration e
  código sem uso até a #49).

## R14. Enums em JSON e no Mongo (revisão de 2026-12-31)

- **Decision**: os DTOs expõem `status`, `outcome`, `reason` e `consultationType` como `string`,
  com `ToString()` no handler, como a revisão de questões já faz. No Mongo, `AIPromptChange.Reason`
  é gravado como texto. O mapeamento fica em `AiMongoMappings` (`AI.Infrastructure`), como o
  `MongoDbMappings` do módulo Questions: o `Domain` não pode depender do MongoDB (princípio II).
- **Rationale**: a API não tem conversor global de enum e devolveria números, contra
  `contracts/http-api.md`. No banco, texto não muda de significado se o enum for reordenado.
- **Alternatives considered**: `JsonStringEnumConverter` global (mudaria outros endpoints).

## R15. Erros de validação por campo (revisão de 2026-12-31)

- **Decision**: os validators usam `OverridePropertyName` com o nome do campo no JSON (`content`,
  `description`, `expectedRevision`, `hash`). Os campos do corpo são anuláveis no request do
  controller, para que a falta deles chegue ao validator.
- **Rationale**: `ApiProblem.Validation` usa o nome da propriedade em C# (`Content`), e o contrato
  promete `errors.content`. Um campo obrigatório não anulável ausente seria recusado antes, pelo
  `[ApiController]`, sem o `code` exigido pela constituição.
- **Alternatives considered**: mudar `ApiProblem` para camelCase (afetaria contratos existentes).

## R16. Voltar a imagem da aplicação (revisão de 2026-12-31)

- **Decision**: `AIPrompt` passa a ignorar campos desconhecidos do documento
  (`SetIgnoreExtraElements(true)` em `AiMongoMappings`). O README da feature explica como voltar à versão anterior da
  aplicação depois da primeira edição: remover do documento `CurrentHash`, `Revision`, `Versions`
  e `Changes`, guardando uma cópia antes.
- **Rationale**: a versão atual em produção não ignora campos novos (`FormatException` ao ler).
  Voltar a imagem depois de salvar um prompt pararia as revisões por IA. A mudança protege as
  próximas versões, mas não a que já está no ar.
- **Alternatives considered**: versões em outra coleção (evita o problema, mas perde a escrita
  atômica da R1).

## R17. Edição direta no banco depois do início do histórico (revisão de 2026-12-31)

- **Decision**: não suportada. O README avisa que os prompts passam a ser alterados só pela tela.
- **Rationale**: mudar só `Content` no banco deixa `CurrentHash` desatualizado, e as consultas
  seguintes ficam com um hash fora do histórico, mostradas como "versão anterior ao histórico".
  Tratar esse caso acrescentaria uma regra para um caminho que esta feature substitui.

## R18. Reativar um prompt inativo (FR-015, revisão de 2026-12-31)

- **Decision**: o botão "Reativar" usa o `PUT` já previsto, com o texto, a descrição e a `revision`
  carregados; a resposta é `Reactivated`. Não há troca de versão a registrar.
- **Rationale**: reaproveita validação, conflito e autorização, sem endpoint nem command novos.
- **Alternatives considered**: `POST .../reactivate` (mais uma operação para o mesmo efeito).
