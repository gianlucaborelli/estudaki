# Data Model: Contrato de erros localizados

Nada é persistido. Não há migration nem mudança no MongoDB.

## ErrorDefinition (`Estudaki.Commons.Core/Errors`)

| Campo | Tipo | Regra |
|---|---|---|
| `Code` | string | `^[a-z_]+\.[a-z_]+$`, único entre os catálogos, estável |
| `Kind` | `ErrorKind` | define o status HTTP no Crosscutting |
| `Title` | string | inglês, estável por `code` |

## ErrorKind → status

| Kind | Status | Kind | Status |
|---|---|---|---|
| `Invalid` | 400 | `Locked` | 423 |
| `Unauthorized` | 401 | `RateLimited` | 429 |
| `Forbidden` | 403 | `Internal` | 500 |
| `NotFound` | 404 | `DependencyFailed` | 502 |
| `Conflict` | 409 | `Unavailable` | 503 |
| `Unprocessable` | 422 | | |

Erros do próprio HTTP (405, 413, 415) são definidos no Crosscutting com `Kind` = `Invalid`, e o escritor mantém o status original em vez do da tabela. Assim, `ErrorKind` não ganha conceitos de HTTP.

## ErrorCatalog

Definições de um módulo + `ResourceManager` dos seus textos. Registrado na DI pelo módulo.

- O registro central recusa `code` repetido ao iniciar.
- `code` desconhecido é erro de programação: lança exceção e vira `server.error`.
- Texto ausente falha no teste de cobertura; em execução, usa o texto de `server.error` e registra o erro.

## CommandResult (alterado)

| Campo | Mudança |
|---|---|
| `Error` | novo, `ErrorDefinition?`, fora do JSON |
| `Success` | sem mudança de regra |
| `ValidationResult` | continua com as falhas; a de negócio leva `ErrorCode` |

`Error` preenchido → erro de negócio. Sem `Error` e com falhas → `validation.failed`. Com os dois, vale `Error`.

## ApiErrorResult (Crosscutting)

`Definition`, `FieldErrors?` e `Extensions?` (ex.: `questionIds`). Só transporta dados.

## Regras de conteúdo (FR-030)

| Campo | Regra |
|---|---|
| `QuestionDto.QuestionNumber` | maior que zero |
| `QuestionDto.Statement` | com conteúdo |
| `Choice.Explanation` | com conteúdo, em cada alternativa enviada |
| `QuestionSupportDto.Content` | com conteúdo |

"Com conteúdo": depois de retirar a marcação HTML, resta texto, imagem ou fórmula. Lista de alternativas nula ou vazia continua aceita.

## Clientes

**Backoffice** — `ApiProblem { status, code, detail, traceId, errors }`. Válido quando o corpo é um objeto com `code` e `detail` em texto não vazio; senão vale a mensagem genérica.

**Frontend** — `ApiRequestError { status, code?, detail?, fieldErrors }`. Mesma regra de validade. O `traceId` não entra no objeto.
