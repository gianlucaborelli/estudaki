# Desenho: decisão por mudança e recusa com observação (#15)

**Data**: 2026-12-19 · **Issue**: #15 · **Absorve**: #44 (destaque de diferenças sutis)

## Intenção

Hoje cada item da revisão é um campo inteiro (enunciado, alternativa, texto de apoio, área,
subáreas), aceito ou recusado de uma vez. Dois problemas apareceram no uso:

1. **Um campo com várias correções exige tudo ou nada.** Exemplo, alternativa E:
   - "com os o países" → "com os países" (o erro **está no caderno oficial**: deve ficar);
   - "UniãoEuropéia" → "União Européia" (erro de digitação nosso: deve ser corrigido).
2. **O conteúdo precisa ser fiel ao caderno, mesmo quando o caderno tem erro.** A pessoa recusa a
   correção, mas a IA vai sugerir a mesma coisa em toda revisão futura, e ninguém lembra por que
   foi recusada.
3. **Mudanças sutis não são percebidas** (ex.: `”` → `"`), o que a #44 já descrevia.

## Objetivos

- Cada correção dentro de um campo é uma **mudança** decidida separadamente: aceitar, recusar ou
  **recusar com observação**.
- A observação fica guardada e:
  - vai para a IA nas próximas revisões, para ela não sugerir de novo;
  - **esconde automaticamente** a sugestão quando ela se repete exatamente;
  - aparece no histórico de revisões da questão.
- Cada mudança aparece destacada (removido/incluído), com etiqueta para caracteres parecidos e
  para "Só pontuação/tipografia".

## Fora de escopo

