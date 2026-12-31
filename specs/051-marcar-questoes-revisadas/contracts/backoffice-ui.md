# Contrato da interface (#51)

## Tabela de questões

| Coluna | Conteúdo |
|---|---|
| Nr | número (ordenável, como hoje) |
| Qt. Alt | quantidade de alternativas |
| C. Alt | quantidade de alternativas corretas |
| Publ. | ícone "Publicada" (verde) ou "Não publicada" (vermelho) |
| Rev. | ícone "Revisada" (verde) ou "Não revisada" (vermelho) |

- Os ícones têm formas diferentes, dica ao passar o mouse e o mesmo texto para leitor de tela.
- Sem alternativas, "Qt. Alt" e "C. Alt" mostram 0.
- Salvar, revisar com IA, unificar, publicar o edital e "Republicar" atualizam a linha sem recarregar a página.
- Depois de criar uma questão, a lista é recarregada e nenhuma linha fica selecionada.

## Modal de questão

**Aviso** (só ao editar uma questão revisada, no início do conteúdo):

- "Esta questão já foi revisada." com a ação "Remover marcação".
- Depois de acionar: "A marcação de revisada será removida ao salvar." com a ação "Desfazer".

**Rodapé**, da esquerda para a direita: "Cancelar", "Salvar como Revisado", "Salvar".

| Ação | Conteúdo | Marcação |
|---|---|---|
| Salvar | grava | mantém |
| Salvar, após "Remover marcação" | grava | remove |
| Salvar como Revisado | grava | marca, mesmo após "Remover marcação" |
| Cancelar | descarta | não muda |

A caixa "Questão anulada" faz parte do conteúdo: os dois botões de salvar a gravam, e "Cancelar" a descarta.

**Salvando**: os botões do rodapé ficam desativados e o modal não fecha com Esc nem com clique fora, para a
lista não perder a mudança.

**Erro**: o modal continua aberto com o que foi digitado, os botões voltam e a mensagem do
`ApiErrorService` aparece junto ao rodapé, anunciada ao leitor de tela. `exam.not_found` ganha a tradução
"A prova não existe mais ou a questão não está nela.".
