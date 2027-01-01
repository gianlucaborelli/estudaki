# 042 — Gestão de prompts de IA no Backoffice

**Issue**: #42 · **Branch**: `feat/42-gestao-de-prompts-de-ia` · Especificação em
[`specs/042-gestao-de-prompts-de-ia`](../../../specs/042-gestao-de-prompts-de-ia/spec.md).

## Resumo

Os prompts que o sistema envia à IA são vistos, editados e versionados pelo Backoffice, sem mexer
direto no banco. Uma mudança vale já na próxima consulta de IA.

- A versão de um prompt é o SHA-256 do texto, o mesmo hash que cada consulta grava em
  `Ai.Consultations.PromptHash`. Assim o histórico mostra quantas consultas usaram cada versão.
- Tudo fica no próprio documento do prompt, em `ai_prompts` (Mongo): texto em uso, `CurrentHash`,
  `Revision`, `Versions` e `Changes`. Cada gravação é um único `replace` atômico.
- Os prompts que o sistema usa são os de `AiConsultationPrompts` (`Estudaki.Commons.Core`). Não há
  criação nem exclusão de prompts padrão: um nome fora dessa lista aparece só para leitura. Os
  complementos por categoria de prova, que podem ser criados e apagados, são da
  [#49](../049-prompts-complementares-por-categoria/README.md).

Não há configuração nova, migration nem script de banco.

## Como usar

**Backoffice → IA → Prompts** lista os prompts, a versão em uso e a situação:

| Situação | Significado |
|---|---|
| Em uso | As consultas de IA usam a versão mostrada |
| Inativo | As consultas falham (`prompt_not_found`) até ele ser reativado |
| Não cadastrado | O sistema precisa dele e ele não existe no banco; as consultas falham até o cadastro |
| Não usado pelo sistema | Existe no banco, mas nenhum código o usa; só leitura |

Na tela do prompt:

- O texto aparece **Formatado** ou como **Texto puro**. A formatação é só para leitura: a IA recebe o
  texto puro.
- **Editar** abre o editor com pré-visualização. **Salvar** mostra as diferenças e pede confirmação.
  Mudar só a descrição não cria versão. O texto vai até 50.000 caracteres e a descrição até 500.
- **Histórico** mostra autoria, data e número de consultas de cada versão. **Ver** abre o texto e o que
  muda em relação à versão em uso; **Voltar para esta versão** a põe em uso de novo, sem apagar nada.
- **Reativar** aparece nos prompts inativos e não cria versão. Como não é uma troca de versão, a
  reativação não entra no histórico: fica só no log, sem a autoria.

### Endpoints (todos com `Admin` ou `Backoffice`)

| Método | Rota | Uso |
|---|---|---|
| GET | `/api/ai/prompts` | Lista |
| GET | `/api/ai/prompts/{name}` | Detalhe com o texto em uso |
| PUT | `/api/ai/prompts/{name}` | Salva texto e descrição (`{ content, description, expectedRevision }`) |
| GET | `/api/ai/prompts/{name}/versions` | Histórico, trocas e consultas por versão |
| GET | `/api/ai/prompts/{name}/versions/{hash}` | Texto de uma versão |
| POST | `/api/ai/prompts/{name}/revert` | Volta para uma versão (`{ hash, expectedRevision }`) |

Contratos completos: [`contracts/http-api.md`](../../../specs/042-gestao-de-prompts-de-ia/contracts/http-api.md).

## Comportamentos a conhecer

- **Início do histórico**: um prompt cadastrado antes desta feature ganha o histórico na primeira
  gravação. Até lá a tela mostra a versão atual como "Início do histórico". Consultas com hashes
  anteriores aparecem em "Versões anteriores ao histórico", sem o texto (ele continua no registro de cada
  consulta, no bucket).
- **Conflito**: cada gravação confere a `Revision` lida. Se outra pessoa salvou antes, a API responde
  `409 ai_prompt.conflict` e o editor mantém o texto digitado.
- **Quebras de linha**: o navegador troca `CRLF` por `LF`. Se o texto não mudou, o Backoffice envia o
  original, para não criar uma versão só por isso. Ao editar um texto em `CRLF`, a versão nova fica em
  `LF`.
- **Primeiro cadastro simultâneo**: não há índice único por nome. Duas pessoas que cadastrem o mesmo
  prompt pela primeira vez no mesmo instante podem criar dois documentos. Se acontecer, apague o
  repetido no banco.
- **Logs**: só nome do prompt, hashes e resultado; nunca o texto nem a autoria.

## Não editar mais direto no banco

Mudar só `Content` em `ai_prompts` deixa `CurrentHash` desatualizado, e as consultas seguintes ficam com
um hash fora do histórico. Use sempre a tela.

## Voltar a aplicação para a versão anterior

A versão anterior a esta feature não lê os campos novos: depois da primeira gravação pela tela, voltar a
imagem pararia as revisões por IA. Antes de voltar, no Mongo:

```js
// 1. cópia de segurança
db.ai_prompts.aggregate([{ $out: "ai_prompts_backup_042" }])
// 2. volta ao formato antigo; o texto em uso continua em Content
db.ai_prompts.updateMany({}, { $unset: { CurrentHash: "", Revision: "", Versions: "", Changes: "" } })
```

Depois disso o histórico só existe na cópia. As próximas versões da aplicação ignoram campos
desconhecidos, então o passo só é necessário para voltar a uma imagem anterior à #42.
