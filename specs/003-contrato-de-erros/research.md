# Research: Contrato de erros localizados

Comportamentos do ASP.NET Core marcados com **(testado)** foram conferidos em um projeto descartável com .NET 10 e FluentValidation 12.1.1.

## R1. Onde a resposta é montada

- **Decisão**: um `IProblemDetailsWriter` próprio em `Estudaki.Infrastructure.Crosscutting/Errors`, registrado antes de `AddProblemDetails()` e de `AddControllers()`. Exception handler, status code pages, rate limiter e resultados dos controllers passam por ele.
- **Racional**: é o mecanismo que a constituição pede (`AddProblemDetails` + exception handler) e um ponto único para `code`, `traceId`, `detail` e `Content-Language`. O escritor padrão recusa requisições cujo `Accept` não inclui JSON (`text/html`, `text/event-stream`); o próprio sempre escreve **(testado)**.
- **Alternativas**: manter `ApiProblem` nos controllers (proibido pela constituição); só `CustomizeProblemDetails` (não resolve o `Accept`); middleware que reescreve o corpo (bufferiza respostas e quebra SSE).

## R2. Como um erro é definido

- **Decisão**: `ErrorDefinition(Code, Kind, Title)` e `ErrorKind` em `Estudaki.Commons.Core/Errors`. Cada módulo declara os seus em classes estáticas na `Application` e registra um `ErrorCatalog` (definições + `ResourceManager`). O Crosscutting junta os catálogos, recusa `code` repetido e converte `ErrorKind` em status HTTP.
- **Racional**: o módulo é dono dos seus códigos e textos (princípio I), sem conhecer HTTP (princípio II).
- **Alternativas**: catálogo único no Crosscutting (centraliza textos de todos os módulos e convida a conflito); status HTTP na definição (vaza HTTP para a `Application`).

## R3. Recursos de localização

- **Decisão**: `.resx` por módulo, lidos por `ResourceManager`. O recurso neutro é o `pt-BR` (`[assembly: NeutralResourcesLanguage("pt-BR")]`); um idioma novo é `Errors.<cultura>.resx` mais o registro em `ApiErrorLanguages.Supported`.
- **Racional**: vem no .NET, sem pacote novo; o fallback para `pt-BR` é do próprio `ResourceManager`. Chave = `code` para erros, constante `Validation.*` para mensagens de validação.
- **Alternativas**: `IStringLocalizer` (exigiria injeção em todos os validators); JSON próprio (reimplementa o fallback).

## R4. Mensagens de validação

- **Decisão**: `.WithMessage(_ => Texts.Get(key))`, por uma extensão `WithLocalizedMessage`. O texto é resolvido na validação, pela `CurrentUICulture`. Limites usam os placeholders do FluentValidation (`{MaxLength}`), que continuam funcionando **(testado)**, ou argumentos.
- **Racional**: os validators seguem sem dependências, e os testes continuam a construí-los diretamente.
- **Fora**: validações internas que nenhum usuário vê (`RunAiConsultationCommandValidator`, no worker, e `Commons.Storage`) continuam em inglês, pois só chegam aos logs.

## R5. Falhas dos handlers

- **Decisão**: `CommandHandler.AddError(ErrorDefinition)` substitui as duas sobrecargas com texto. `CommandResult` ganha `Error` (fora do JSON). `AddError` continua a incluir a falha em `ValidationResult`, com `Title` e `ErrorCode`.
- **Racional**: remover as sobrecargas faz o compilador apontar todo texto fixo restante. O formato de sucesso não muda (FR-010).
- Resultados por enum (`QuestionUnificationError`, `DecideQuestionReviewItemError`…) ganham `ToError()` ao lado do enum. Os resultados de prompts continuam devolvendo o `code`, buscado no catálogo.

## R6. Controllers

- **Decisão**: eles escolhem o erro e devolvem `ApiErrorResult` (Crosscutting): `this.Failure(result)`, `this.Error(definition, extensions?)` ou `this.ValidationError(field, key)`. O resultado só guarda os dados; quem monta é o escritor da R1. Os `try/catch` de `ValidationException` saem.
- Um teste varre `Controllers/` e falha se achar `BadRequest(`, `NotFound(`, `Conflict(`, `StatusCode(`, `Problem(` ou `ProblemDetails` montado à mão.

