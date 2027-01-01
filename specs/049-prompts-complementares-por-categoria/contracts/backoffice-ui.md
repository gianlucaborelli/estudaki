# Contrato de UI: Backoffice (#49)

Módulo `Backoffice/src/app/modules/ai/`, mesmos padrões da [#42](../../042-gestao-de-prompts-de-ia/contracts/backoffice-ui.md). Categorias exibidas com o `ExamCategoryPipe` existente.

## Rotas (`backofficeGuard`, lazy)

| Rota | Componente | Mudança |
|---|---|---|
| `/ai/prompts/:name` | `AiPromptDetail` | padrão: seção "Complementos"; complemento: variação descrita abaixo |
| `/ai/prompts/:name/edit` | `AiPromptEditor` | em complemento, campo Título no lugar de Descrição |
| `/ai/prompts/:name/complements/new` | `AiPromptEditor` (modo criação) | **nova**; `canDeactivate` como na edição; aceita `?category=` |

## Lista de prompts (`/ai/prompts`)

- O nome é texto, sem link. Coluna "Ações" no fim, como na lista de Provas: "Ver" e "Editar" ("Cadastrar" sem versão; só "Ver" quando o sistema não usa o prompt).

## Seção "Complementos" (`views/components/prompt-complements`)

Só na tela de um prompt padrão usado pelo sistema.

- No topo, o botão "Adicionar complemento" abre um menu com os tipos de prova; escolher um abre o editor com a categoria preenchida.
- Um bloco por categoria **com complementos**, na ordem da API, com "Ver texto final". As categorias vazias só aparecem no menu. Sem nenhum complemento: "Nenhum complemento. As revisões usam só o prompt padrão."
- Cada complemento: título (texto, sem link), situação "Ativo" ou "Inativo" em texto, versão curta, data e autoria.
- Ações, em botões com ícone: "Ver" e "Editar" (abrem a tela e o editor dele), "Ativar" ou "Desativar" (com confirmação), "Mover para cima" e "Mover para baixo" (`aria-label` com o título; desabilitados nas pontas e durante a gravação). A troca de ordem grava na hora; em erro, a lista é recarregada e a mensagem aparece.
- Padrão não cadastrado ou inativo: aviso "Os complementos só são usados quando o prompt padrão está em uso."
- "Ver texto final" abre um diálogo só para leitura, com `PromptMarkdownView` (Formatado / Texto puro) e a lista dos complementos incluídos. Com `available: false`: "O prompt padrão não está em uso. As revisões falham até ele ser cadastrado ou reativado."

## Tela do complemento (`AiPromptDetail`)

- Sem link ou botão de voltar, aqui e no editor, como nas demais telas do Backoffice. Título da página: o título do complemento. Fatos: categoria, situação, versão em uso e "Em uso desde" (rótulo "Versão definida em" quando inativo).
- Ações: "Editar", "Ativar"/"Desativar", "Apagar". Com `canDelete: false`, no lugar de "Apagar": "Já usado em consultas de IA: só pode ser desativado."
- Sem o aviso de que as consultas falham, que é só do padrão. Apagar pede confirmação e volta para a tela do padrão.
- Histórico, "Ver" e "Voltar para esta versão" como na #42; num complemento inativo, a confirmação da volta avisa que ele continua inativo.

## Editor

- Criação: categoria (obrigatória), título, "Ativar ao salvar" (marcado), texto com pré-visualização. Salvar cria direto, sem comparação, e abre a tela do complemento.
- Edição: categoria só para leitura; título com contador `n / 100`; comparação e conflito como na #42.
- Mensagens: `TitleUpdated` → "Título atualizado."; `Created`/`Reused` em complemento inativo → "Nova versão salva. O complemento continua inativo."

## Modal "Revisar com IA"

- Com `prompts` preenchido, abaixo do resumo: "Prompts usados: review-question (3f9a…) · 1. Áreas e subáreas da OAB (77c1…)", como lista. Sem complementos: "Só o prompt padrão foi usado." Vale também para revisões do histórico.
