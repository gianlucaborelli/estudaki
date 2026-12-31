# Research: unificar questões repetidas (#48)

Base: leitura do código em 2026-12-31. A calibração nos editais reais ainda não foi feita; os pontos
que dependem dela estão marcados.

## R1. Texto comparável

- **Decision**: para enunciado e cada alternativa: retirar rodapés (R2), tags HTML e imagens;
  decodificar entidades; passar para minúsculas; decompor em Unicode e retirar acentos; manter só
  letras, dígitos e símbolos matemáticos, sem espaços.
- **Rationale**: atende o FR-004 e absorve a falha de OCR mais comum, palavras coladas.
- **Alternatives considered**: manter espaços (penaliza palavras coladas); usar o
  `ReviewContentFormatter` (preserva HTML de propósito).
- **Limite**: "1,5" e "15" ficam iguais na nota, mas aparecem na conferência, que usa o texto
  original (R5).

## R2. Rodapé do caderno

- **Decision**: detectar pelo próprio edital, sem padrões por banca. É tratada como rodapé a maior
  sequência de duas ou mais palavras que se repete em três ou mais questões de uma prova e não aparece
  em nenhuma outra prova. Ela é retirada em qualquer posição do texto. Cada questão conta só para sua
  prova de origem (ou a primeira, se não houver).
- **Rationale**: a feature precisa servir a qualquer edital. O rodapé costuma trazer o nome da prova,
  então é exclusivo dela. Um falso positivo tem pouco efeito: o trecho retirado não existe nas outras
  provas, portanto não é o que torna duas questões iguais. Frases comuns, como "Assinale a alternativa
  correta", aparecem em várias provas e ficam.
- **Alternatives considered**: expressões regulares por banca (exigem manutenção a cada formato);
  remover todo trecho frequente (apagaria frases legítimas); padrão configurável em tela.
- **Limites**: não reconhece rodapé em menos de três questões nem rodapé idêntico em todas as provas.
  O efeito é medido na calibração.
- **Escopo**: o rodapé é ignorado na nota, mas não é retirado da questão (FR-021).

## R3. Similaridade

- **Decision**: coeficiente de Dice sobre o multiconjunto de trigramas do enunciado e de cada
  alternativa. Os trigramas não atravessam campos, então a ordem das alternativas não interfere.
  Só questões do mesmo tipo são comparadas; as sem trigramas ficam de fora.
- **Rationale**: a issue usou trigramas de caracteres no levantamento. O cálculo é linear no tamanho
  do texto e o limite `2·min(a,b)/(a+b)` descarta pares de tamanhos muito diferentes sem comparar.
- **Alternatives considered**: hash (qualquer variação muda o resultado); Levenshtein (quadrático e
  sensível à ordem); embeddings de IA (custo e dependência externa).
- **A calibrar**: comparar com o novo levantamento (R10). Se o acerto ficar abaixo da meta, comparar
  Dice com Jaccard antes de mexer nos níveis.
- **Desempenho**: cerca de 1,7 milhão de pares no maior edital. Trigramas ordenados em vetores,
  comparação em memória e sem cache; trocar o nível refaz a análise. O tempo real será medido no
  quickstart (SC-004). Se passar de 30 s, paralelizar o cálculo dos pares.

## R4. Formação dos grupos

- **Decision**: ordenar os pares que atingem o nível da maior para a menor nota (empate pelos ids) e
  juntar dois grupos só se **todos** os pares cruzados atingirem o nível e não houver conflito de
  prova. A similaridade do grupo é a menor entre os pares.
- **Conflito de prova**: duas questões conflitam quando compartilham uma prova, exceto se tiverem o
  mesmo número (maior que zero) nela. Essa exceção cobre a sobra de uma unificação interrompida (R6).
- **Rationale**: decisão do clarify. O resultado não depende da ordem de leitura do banco.
- **Alternatives considered**: componentes conexos (juntariam questões por meio de uma intermediária).

## R5. Diferenças, alerta e ordem das alternativas

- **Decision**:
  - *Correspondência*: cada alternativa é ligada à mais parecida ainda livre; as que sobram aparecem
    como sem correspondente.
  - *Ordem*: informação do grupo quando a correspondência muda a posição de alguma alternativa.
  - *Alerta*: compara com a primeira questão do grupo a quantidade de cada palavra da lista
    (correta/incorreta, certo/errado, verdadeiro/falso, exceto, não, com plurais e gêneros), por
    campo correspondente. Quantidade diferente gera alerta com as palavras.
  - *Destaque*: `QuestionReviewChanges.Split` (DiffPlex por palavra) sobre o texto sem HTML, com
    `[imagem]` no lugar das imagens. É calculado sob demanda, ao abrir o grupo ou trocar a referência.
