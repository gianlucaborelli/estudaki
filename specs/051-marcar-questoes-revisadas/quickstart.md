# Quickstart: validar a marcação de revisadas (#51)

Contratos: [api.md](./contracts/api.md), [backoffice-ui.md](./contracts/backoffice-ui.md).
Regras: [data-model.md](./data-model.md).

## 1. Testes automáticos

```bash
dotnet build Backend/src/EstudaKi.slnx
dotnet test Backend/src/EstudaKi.slnx
cd Backoffice && npm run lint && npm test -- --watch=false && npm run build
```

Feche a API antes: ela bloqueia as DLLs do build.

Casos que precisam existir:

- **Marcação**: as seis combinações da tabela do data-model; documento sem o campo é lido como não revisada;
  `question.isReviewed` no corpo não muda nada.
- **Anulação**: editar e criar gravam marcada e desmarcada; ausente mantém; não altera a marcação de revisada.
- **Outros fluxos**: incluir em outra prova e unificar mantêm a marcação da questão.
- **API**: cada erro da tabela do contrato, sem gravação; o JSON público não contém `isReviewed`.
- **Tabela**: contagem de corretas (0, 1 e mais de uma); ícone e texto das quatro situações; "Republicar"
  muda a linha, inclusive logo depois de editar.
- **Modal**: intenção enviada em cada ação do contrato; botões desativados ao salvar; erro mantém o modal e o
  texto; aviso só em questão revisada.

## 2. Conferência na tela

Pré-requisitos: base de teste e um edital com uma questão em duas provas.

1. Abrir a prova A: a questão aparece com "Não revisada" em vermelho.
2. Editar e usar "Salvar como Revisado": o ícone fica verde sem recarregar a página.
3. Abrir a prova B: a mesma questão aparece como revisada.
4. Editar de novo: o modal mostra o aviso. Alterar algo e usar "Salvar": continua revisada.
5. "Remover marcação" e "Cancelar": continua revisada. Repetir com "Salvar": volta a não revisada nas duas.
6. Criar uma questão com cada botão de salvar e comparar as linhas.
7. Conferir "C. Alt" em uma questão sem gabarito (0) e em uma com gabarito (1).
8. Com a API parada, salvar: o modal continua aberto e mostra a mensagem em português.
9. Marcar "Questão anulada", salvar e reabrir pela prova B: a caixa está marcada. Desmarcar, salvar e reabrir:
   está desmarcada.
10. Conferir a tabela em tela larga e estreita, sem texto cortado.
