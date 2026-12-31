# Calibração (#48)

Medida em 31/12/2026 na base de teste, só leitura. Só ids e notas, sem conteúdo de questão.

- `reference.py`: levantamento independente. Distância de edição entre enunciados e entre alternativas
  correspondentes; par repetido quando as duas notas são de pelo menos 0,60. O padrão de rodapé do script
  é específico destes editais e não existe no produto.
- `results.json`: por edital, os grupos do levantamento e os do sistema em 75% e 90%.

O tempo e o acerto estão em `Backend/docs/048-unificar-questoes-repetidas/README.md`. Nenhum ajuste foi feito
no algoritmo a partir destes editais.

## Amostra para conferência do responsável

Pares de menor nota: se estes forem repetidos, os demais também são.

| Edital | Questão A | Questão B | Situação |
|---|---|---|---|
| Rio Preto | `6a8299abc2503b5a49964730` | `6a8298b6c2503b5a49964688` | repetida perdida em 90%, encontrada em 80% ou menos |
| Rio Preto | `6a829e61c2503b5a49964aef` | `6a829d9ec2503b5a49964a1f` | agrupada, 99% |
| Rio Preto | `6a828f4ec2503b5a49964291` | `6a828ed0c2503b5a49964229` | agrupada, 98% |
| Vunesp | `69f82f70317209873062dfdf` | `69f82f70317209873062df8a` | agrupada, 91% |
| Vunesp | `69f82f70317209873062dfd5` | `69f82f70317209873062df80` | repetida perdida em todos os níveis |
| Vunesp | `69f82f70317209873062e001` | `69f82f70317209873062dfaa` | falsa, agrupada só em 75% |