- Editar ou apagar uma observação já gravada (fica para depois; hoje só se consulta no histórico).
- Edição livre do texto antes de aceitar.
- Aceitar em lote mudanças de tipografia de várias questões.
- Tela de edição de prompts (#42).

## Anti-objetivos (seria fracasso mesmo funcionando)

- O que é destacado na tela ser diferente do que é aplicado na questão.
- Uma observação esconder uma correção **diferente** da que foi recusada.
- Aplicar na questão algo que a pessoa não aceitou explicitamente.

## Abordagens consideradas

1. **Decidir as mudanças de um campo e confirmar o campo de uma vez** (escolhida). O backend
   divide o campo em mudanças com id estável; a pessoa marca cada uma e confirma o campo numa
   chamada só; a API monta o texto com as aceitas e grava uma vez, com a mesma checagem condicional
   de hoje. Mantém uma gravação por campo, a regra de desatualizado e a ordem em falha parcial (R4).
2. **Uma chamada por mudança, aplicada na hora.** Cada aceite reescreve a questão; as mudanças
   restantes precisariam ser recalculadas sobre o texto novo e o "desatualizado" fica bem mais
   complexo. Sem ganho para quem usa.
3. **Editar o texto antes de aceitar.** Não identifica a mudança: não há onde prender a observação
   nem como esconder a repetição. Contraria o motivo do pedido.

Escolha da pessoa: abordagem 1, dentro da #15 (não como feature separada). Esconder repetição:
"avisar a IA **e** esconder a repetição exata". Sem "Aceitar tudo"/"Recusar tudo".

## Desenho

### Mudanças (domínio, nunca persistidas)

- Calculadas a partir do registro da consulta (`Input` × `Output`), como os itens já são (FR-013):
  mesmo registro ⇒ mesmas mudanças, sempre.
- Só para itens de texto (enunciado, alternativa, texto de apoio). Área principal e subáreas
  continuam com **uma mudança só** (o valor inteiro), mas também aceitam recusa com observação.
- Divisão por palavra: o texto normalizado (com `[imagem]`) vira tokens (palavras, espaços e
  pontuação); trechos diferentes vizinhos formam uma mudança; trecho igual separa mudanças.
  No exemplo, "os o países" e "UniãoEuropéia" viram duas mudanças.
- Cada mudança tem `Id` estável (determinístico, único no campo), `Removed`, `Inserted`, a posição
  no texto de antes e um pouco de contexto para exibição.
- Etiquetas calculadas por mudança: caracteres parecidos (`” → "`, `– → -`, `&nbsp;`, espaço duplo,
  quebra de linha, Unicode NFC) e "Só pontuação/tipografia" quando removido e incluído ficam iguais
  depois de normalizar.
- Uma mudança que mexa em `[imagem]` nunca existe: o comparador já descarta itens assim.

### Decisão

- **Uma chamada por campo**: `field` + lista `changes: [{ changeId, decision, note? }]`, cobrindo
  **todas** as mudanças visíveis do campo. `decision` ∈ `accepted | rejected`; `note` (1–500
  caracteres, obrigatória para "recusar com observação") só em `rejected`.
- **Não há "Aceitar tudo" nem "Recusar tudo"**: cada mudança é decidida explicitamente, para nada
  ser aplicado sem ser visto. Área principal e subáreas (uma mudança só) seguem o mesmo corpo.
- Aplicação: texto de antes + só as mudanças aceitas, imagens de volta, gravação condicional como
  hoje (FR-007b, FR-017). Nenhuma aceita ⇒ não grava nada na questão.
- Estado do campo: `Accepted` (todas aceitas), `Rejected` (todas recusadas) ou
  `PartiallyAccepted` (mistura). Progresso e "revisão decidida" continuam contando campos.
- Decisões por mudança ficam registradas (quem, quando, aceita/recusada, removido/incluído), além
  da linha do campo.
- Validação: lista incompleta, id desconhecido, id repetido ou observação em mudança aceita ⇒ 400.
  As demais regras (desatualizado, já decidido, classificação inválida) ficam iguais.

### Observações

- Gravadas no Postgres do módulo Questions quando uma mudança é recusada com observação: alvo,
  campo, `Removed`, `Inserted` (normalizados), texto, consulta de origem, quem e quando.
- **Alvo**: a questão; para texto de apoio, **o próprio texto de apoio** (é compartilhado, então a
  observação vale para todas as questões que o usam).
- **Nova revisão**: o `ReviewQuestionInput` ganha `ReviewNotes: [{ field, removed, inserted, context, note }]`,
  com as observações dos alvos da questão. Vai para a IA e fica no registro da consulta.
- A observação guarda também o **contexto** da mudança: 6 tokens antes e depois (≈ 3 palavras de
  cada lado, contando os espaços, no texto de antes). Sem isso, "remove 'o'" esconderia qualquer remoção de "o" no campo.
- **Esconder repetição**: na revisão, a mudança cujo campo, `Removed`, `Inserted` **e contexto**
  batem exatamente com uma observação **do input daquela consulta** fica escondida. Escondida não
  é aplicada nem gera decisão: para a questão, equivale a recusada. Usar o input (e não o banco)
  mantém o resultado determinístico e evita esconder algo na mesma revisão em que a observação
  nasceu. Campo com todas as mudanças escondidas não vira item.
- Transparência: o item mostra "N sugestões repetidas escondidas" com as observações.
- **Prompt**: o texto do `review-question` (no banco) precisa explicar o `ReviewNotes`. Passo manual
  de implantação, pelo CRUD de prompts existente; documentado no README da feature.
- **Histórico**: as observações aparecem no histórico de revisões da questão.

### Tela (Backoffice, diálogo de revisão)

```text
Alternativa E
  ... com os ~~o~~ países da União Européia ...
  (1) remove "o"                         ( ) Aceitar (•) Recusar c/ observação
      Observação: [Está assim no caderno oficial.          ]
  (2) "UniãoEuropéia" → "União Européia" (•) Aceitar ( ) Recusar
                                                  [Confirmar alternativa E]
```

Destaque que não depende só da cor (riscado/sublinhado); espaços visíveis quando a mudança é só de
espaço. O destaque vem das mudanças devolvidas pela API: a tela não calcula diff.

## Impacto na #15

- `spec.md`: revisar FR-013 (itens e mudanças) e FR-018 (estado parcial); novos FRs para mudanças,
  observações, repetição escondida e destaque. Cenários novos no `quickstart.md`.
- `data-model.md`: decisões por mudança e observações; `ReviewQuestionInput.ReviewNotes`.
- `contracts/http-api.md`: corpo da decisão com `changes`; detalhe da revisão com as mudanças,
  etiquetas e escondidas.
- `tasks.md`: novas tarefas (a #15 ainda não foi para a `main`, então o contrato pode mudar sem
  compatibilidade com dados de produção).
- #44: absorvida pela #15.

## Decisões tomadas por Claude (a confirmar na leitura)

- Observação não pode ser editada nem apagada nesta entrega (só consultada no histórico).
- Observação em texto de apoio vale para todas as questões que usam esse texto.
- Repetição escondida só se bater campo + removido + incluído + contexto; escondida = recusada,
  sem registro de decisão.
- Decisão do campo é uma chamada com todas as mudanças, cada uma decidida explicitamente.
- Observação obrigatória na "recusa com observação", até 500 caracteres.
- O item mostra quantas sugestões repetidas foram escondidas e por quê.
- Atualizar o prompt `review-question` no banco é passo manual de implantação.

## Deixado para quem constrói

- Contexto: 6 tokens de cada lado (decidido na implementação; 3 tokens davam só ~1 palavra).

- Diff com **DiffPlex 1.9.0** no `Questions.Domain` (aprovado em 2026-12-19; registrado no
  Complexity Tracking do `plan.md`). A forma de dividir em tokens fica com quem constrói.
- Formato do `Id` da mudança (ex.: hash curto de posição + removido + incluído).
- Quanto contexto mostrar ao redor de cada mudança.
- Nomes de tabelas, colunas e da migration (manual, como as demais do módulo).
