# 003 — Contrato de erros

**Issue**: #3 · **Branch**: `feat/3-contrato-de-erros` · Especificação em
[`specs/003-contrato-de-erros`](../../../specs/003-contrato-de-erros/spec.md).

## Resumo

Toda falha da API sai no mesmo formato (Problem Details, RFC 9457), com um `code` estável e o texto para
o usuário já no idioma dele. O Backoffice e o site mostram esse texto; nenhum deles traduz erros.

```json
{
  "type": "about:blank",
  "title": "Invalid request.",
  "status": 400,
  "detail": "Confira os campos informados.",
  "instance": "/api/contacts",
  "code": "validation.failed",
  "traceId": "2b4f553773c3941d814dce9093feb748",
  "errors": { "message": ["A mensagem deve ter pelo menos 10 caracteres."] }
}
```

- `code` é contrato: os clientes decidem por ele, nunca pelo texto nem só pelo status.
- `title` é técnico e fica em inglês. `detail` e `errors` são para o usuário.
- `errors` só existe em `validation.failed`, com o caminho do campo no JSON (`question.choices[0].explanation`).
- `traceId` é o "código para o suporte" do Backoffice. Nos erros 5xx, ele está na mensagem do log da API.

A lista completa de códigos está em
[`contracts/http-errors.md`](../../../specs/003-contrato-de-erros/contracts/http-errors.md).

## Criar um erro

1. Declarar em `<Módulo>.Application/Errors/<Módulo>Errors.cs`:
   `new("exam.not_found", ErrorKind.NotFound, "Exam not found.")`. O `ErrorKind` define o status.
2. Pôr o texto em `Errors.resx`, na mesma pasta, com o `code` como chave.
3. No handler, `AddError(ExamErrors.NotFound)`; no controller, `return this.Failure(result)` ou
   `return this.Error(...)`.

Mensagem de validação: chave `Validation.<Nome>` no `Errors.resx`, campo em `<Módulo>Messages.cs` e
`.WithLocalizedMessage(...)` logo depois de **cada** regra (os limites entram como `{0}`).

Os testes de `Estudaki.Infrastructure.Crosscutting.Tests` falham quando falta um texto, uma regra não tem
mensagem, um código se repete ou um controller monta o erro à mão.

## Incluir um idioma

Criar `Errors.<cultura>.resx` ao lado de cada `Errors.resx` e acrescentar a cultura em
`ApiErrorLanguages.Supported`. O idioma vem do `Accept-Language`; sem um suportado, vale `pt-BR`. Os
servidores do site e do Backoffice pedem sempre `pt-BR`.

## O que mudou para quem chama a API

| Situação | Antes | Depois |
|---|---|---|
| Texto de apoio que não pôde ser gravado | 200 | 400 ou 404 |
| Questão ou texto de apoio sem o conteúdo essencial | 200 | 400 |
| Imagem ou prova em edital inexistente | 400 | 404 |
| Falha do armazenamento | 400 | 502 `storage.upload_failed` |
| Sinalização de questão inexistente | 400 | 404 |
| Sinalização sem descrição | 400 | aceita |
| JSON inválido | 500 | 400 `request.invalid` |
| Rota protegida sem sessão | 302 ou 401 | 401 `auth.required` |

"Conteúdo essencial": número maior que zero, enunciado, cada alternativa e o texto de apoio preenchidos.
Só imagem ou só fórmula também vale.

## Publicação

Nenhuma configuração, migration ou passo manual. Publicar a API, o site e o Backoffice juntos: as versões
antigas dos clientes mostram a mensagem genérica para os códigos novos.
