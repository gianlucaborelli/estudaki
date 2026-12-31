# Data Model: Gestão de prompts de IA (#42)

Persistência: MongoDB, coleção `ai_prompts` (módulo AI). Sem mudanças no Postgres e sem
migrations. Decisões em [research.md](./research.md).

## AIPrompt (documento, já existe — ampliado)

| Campo | Tipo | Regra |
|---|---|---|
| `Id` | ObjectId | já existe |
| `Name` | string | já existe; estável, conhecido pelo código (ex.: `review-question`); não muda |
| `Content` | string | texto da versão em uso; sempre igual a `Versions[CurrentHash].Text` depois da primeira escrita |
| `Description` | string? | já existe; editável, até 500 caracteres; não versionada |
| `IsActive` | bool | já existe; salvar ou voltar versão reativa (FR-015) |
| `CreatedAt` / `UpdatedAt` | DateTime | já existem; `UpdatedAt` = última escrita; não é a data exibida (ver "Entrada em uso") |
| `CurrentHash` | string (64 hex) **novo** | hash da versão em uso |
| `Revision` | long **novo** | começa em 0 (documento legado, sem o campo, ou inexistente); +1 a cada escrita; controle de concorrência. O filtro da escrita com 0 aceita também o campo ausente (R5) |
| `Versions` | list<AIPromptVersion> **novo** | só inclusão (FR-010) |
| `Changes` | list<AIPromptChange> **novo** | só inclusão (FR-019) |

O documento é lido ignorando campos desconhecidos (R16). O mapeamento do Mongo fica em
`AI.Infrastructure`; as entidades não têm atributos do driver (R14).

Documento legado (sem `Versions`): o domínio expõe uma versão inicial virtual derivada de
`Content` (R4) e `CurrentHash = PromptHash.Compute(Content)`; a primeira escrita a grava,
com uma troca `HistoryStart` (`ChangedAt` = `CreatedAt` da versão de início).

**Entrada em uso**: data e autoria exibidas com a versão em uso vêm da última troca de `Changes`
(`ChangedAt`, `ChangedBy`), que sempre aponta para `CurrentHash`.

### AIPromptVersion (embutido)

| Campo | Tipo | Regra |
|---|---|---|
| `Hash` | string (64 hex) | `PromptHash.Compute(Text)`; único dentro do prompt |
| `Text` | string | imutável; 1–50.000 caracteres, não só espaços; quebras de linha `\n` (exceto a versão de início, guardada como estava — R3) |
| `CreatedAt` | DateTime (UTC) | |
| `CreatedBy` | string? | `null` na versão de início do histórico |

### AIPromptChange (embutido)

| Campo | Tipo | Regra |
|---|---|---|
| `FromHash` | string? | `null` na primeira versão de um prompt novo e no `HistoryStart` |
| `ToHash` | string | versão que passou a valer |
| `Reason` | enum `HistoryStart \| NewVersion \| Revert \| ReusedText` | gravado como texto, pelo mapeamento da Infrastructure (R14) |
| `ChangedAt` | DateTime (UTC) | |
| `ChangedBy` | string? | `null` no `HistoryStart` |

## Regras do domínio (métodos de `AIPrompt`)

- `static Create(name, text, description, by, now)`: prompt "não cadastrado" → documento
  com uma versão e uma troca `NewVersion` (`FromHash = null`), `IsActive = true`.
- `Save(text, description, by, now) → SaveOutcome`:
  1. valida (vazio/só espaços, > 50.000 → erro); se o hash do texto recebido já é o em uso, mantém
     o texto como está; senão, normaliza as quebras de linha (R3) e calcula o hash;
  2. garante o histórico (grava a versão de início, se legado);
  3. `hash == CurrentHash` → só atualiza a descrição se mudou (`DescriptionUpdated`) ou
     nada (`Unchanged`); se estava inativo, reativa
     (`Reactivated`, sem troca nem versão nova);
  4. `hash` já existe em `Versions` → passa a ser a em uso, troca `ReusedText` (`Reused`);
  5. senão → nova versão + troca `NewVersion` (`Created`);
  6. em toda escrita: `Content = texto em uso`, `IsActive = true`, `UpdatedAt = now`,
     `Revision++`.
- `Revert(hash, by, now)`: `hash` inexistente → erro `version_not_found`; igual ao em uso
  → erro `already_current`; senão troca `Revert`, `Content`, `IsActive = true`,
  `UpdatedAt = now`, `Revision++`.
- Nenhum método remove ou altera itens de `Versions`/`Changes`.

## Catálogo e situação (Application)

`AiConsultationPrompts.KnownPrompts`: pares `(PromptName, AiConsultationType)` de cada
tipo de consulta. Situação de cada linha da lista:

| Situação | Condição | Pode editar |
|---|---|---|
| `InUse` | nome no catálogo, documento ativo | sim |
| `Inactive` | nome no catálogo, documento inativo | sim (salvar reativa) |
| `NotRegistered` | nome no catálogo, sem documento | sim (cria a 1ª versão) |
| `NotUsed` | documento cujo nome não está no catálogo | não (só leitura) |

## Consulta de IA (já existe, #15 — sem mudança de schema)

`Ai.Consultations.PromptName` + `PromptHash` ligam cada consulta a uma versão. Novo
método de leitura `IAiConsultationRepository.CountByPromptHashAsync(promptName)` →
`hash → quantidade` (todos os status, `PromptHash` não nulo). Hashes sem versão no
histórico = "versão anterior ao histórico".

## Preparação para a #49 (complementares, fora desta feature)

- `PromptName` + `PromptHash` da consulta identificam sempre o prompt **padrão** do tipo; o
  hash é o do texto dele, nunca o do texto combinado com complementos (research R13).
- Um complementar será outro documento de `ai_prompts`, com `Versions`, `Changes` e
  `Revision` próprios. O vínculo com a categoria, a situação dele na lista (hoje cairia em
  `NotUsed`) e o registro dos complementos usados por consulta são da #49.
