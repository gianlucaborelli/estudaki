# Contrato: exibição nos clientes

## Backoffice

| Situação | Onde aparece |
|---|---|
| Ação recusada (4xx, 502, 503) | snackbar com `detail`, 8 s, "Fechar" |
| `validation.failed` | snackbar com `detail` + campo destacado com a sua mensagem; campos fora da tela somam-se ao snackbar |
| 500 | snackbar com `detail`, `traceId`, "Copiar código" e "Fechar", sem tempo limite |
| Falha ao carregar página ou painel | mensagem no lugar do conteúdo; se a tela não tem essa área, snackbar |
| Login recusado | mensagem na tela de login; `validation.failed`, junto do campo |
| `auth.required` | diálogos fecham, aviso da sessão, ida a `/login?returnUrl=…` |
| Sem Problem Details válido | "Não foi possível concluir a operação. Tente de novo." |

Ações mantêm a tela aberta e reabilitam os botões. Um aviso novo substitui o anterior, exceto o de erro 500: ele fica até ser fechado, e o mais recente dos que chegarem aparece em seguida.

| Tela | Campos destacados | O que muda |
|---|---|---|
| Texto de apoio | `questionSupportDto.content` (criação), `questionSupport.content` (edição) | passa a avisar, a bloquear envio repetido e a não fechar na falha |
| Editor de questão | `question.questionNumber`, `question.statement`, `question.choices[i].explanation` | erro sai do rodapé para o snackbar |
| Envio de provas | `examFile`, `answerKeyFile` | texto por status sai |
| Imagens | `file` | texto por status sai |
| Editor de prompts e complementos | `content`, `description`, `title`, `category` | conflito mantém o cartão com "Carregar versão nova" |
| Lista de complementos, detalhe do prompt | — | ação no snackbar; recarrega a lista como hoje |
| Revisão por IA, questões repetidas | — | ação no snackbar; avisos de sucesso ficam onde estão |
| Lista de editais, questões, apoios, imagens | — | falha de carregamento passa a avisar |
| Publicação e reenvio ao IndexNow | — | falha no snackbar; `index_now.queue_unavailable` marca a questão como publicada |
| Login | `email`, `password` | textos por status saem; erro de validação destaca o campo |

## Frontend

| Formulário | Campos | Demais erros |
|---|---|---|
| Contato | `name`, `email`, `message` | alerta geral do formulário |
| Sinalização | `userName`, `userEmail`, `type`, `description` | mensagem geral do modal |

- O status da action acompanha o da API; falha de rede usa 500 e a mensagem genérica atual de cada formulário.
- Os valores preenchidos voltam sempre.
- `traceId` nunca vai para o navegador.
- Várias mensagens do mesmo campo são unidas por espaço.
