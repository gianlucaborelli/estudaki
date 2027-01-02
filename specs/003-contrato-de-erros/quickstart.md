# Quickstart: validar o contrato de erros

Formato e códigos: [contracts/http-errors.md](./contracts/http-errors.md). Telas: [contracts/clients-ui.md](./contracts/clients-ui.md).

## Testes automatizados

```bash
dotnet build Backend/src/EstudaKi.slnx && dotnet test Backend/src/EstudaKi.slnx
(cd Frontend && npm run check && npm run lint && npm test && npm run build)
(cd Backoffice && npm run lint && npm test -- --watch=false && npm run build)
```

## API

Subir com `dotnet run --launch-profile https` em `Backend/src/Web/Estudaki.Api` e chamar `http://localhost:5047`.

| # | Chamada | Esperado |
|---|---|---|
| 1 | `curl -i $API/api/nada` | 404 `route.not_found` |
| 2 | `curl -i -H 'Accept: text/html' $API/api/exams` | 401 `auth.required`, sem `Location` |
| 3 | `POST /api/contacts` com `{"name":"Ana","email":"ana@example.com","message":"oi"}` | 400 `validation.failed`, `errors.message` |
| 4 | `POST /api/contacts` com `{ruim` | 400 `request.invalid` |
| 5 | repetir a 3 mais de três vezes em um minuto | 429 `rate_limit.exceeded`, `Retry-After` |
| 6 | `curl -i -H 'Accept-Language: fr' $API/api/questions/000000000000000000000000` | 404 `question.not_found`, `Content-Language: pt-BR` |

Todas: `application/problem+json`, `detail` em português, `traceId` com 32 caracteres.

## Backoffice

Subir com `npm start` em `Backoffice/` e entrar com um usuário de desenvolvimento.

1. **Falso sucesso**: abrir a edição de um texto de apoio, apagá-lo no banco de desenvolvimento e salvar → snackbar com o motivo, diálogo aberto, texto preservado.
2. **Campo**: salvar uma questão com o enunciado vazio → snackbar e enunciado destacado; preencher e salvar → grava. Repetir com uma alternativa só com imagem → aceita. Enviar um arquivo que não é PDF renomeado para `.pdf` → snackbar e campo destacado.
3. **500**: parar o MongoDB e salvar uma questão → snackbar com o código; copiar e achar o erro no log da API.
4. **Rede**: parar a API e salvar → mensagem genérica, sem detalhe técnico.
5. **Sessão**: apagar o cookie de autenticação e salvar → login com aviso; depois de entrar, volta à mesma página.

## Frontend

Subir com `API_URL=http://localhost:5047 npm run dev`.

1. Contato com a mensagem "oi" → motivo junto do campo, valores mantidos.
2. Sinalização sem descrição → enviada.
3. Quatro envios seguidos → mensagem de limite da API.
4. API parada → mensagem genérica do site.
5. Em todos, a resposta da action (aba Rede) não contém `traceId`.
