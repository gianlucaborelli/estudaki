# Quickstart: validar os prompts complementares (#49)

Contratos: [http-api.md](./contracts/http-api.md), [backoffice-ui.md](./contracts/backoffice-ui.md). Modelo: [data-model.md](./data-model.md).

## Pré-requisitos

- Ambiente da #15 em bancos **efêmeros** (Mongo, Postgres, RabbitMQ), com o provedor de IA simulado e guardando o texto recebido. Nunca nos bancos do projeto.
- Migrations aplicadas no Postgres efêmero pelos scripts de `Backend/docs/`, com o `AiDbContext.sql` da #49 rodado **duas vezes** (idempotente).
- Dados: `review-question` cadastrado; edital A (`BarExam`), edital B (`PublicServiceExam`), uma questão em cada e uma questão em dois cadernos de A.

## Portões automáticos

```bash
dotnet build Backend/src/EstudaKi.slnx
dotnet test Backend/src/EstudaKi.slnx
cd Backoffice && npm run lint && npm test -- --watch=false && npm run build
```

## Cenários

1. **Sem complemento (SC-003)**: revisar uma questão; o texto recebido pela IA é idêntico ao do prompt padrão, e o registro tem `Instructions` nulo.
2. **Criar e usar (US1-1..3)**: criar "Áreas da OAB" em Exame da Ordem. Revisar uma questão de A: a IA recebe padrão, regra de precedência e complemento, nessa ordem. Revisar uma de B: só o padrão.
3. **Edital inteiro (US1-4)**: "Revisar tudo" em A; todas as consultas têm o complemento em `Ai.ConsultationComplements`.
4. **Questão em dois cadernos (FR-012)**: em A, "Revisar esta questão" nela: o complemento da OAB é enviado uma única vez e `Reference` aponta para A. Trocar a categoria de A direto no banco efêmero por um valor desconhecido: a revisão acontece só com o padrão.
5. **Padrão inativo (US1-6)**: a revisão falha com `prompt_not_found`; "Ver texto final" avisa que as revisões falham. Reativar.
6. **Ordem (US2-2, 3)**: segundo complemento em Exame da Ordem; inverter a ordem; conferir a nova ordem no texto recebido e que nenhuma versão foi criada.
7. **Conflito de ordem**: duas abas; mudar a ordem nas duas → a segunda recebe a mensagem e a lista atual.
8. **Desativar e editar inativo (US2-4, 5)**: desativar um; só o outro é enviado. Editar o inativo: nova versão, continua inativo. Ativar: volta na mesma posição.
9. **Título repetido**: mesmo título com outra caixa, na mesma categoria → recusado; em outra categoria → aceito.
10. **Ver texto final (US2-9)**: igual, byte a byte, ao texto recebido pela IA na revisão seguinte.
11. **Apagar (US2-7, 8)**: complemento nunca usado → apagado. Usado, inclusive por consulta em andamento → `409 ai_prompt_complement.already_used`.
12. **Revisão (US3-1..3)**: a revisão mostra padrão e complementos com versão; renomear e editar o complemento não muda o que ela mostra. Uma revisão gravada sem os campos novos mostra "Só o prompt padrão foi usado."
13. **Contagem (US3-4)**: a contagem por versão do padrão e dos complementos bate com um `GROUP BY` feito direto no Postgres.
14. **Retomada**: reentregar um pedido ainda em `Processing` depois de mudar o complemento: ficam só as linhas do texto novo.
15. **Acesso (FR-022)**: sem login, todos os endpoints de `/api/ai/prompt-complements` → `401`.
16. **Volta da versão (R16)**: com a imagem da `main` sobre os mesmos bancos, a revisão por IA funciona e os complementos aparecem como "Não usado pelo sistema".

## Depois da entrega

SC-005: a pessoa administradora cadastra o texto da OAB, revisa 50 questões e confere quantas sugestões de área estão na lista.
