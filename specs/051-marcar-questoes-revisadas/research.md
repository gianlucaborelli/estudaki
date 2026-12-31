# Research: Marcar questões como revisadas (#51)

## R1. Onde guardar a marcação

- **Decision**: `bool IsReviewed` em `Question`, com `false` como padrão.
- **Rationale**: a questão é um documento único, com a lista de provas dentro. Um campo nela vale para todas
  as provas (FR-001). Documentos antigos, sem o campo, são lidos como `false` (FR-002), sem script.
- **Alternatives considered**: guardar por prova (`QuestionExam`), que contraria a spec; status com vários
  valores ou data e autor, não pedidos.

## R2. Como pedir a mudança da marcação

- **Decision**: a intenção vai no command, fora do DTO: `bool? Reviewed` em `UpdateQuestionCommand`
  (`true` marca, `false` desmarca, `null` mantém) e em `CreateQuestionCommand` (`null` equivale a não
  revisada). `question.isReviewed` enviado no corpo é ignorado.
- **Rationale**: o modal devolve a questão inteira como estava ao abrir. Se a marcação fosse lida dali,
  "Salvar" apagaria a que outra pessoa fez nesse meio-tempo. Com `null`, o handler mantém o valor recém-lido
  do banco. Conteúdo e marcação saem na mesma gravação do documento (FR-008).
- **Alternatives considered**: endpoint próprio para a marcação, que exigiria duas gravações e permitiria
  salvar só uma; ler do DTO, pelo motivo acima.
- **Limite aceito**: os commands que regravam a questão inteira (editar edital, prova etc.) leem e gravam em
  sequência, sem controle de versão. Uma marcação feita exatamente nesse intervalo se perde, como já ocorre
  com qualquer outro campo. Resolver isso é outra mudança.

## R3. Não expor no site público

- **Decision**: `QuestionDto.IsReviewed` é `bool?`, omitido do JSON quando `null`, e preenchido só por
  `GetQuestionsByExamIdQueryHandler` (listagem do Backoffice). O `QuestionMapper` compartilhado não o
  preenche.
- **Rationale**: `QuestionsController`, público, devolve o mesmo `QuestionDto`. Preencher no mapper levaria o
  campo ao site.
- **Alternatives considered**: DTO separado para o Backoffice, desproporcional para um campo.

## R4. Falhas ao salvar

- **Decision**: `POST` e `PATCH` de questão devolvem Problem Details quando o command falha: `404` com
  `question.not_found`, `exam.not_found` ou `public_notice.not_found`, e `400` com `validation.failed` nos
  demais casos. O sucesso continua `200` com `CommandResult`. `CommandHandler` ganha uma sobrecarga
  `AddError(message, code)`, que usa o `ErrorCode` do FluentValidation.
- **Rationale**: hoje os dois respondem `200` com `success: false`, e o modal fecha como se tivesse salvo.
  Isso quebraria FR-008 e FR-013. A constituição exige Problem Details em endpoints alterados.
- **Alternatives considered**: o Backoffice conferir `success` no `200`, que mantém o contrato fora do padrão.

## R5. Colunas da tabela

- **Decision**: "C. Alt" passa a contar `choices` com `isCorrect`. Duas colunas novas, "Publ." e "Rev.", com
  nome completo em `aria-label` e dica no cabeçalho. Ícones da fonte já usada (Material Icons):

  | Situação | Ícone | Cor | Texto |
  |---|---|---|---|
  | Publicada | `public` | verde `#2e7d32` | "Publicada" |
  | Não publicada | `public_off` | vermelho `#c62828` | "Não publicada" |
  | Revisada | `check_circle` | verde `#2e7d32` | "Revisada" |
  | Não revisada | `cancel` | vermelho `#c62828` | "Não revisada" |

- **Rationale**: formas diferentes atendem quem não distingue verde de vermelho (FR-005). Os dois dados já
  chegam ou passam a chegar na listagem, sem nova chamada.
- **Layout**: a lista tem no mínimo 18rem e recebe cinco colunas; as células ficam com menos espaço lateral e
  a largura mínima continua em 18rem: as cinco colunas cabem, e aumentá-la sobrepõe o cabeçalho da questão
  em telas de 1100px.
- As colunas novas não são ordenáveis, conforme a spec.

## R6. Atualizar a tabela sem recarregar a página

- **Decision**: `selectedQuestion` e `isLoading` viram signals. Depois de recarregar a lista, a seleção é
  trocada pela questão de mesmo id vinda do servidor. Ao confirmar "Republicar", a questão é atualizada por id
  na lista e na seleção, sem alterar o objeto no lugar. Depois de criar, nenhuma questão fica selecionada.
  Publicar o edital passa a avisar a lista, que recarrega. Se "Republicar" responder `503`, a questão já foi
  publicada e só o aviso falhou: a linha também muda.
- **Rationale**: a aplicação é zoneless, então mudar um campo do objeto pode não atualizar a tela. Depois de
  editar, a seleção é uma cópia vinda do modal, e "Republicar" mudaria a cópia e não a linha. A questão
  recém-criada volta do modal sem id: se ficasse selecionada, "Editar" abriria o modal de criação e salvar
  criaria outra igual.

## R7. Modal de questão

- **Decision**: ordem no código e na tela: "Cancelar", "Salvar como Revisado", "Salvar". Os dois botões de
  salvar usam o mesmo caminho e só mudam a intenção (R2). `isSaving`, `error` e `removeReviewed` são signals.
  Remover a marcação é um estado local até salvar, com opção de desfazer.
- **Rationale**: garante as mesmas validações (FR-012) e que "Cancelar" descarte tudo (FR-010). Os campos do
  formulário continuam com `ngModel`: não mudam nesta feature.
- **Validações**: hoje o modal não valida nada antes de enviar (`isValid()` existe e não é usado). Ativá-la
  mudaria o "Salvar" atual e poderia bloquear questões sem enunciado; fica fora.

## R8. Outros fluxos que gravam a questão

- Incluir em outra prova, publicar, editar edital ou prova, aplicar correção da IA e unificar mantêm o campo:
  ou alteram campos específicos, ou regravam a questão recém-lida. Não precisam de mudança; a inclusão em
  outra prova e a unificação ganham teste (FR-003).

## R9. Gravar "Questão anulada"

- **Decision**: os handlers de criar e editar gravam `QuestionDto.IsNullified`. `null` ou ausente mantém o
  valor na edição e equivale a `false` na criação. Diferente da revisão, o valor vem do DTO.
- **Rationale**: o campo já existe na entidade e no DTO, e o modal já o envia; só falta gravar. É um campo do
  formulário, como o enunciado, e vale o que a pessoa vê ao salvar. O defeito é corrigido com o teste que o
  reproduz escrito antes.
- **Impacto**: o site recebe `isNullified`, mas não o usa em nenhuma tela; nenhuma página muda. As anulações
  marcadas antes da correção não foram gravadas e não há como recuperá-las.
- **Alternatives considered**: intenção separada, como em R2: não foi pedida proteção contra edição
  simultânea para os campos do formulário.
