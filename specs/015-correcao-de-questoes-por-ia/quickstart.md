# Quickstart: validar a correção de questões por IA (#15)

Guia de validação ponta a ponta. Contratos em `contracts/`, modelo em `data-model.md`.

## Pré-requisitos

- PostgreSQL, MongoDB e RabbitMQ locais, e o bucket S3 de desenvolvimento configurados (os
  mesmos de hoje).
- Prompt `review-question` ativo na coleção `ai_prompts` do MongoDB.
- user-secrets da API (`Backend/src/Web/Estudaki.Api`), sem segredos no repositório:
  - `AI:ApiKey`, `AI:Model` (já existentes);
  - `Ai:Consultations:MaxConcurrency` (opcional, padrão 20);
  - `Questions:Reviews:PendingTimeoutMinutes` (opcional, padrão 30).
- Migrations aplicadas **manualmente** pela pessoa responsável, a partir dos scripts
  idempotentes em `Backend/docs/015-correcao-de-questoes-por-ia/` (`AiDbContext.sql` e
  depois `QuestionsDbContext.sql`). Agentes só podem aplicá-las em um banco efêmero próprio.

## Portões automáticos

```bash
dotnet build Backend/src/EstudaKi.slnx
dotnet test Backend/src/EstudaKi.slnx
cd Backoffice && npm run lint && npm test -- --watch=false && npm run build
```

Os testes esperados estão listados em `plan.md` (Testing), cobrindo worker, consumidor,
comparação, aplicação, desatualização e `RunAgentWithUsageAsync`.

## Cenários manuais

Suba a API (`dotnet run --project Backend/src/Web/Estudaki.Api`) e o Backoffice
(`npm start` em `Backoffice/`), entre com um perfil `Admin` ou `Backoffice` e abra um edital
em "Provas" → aba Questões.

| # | Passo | Resultado esperado |
|---|---|---|
| 1 | Clique em **Revisar com IA** na toolbar | Modal com todas as questões; "sem revisão" nas que nunca foram revisadas (US1-1) |
| 2 | **Revisar tudo** → Cancelar | Diálogo com "N a enviar, M puladas"; nada é criado (`GET …/reviews` inalterado) |
| 3 | **Revisar tudo** → Confirmar | Resposta imediata; contadores com N aguardando a IA (SC-001: < 5 s) |
| 4 | Aguarde, sem recarregar | Questões mudam de situação uma a uma, em até 5 s após cada conclusão (SC-008) |
| 5 | Abra uma questão "aguardando decisão" enquanto outras ainda processam | Itens com antes/depois, defeitos e resumo; nada de gabarito/letra (FR-015) |
| 6 | Aceite um item de enunciado | A questão passa a ter o novo texto, com as imagens no mesmo lugar |
| 7 | Edite à mão outro campo revisado e volte ao modal | O item aparece como **desatualizado**; aceitar dá a mensagem em português; recusar funciona |
| 8 | Abra um item de texto de apoio compartilhado | Aviso "usado por K questões"; o aceite muda o texto em todas |
| 9 | Aceite área/subáreas inexistentes no cadastro | Aceite aplicado; os nomes que faltavam passam a constar no cadastro de áreas com o tipo certo |
| 10 | Decida o último item | Revisão vira "decidida" e a lista atualiza |
| 11 | Peça a revisão da mesma questão com revisão aguardando decisão | Mensagem "já tem uma revisão em andamento" |
| 12 | Derrube o RabbitMQ e peça a revisão de uma questão | Revisão fica com falha "Não foi possível enviar o pedido" |
| 13 | Com o modal aberto, reinicie a API | O modal reconecta sozinho e recarrega a situação |
| 14 | Reenvie à fila uma mensagem `AiConsultationRequested` já concluída | Nenhuma chamada nova ao provedor; `Attempts` e tokens inalterados (SC-004) |
| 15 | Deixe uma revisão `Pending` sem worker por mais que o prazo (use 1 min no teste) | Vira falha "Tempo esgotado"; um aviso tardio não a reabre |
| 16 | Menu lateral **IA → Uso de IA**, filtre pelo edital e pelo mês | Totais de consultas e tokens, por dia (Brasília) e por modelo (SC-006) |
| 17 | Abra um item de alternativa com dois erros (ex.: "os o países" e "UniãoEuropéia") | Duas mudanças destacadas separadamente, sem botões "aceitar/recusar tudo" (FR-013a, FR-016) |
| 18 | Tente confirmar o item com uma mudança sem decisão | Confirmação bloqueada até decidir todas |
| 19 | Aceite "UniãoEuropéia → União Européia", recuse "o" com a observação "Está assim no caderno oficial." e confirme | Só a aceita é aplicada; item "parcialmente aceito"; observação no histórico da questão (FR-016a, FR-034, FR-037) |
| 20 | Recuse com observação vazia | Mensagem pedindo a observação; nada é gravado |
| 21 | Com o prompt `review-question` já explicando `ReviewNotes`, peça nova revisão da mesma questão | O input no S3 traz a observação; se a IA repetir a mesma remoção, ela não aparece e o item mostra "1 sugestão repetida escondida" (FR-035, FR-036) |
| 22 | Abra um item que só troca `”` por `"` | Etiqueta "aspas curvas → aspas retas" na mudança e "Só pontuação/tipografia" no item (FR-014a) |

## Verificações no armazenamento

- S3: `…/ai/question-review/{reviewId}/default.json` com prompt, hash, entrada (com `[imagem]`,
  sem URL de imagem), resposta bruta e interpretada, e tokens.
- Postgres: `Ai.Consultations` com uma linha por revisão enviada; `Questions.QuestionAiConsultations`
  e `Questions.QuestionAiConsultationDecisions` com quem decidiu e quando (SC-002);
  `Questions.QuestionAiConsultationChangeDecisions` com a decisão de cada mudança e
  `Questions.QuestionReviewNotes` com as observações (alvo = texto de apoio quando o campo é `support:{id}`).
