# Autenticação e limites de uso

Comportamentos de segurança da API (issue #19).

## Login

`POST /api/identity/login` responde em Problem Details (RFC 9457), com `code` e `traceId`:

| Situação | Status | `code` |
| --- | --- | --- |
| Login aceito | 200 | (corpo com os dados do usuário) |
| E-mail ou senha ausentes/inválidos no formato | 400 | `validation.failed` (com `errors` por campo) |
| E-mail desconhecido ou senha errada | 401 | `auth.invalid_credentials` |
| Conta sem e-mail confirmado | 403 | `auth.email_not_confirmed` |
| Conta bloqueada | 423 | `auth.locked_out` |
| Limite de requisições excedido | 429 | `rate_limit.exceeded` |

E-mail desconhecido e senha errada respondem igual, para não revelar quais contas existem.

## Bloqueio de conta (lockout)

- **3 senhas erradas** bloqueiam a conta por **30 minutos** (`IdentityExtensions`).
- Durante o bloqueio, até a senha correta responde 423.
- Para desbloquear manualmente, zere `LockoutEnd` e `AccessFailedCount` do usuário na tabela
  `AspNetUsers` (PostgreSQL).

## Logout

`POST /api/identity/logout` remove o cookie de autenticação e responde 204. Não exige
autenticação: chamar sem sessão também responde 204.

## Cadastro de usuários

Desabilitado: o endpoint `POST /api/identity/register` foi removido. As contas são apenas de
administradores, criadas fora do fluxo público. O comando `RegisterUserCommand` continua no
módulo Identity para quando o cadastro for liberado (falta o fluxo de confirmação de e-mail).

## Limites por cliente (rate limiting)

Janela fixa de 1 minuto por IP do visitante (`Estudaki.Api/Security/RateLimiting.cs`):

| Política | Endpoints | Limite |
| --- | --- | --- |
| `login` | `POST /api/identity/login` | 5 por minuto |
| `public-write` | `POST /api/contacts`, `POST /api/questions/{id}/issues` | 3 por minuto |

Excedido o limite, a API responde 429 com o cabeçalho `Retry-After`.

### Como o IP do visitante chega à API

A API só recebe chamadas dos servidores do Frontend e do Backoffice, pela interface de
loopback do container. Sem repassar o IP, todos os visitantes dividiriam o mesmo limite.

1. O Traefik adiciona o IP do visitante ao final de `X-Forwarded-For`.
2. **Backoffice:** o proxy `/api` (`server.ts`) repassa os cabeçalhos da requisição, inclusive
   `X-Forwarded-For`.
3. **Frontend:** o `adapter-node` lê o IP do visitante do `X-Forwarded-For`
   (`ADDRESS_HEADER=x-forwarded-for`, `XFF_DEPTH=1` no `entrypoint.sh`), e as ações de contato e
   sinalização o enviam à API (`clientAddressHeaders`).
4. **API:** `UseClientIpForwarding` aceita o cabeçalho apenas de remetentes em loopback e usa só
   o último endereço da lista, então o visitante não consegue falsificar o próprio IP.

Ao adicionar uma nova chamada de escrita pública no Frontend, repasse
`clientAddressHeaders(getClientAddress)`; senão, todas as chamadas dela dividirão o mesmo limite.
