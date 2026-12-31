# Quickstart: validar a unificação de questões (#48)

Contratos: [api.md](./contracts/api.md), [backoffice-ui.md](./contracts/backoffice-ui.md).
Regras: [data-model.md](./data-model.md).

## 1. Testes automáticos

```bash
dotnet build Backend/src/EstudaKi.slnx
dotnet test Backend/src/EstudaKi.slnx
cd Backoffice && npm run lint && npm test -- --watch=false && npm run build
```

Casos que precisam existir:

- **Texto e nota**: acentos, pontuação, espaços, HTML e ordem das alternativas dão 100%; rodapés de
  formatos diferentes não mudam a nota.
- **Grupos**: A≈B e B≈C sem A≈C não juntam as três; mesma prova nunca agrupa; sobra com mesmo número
  agrupa; o resultado independe da ordem de entrada.
- **Alerta**: correta × incorreta alerta; a mesma palavra em todas não alerta.
- **Unificação**: cada erro da tabela do contrato sem nenhuma gravação; vínculos e números corretos;
  origem preservada; falha entre vincular e excluir, seguida de repetição só com as restantes; texto alterado depois da conferência; duas unificações
  simultâneas com versões diferentes.

## 2. Levantamento e calibração (só leitura)

Usar apenas consultas de leitura e `GET /duplicate-questions`. **Não unificar** São José do Rio Preto
nem Vunesp 146-2025.

1. Fazer o levantamento de referência (research R10) e pedir ao responsável que confira uma amostra.
2. Comparar os grupos do sistema com o levantamento, questão por questão.
3. Depois dos ajustes, medir o edital de controle, que não pode ter sido usado para ajustar.

| Edital | Nível | Esperado |
|---|---|---|
| São José do Rio Preto 01/2025 | 90 | ≥ 95% das repetidas; até 30 s |
| Vunesp 146-2025 | 90 | ≥ 95% dos pares |
| CNU 2 | 75 a 95 | nenhum grupo |
| Controle (fora da issue, de preferência de outra banca) | 90 | ≥ 95% das repetidas |

Registrar em `Backend/docs/048-unificar-questoes-repetidas/README.md` o acerto, o tempo, os grupos
divididos, os grupos indevidos e os rodapés não reconhecidos.

## 3. Fluxo na tela

Em um edital de teste local, com questões criadas para isso:

1. Conferir o botão no bloco do edital e a ausência dele no card do exame.
2. Abrir: nível em 90%; trocar para 75% e ver os grupos mudarem.
3. Conferir e unificar um grupo de duas questões em menos de 1 minuto (SC-006). Abrir um grupo: diferenças destacadas, alerta e aviso de ordem quando cabíveis; "Unificar"
   desabilitado até escolher a versão.
4. Retirar uma questão, escolher a versão e confirmar. A mantida aparece em todas as provas com o
   número certo, a retirada continua na dela e a prova de origem aparece no editor.
5. Em um grupo com questão publicada a excluir: conferir o aviso, cancelar (nada muda) e confirmar.
6. Com o modal aberto, excluir uma questão do grupo por outra sessão e confirmar: erro e nada muda.
