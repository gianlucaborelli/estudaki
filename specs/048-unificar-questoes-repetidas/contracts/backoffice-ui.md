# Contract: Backoffice

## Botões

- `public-notice.component`: botão "Unificar Questões" (`merge_type`), desabilitado sem edital.
  Abre o modal sob demanda (`import()`), como o da revisão por IA.
- `exam-detail-component`: botão e método removidos.
- Ao fechar o modal depois de unificar, a lista da aba "Questões" é recarregada e a questão
  selecionada é limpa, pois pode ter sido excluída.

## Modal "Unificar questões repetidas"

**Topo**: seletor "Similaridade mínima" (75%, 80%, 85%, 90%, 95%; inicia em 90%) e total de grupos.
Trocar o nível refaz a análise e descarta escolhas e retiradas não confirmadas.

| Estado | Texto |
|---|---|
| Analisando | "Comparando as questões do edital…" |
| Vazio | "Nenhuma questão repetida encontrada com N% de similaridade." |
| Menos de duas provas ou nenhuma questão | "Este edital não tem questões de provas diferentes para comparar." |
| Falha | mensagem do `ApiErrorService` e "Tentar de novo" |

**Esquerda — tabela de grupos**: similaridade, quantidade de questões, início do enunciado, provas e
aviso de sentido invertido. O primeiro grupo já vem selecionado. Escolher outro mantém as escolhas e
retiradas do anterior. Abaixo de 900px, a tabela fica acima das questões.

**Direita — grupo selecionado** (as diferenças carregam na primeira seleção; cabeçalho e rodapé fixos,
questões com rolagem própria):

- Cabeçalho: similaridade e quantidade. Cada questão mostra prova, número e o selo "Publicada".
- Alerta, com ícone e texto: "Atenção: há diferença em palavras que invertem o sentido (…)".
- Informação: "As alternativas estão em ordem diferente."
- Cada questão: opção "Manter esta versão", "Retirar do grupo", enunciado e alternativas com
  `<del>`/`<ins>` (rótulo para leitor de tela, não só cor) e imagens.
- Referência: a primeira questão, com o texto "Diferenças em relação a esta questão"; passa a ser a
  mantida quando a pessoa escolhe.
- "Unificar": habilitado só com versão escolhida e duas ou mais questões no grupo.
- Retirar a questão escolhida desfaz a escolha. Retirar qualquer questão mantém a similaridade
  e os avisos, com o texto "Referem-se ao grupo original".

**Confirmação**: versão mantida (prova e número), provas que ela receberá e quantas questões serão
excluídas, com o texto "Esta ação não pode ser desfeita". Se houver publicadas a excluir, lista cada
uma e avisa que a URL delas deixará de existir.

**Depois**: o grupo sai da lista e o seguinte é selecionado (ou o anterior, no fim da lista); os demais mantêm escolhas e retiradas. Em
`published_not_confirmed`, a confirmação reabre com o aviso. Em `content_changed`, as
diferenças são recarregadas e a escolha é desfeita. Em `incomplete`, o grupo fica só com a mantida e
as restantes, e "Tentar de novo" envia apenas essas. Nos demais erros, o grupo permanece e mostra a
mensagem.

## Prova de origem

Na lista de questões e no editor, quando a questão está em mais de uma prova:
"Versão da prova: <cargo>. Use a ordem das alternativas desta prova ao lançar o gabarito." Sem
origem conhecida: "Prova de origem não registrada."

## Mensagens (`ApiErrorService`)

| `code` | Mensagem |
|---|---|
| `question_unification.question_missing` | Alguma questão do grupo não existe mais. Nada foi alterado; refaça a análise. |
| `question_unification.not_in_public_notice` | Alguma questão não pertence mais a este edital. Nada foi alterado. |
| `question_unification.same_exam` | O grupo tem questões diferentes da mesma prova. Nada foi alterado. |
| `question_unification.content_changed` | O texto de alguma questão mudou. Nada foi alterado; confira o grupo de novo. |
| `question_unification.published_not_confirmed` | Há questões publicadas no grupo. Confirme a exclusão delas. |
| `question_unification.outdated` | A questão mudou durante a operação. Nada foi alterado; refaça a análise. |
| `question_unification.incomplete` | A unificação não terminou: alguma cópia não foi excluída. Tente de novo. |