## R7. Exceções

- **Decisão**: `IExceptionHandler` único. `ValidationException` → 400 `validation.failed`; `BadHttpRequestException` → o status dela; o resto → 500 `server.error`.
- **Log explícito**: o .NET 10 não registra exceções que o handler trata **(testado)**. O handler MUST registrar as não previstas com `LogError`, e o escritor registra os demais 5xx com o `code`.
- Requisição cancelada pelo cliente já é tratada pelo middleware (499, sem log de erro). Resposta já iniciada não pode ser reescrita: a exceção segue e é registrada.

## R8. Corpo de requisição inválido

- **Decisão**: `[ApiController]` em `ExamsController`, `ContactsController`, `IdentityController` e `QuestionsController`, que não o têm; `InvalidModelStateResponseFactory` devolvendo `validation.failed` com texto localizado por campo; `SuppressMapClientErrors = true`; `SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true`.
- **Racional**: sem o atributo, JSON inválido chega como `null` e vira 500 **(testado)**. Com ele e sem a última opção, campos preenchidos pela rota (`QuestionId` da sinalização) passam a ser exigidos no corpo **(testado)**.
- As mensagens do framework (em inglês, com posição no JSON) nunca são repassadas: o campo recebe "Valor inválido.", e um corpo ilegível responde `request.invalid`.

## R9. 401 e 403

- **Decisão**: no Crosscutting, `ConfigureApplicationCookie` troca `OnRedirectToLogin` e `OnRedirectToAccessDenied` por 401 e 403 sem `Location`.
- **Racional**: o .NET 10 só evita o redirecionamento em `[ApiController]`, e mesmo assim manda `Location` **(testado)**.
- O 401 sem sessão é `auth.required`; o de login continua `auth.invalid_credentials`. O Backoffice os distingue pelo `code` (FR-029).

## R10. Idioma da requisição

- **Decisão**: `UseRequestLocalization` antes do `UseExceptionHandler`, só com o provedor de `Accept-Language`. `SupportedUICultures` = idiomas registrados; `SupportedCultures` = só a invariante.
- **Racional**: a ordem preserva a cultura no handler de exceção **(testado)**. Mudar `CurrentCulture` para `pt-BR` trocaria o formato de números e datas em todo o backend.
- `Content-Language` é escrito pelo escritor da R1, porque o exception handler limpa os cabeçalhos.

## R11. `traceId`

- **Decisão**: `Activity.Current.TraceId` (32 hexadecimais), com `HttpContext.TraceIdentifier` como reserva.
- **Racional**: os logs e traces do OpenTelemetry são indexados por ele. O valor atual (`0HN…`) não aparece nos logs exportados.

## R12. Nomes dos campos em `errors`

- **Decisão**: o escritor converte cada segmento do caminho para camelCase (`Question.ExamId` → `question.examId`) e remove o prefixo `$.`. Erro sem campo usa `request`, como hoje.
- **Racional**: são os nomes do JSON. Nenhum cliente lê as chaves atuais.

## R13. Backoffice: aviso e campos

- **Decisão**: `ApiErrorService` (core) lê o Problem Details e oferece `code`, `message`, `fieldErrors` e `notify`. `notify` abre o `MatSnackBar` (já no Angular Material): erros comuns por 8 s, com "Fechar"; 500 com componente próprio, `traceId`, "Copiar" (`Clipboard` do CDK) e sem tempo limite.
- `notify(error, knownFields)` mostra o `detail` mais as mensagens dos campos que a tela não tem. A tela guarda `fieldErrors()` em um signal e destaca os campos.
- Com o aviso de 500 aberto, `notify` guarda só o aviso mais recente e o abre no `afterDismissed` (FR-020).
- O destaque usa um `ErrorStateMatcher` simples nos `mat-form-field` e uma mensagem com borda de erro nos editores de conteúdo e na seleção de arquivos.
- `reviewErrorLabel` continua: é estado da revisão, não erro da API.
- **Limite conhecido**: com um diálogo aberto, o foco fica preso nele e o teclado só alcança os botões do snackbar depois de fechá-lo. Por isso o aviso do 500 não some sozinho. Leitores de tela anunciam o texto (`politeness: assertive`).