- **Rationale**: reaproveita o diff da #15. Calcular sob demanda evita montar as diferenças de
  centenas de questões que talvez não sejam abertas.
- **Referência**: a primeira questão do grupo até a pessoa escolher a versão mantida; depois, a
  escolhida. A tela informa que referência não é escolha (nada vem marcado).
- **Alternatives considered**: diff no navegador (duplicaria a lógica ou exigiria biblioteca).

## R6. Unificar sem transação

- **Decision**: não usar transação do MongoDB, que exige replica set; o repositório não define a
  topologia de produção e nenhum código atual usa transações. Ordem:
  1. ler e validar todas as questões; qualquer problema encerra sem gravar;
  2. gravar os vínculos finais na mantida, só se ela ainda tiver as mesmas provas da leitura;
  3. excluir as demais, cada uma só se ainda tiver as mesmas provas da leitura.
- **Falha entre 2 e 3**: sobra uma cópia, mas nenhuma prova perde a questão. A resposta traz
  os ids que restaram, e repetir com a mantida e só esses ids conclui a exclusão (repetir com todos
  cairia em questão inexistente). Cópia já excluída por outra pessoa conta como concluída; pela exceção do R4, a cópia também volta à análise.
- **Concorrência**: se duas pessoas unificam o mesmo grupo mantendo versões diferentes, as condições
  impedem que uma exclua a versão que a outra acabou de manter.
- **Alternatives considered**: excluir antes de vincular (pode perder a questão); substituir o
  documento inteiro com `Update` (apagaria uma edição simultânea).

## R7. Prova de origem

- **Decision**: usar o `QuestionExam.SourceExamId` já existente. O vínculo de origem da mantida
  conserva o valor e os vínculos recebidos ficam vazios, como hoje. Se a mantida não tiver origem e
  estiver em uma única prova, essa prova vira a origem. Se estiver em várias, a origem fica
  desconhecida e a tela diz isso.
- `QuestionDto` passa a expor `sourceExamId`, exibido na lista de questões e no editor, onde a
  alternativa correta é marcada (FR-020).
- **Alternatives considered**: manter o erro atual quando não há origem (bloquearia questões antigas).

## R8. Questões publicadas

- **Decision**: o pedido leva os ids publicados que a pessoa confirmou. Se houver publicada a
  excluir fora dessa lista, a API responde 409 com os ids, sem gravar; a tela mostra o aviso e envia
  de novo após a confirmação.
- **Rationale**: cobre a questão publicada depois da análise (US5, cenário 4).

## R9. Comando existente

- **Decision**: reescrever o `UnifyQuestionCommand`. Nenhum endpoint o usa, só um teste. Hoje ele
  ignora ids inexistentes, pode duplicar vínculos e não conhece o edital.
- **Alternatives considered**: criar outro comando (deixaria o antigo como código morto).

## R10. Levantamento de referência e generalidade

- **Decision**: refazer o levantamento, só com leitura, com um script fora do produto e outra medida
  (distância de edição sobre o texto normalizado), sem usar o código da feature. O responsável confere
  uma amostra. O resultado guarda só ids e notas em `calibration/`, nesta pasta.
- **Edital de controle**: ao menos um edital fora da issue, de preferência de outra banca, medido
  depois dos ajustes e nunca usado para ajustar.
- **Rationale**: a issue só traz contagens, que não mostram se as questões certas foram achadas. Um
  método igual ao do sistema repetiria os mesmos erros.
- **Alternatives considered**: comparar só contagens; ajustar as regras aos editais da issue.

## R11. Texto editado depois da conferência

- **Decision**: a análise e a comparação devolvem um `contentHash` por questão (SHA-256 de tipo,
  enunciado e textos das alternativas na ordem). A unificação recebe os hashes exibidos e recusa com
  409 se algum mudou. A tela usa sempre o mais recente que mostrou.
- **Rationale**: garante que a pessoa confirma o que viu, sem guardar nada no banco. O gabarito fica
  fora do hash, pois lançá-lo não muda o texto conferido.
- **Alternatives considered**: data de alteração (a questão não tem esse campo).