## R14. Backoffice: sessão expirada

- **Decisão**: um interceptor trata 401 com `code = auth.required`, só no navegador e exceto em `/api/identity/me`: limpa o usuário, fecha os diálogos, mostra o aviso e navega para `/login?returnUrl=<página>`. Uma trava evita repetição; ela é liberada no fim da navegação, mesmo cancelada. `notify` ignora esse `code`, para não haver dois avisos.
- **Racional**: o usuário atual fica em memória; sem limpá-lo, o `guestGuard` devolveria a pessoa à página inicial. O login já aceita `returnUrl`.
- O `unsavedChangesGuard` continua a perguntar no editor de prompts (suposição registrada na spec).

## R15. `Accept-Language`

- **Backoffice**: fixado em `pt-BR` no proxy `/api` do `server.ts`. Cobre navegador, SSR, `ng serve` e `EventSource`, que não aceita cabeçalhos próprios.
- **Frontend**: `apiFetch` em `lib/server/api.ts` acrescenta `API_URL` e o cabeçalho; as seis chamadas à API passam por ele, inclusive o proxy de analytics.

## R16. Frontend: formulários

- **Decisão**: `ApiRequestError` passa a levar `code`, `detail` e `fieldErrors`. `toFormErrors(error, fields, fallback)` põe cada mensagem no campo; campos desconhecidos e demais erros vão para `general`. O `traceId` fica só no log do servidor. `TOO_MANY_REQUESTS_MESSAGE` sai.
- As áreas de erro já existem nos dois formulários; nada muda no layout.

## R17. Descrição da sinalização

- **Achado**: o formulário diz "Descrição (opcional)", mas a API a exige. Hoje a sinalização sem descrição falha com a mensagem genérica; com esta feature, apareceria "informe a descrição" em um campo opcional.
- **Decisão**: a API passa a aceitar a descrição vazia e a limitar o texto a 500 caracteres, como o formulário. Entidade e comando já a tratam como opcional.
- **Efeito**: pequena ampliação do escopo da issue, comentada nela.

## R18. Falha ao gravar arquivos

- **Decisão**: falha do armazenamento no envio de provas ou imagens deixa de ser 400 e passa a 502 `storage.upload_failed`. O dado enviado é válido; a falha é de um serviço externo.

## R19. Testes

- `TestHost` já está em `Estudaki.Modules.Identity.Tests`, que recebe os testes do pipeline completo (401, 403, 404, 429, 500, JSON inválido, idioma). Nenhum pacote novo.
- Cobertura de textos por reflexão: toda definição e toda chave de validação dos catálogos precisa de texto no recurso neutro.
- Varredura do código: nenhum `WithMessage(` na `Application` dos módulos (literal ou interpolado), nem `AddError("`, `new ValidationFailure(` ou `new ValidationException("`, fora a exceção da R4.
- `NotEmpty().MaximumLength(120).WithMessage(…)` só dá mensagem à última regra; a primeira usa o texto padrão do FluentValidation. O teste instancia os validators e falha se alguma regra não tiver mensagem localizada.

## R20. Validação de conteúdo

- **Achado**: os validators de questão e de texto de apoio só checam nulos e ids. O `isValid()` do editor de questão existe, mas nenhum código o chama. Sem regra na API, não haveria campo a destacar.
- **Decisão**: validar o essencial na API (FR-030), com um verificador de "HTML com conteúdo" na `Application` de Questions: texto, imagem ou fórmula contam. Os dois únicos usos dos comandos são os endpoints do `ExamsController`.
- **Objeto nulo**: as regras de campos internos só rodam quando o objeto existe. Hoje, `UpdateQuestionSupport` com `{}` lança exceção e viraria 500.
- **Alternativas**: validar também tipo e áreas (pode travar a edição de questões antigas incompletas); não validar (a história 2 não teria efeito nos dois editores).
