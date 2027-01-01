import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { ApiErrorService, GENERIC_ERROR_MESSAGE } from './api-error.service';

function problem(code: string | undefined, status = 409): HttpErrorResponse {
  return new HttpErrorResponse({
    status,
    error: { title: 'Conflict', status, code, traceId: 'abc' },
  });
}

describe('ApiErrorService', () => {
  let service: ApiErrorService;

  beforeEach(() => {
    service = TestBed.inject(ApiErrorService);
    vi.spyOn(console, 'error').mockImplementation(() => undefined);
  });

  afterEach(() => vi.restoreAllMocks());

  it.each([
    ['question_review.already_in_progress', 'Esta questão já tem uma revisão em andamento.'],
    ['question_review.item_already_decided', 'Este item já foi decidido por outra pessoa.'],
    ['question_review.not_awaiting_decision', 'Esta revisão não está aguardando decisão.'],
    ['question_review.item_not_found', 'Revisão ou item não encontrado.'],
    ['exam.not_found', 'A prova não existe mais ou a questão não está nela.'],
    [
      'question_review.changes_mismatch',
      'As mudanças deste item mudaram. Recarregue a revisão e decida de novo.',
    ],
    [
      'question_unification.question_missing',
      'Alguma questão do grupo não existe mais. Nada foi alterado; refaça a análise.',
    ],
    [
      'question_unification.not_in_public_notice',
      'Alguma questão não pertence mais a este edital. Nada foi alterado.',
    ],
    [
      'question_unification.same_exam',
      'O grupo tem questões diferentes da mesma prova. Nada foi alterado.',
    ],
    [
      'question_unification.content_changed',
      'O texto de alguma questão mudou. Nada foi alterado; confira o grupo de novo.',
    ],
    [
      'question_unification.published_not_confirmed',
      'Há questões publicadas no grupo. Confirme a exclusão delas.',
    ],
    [
      'question_unification.outdated',
      'A questão mudou durante a operação. Nada foi alterado; refaça a análise.',
    ],
    [
      'question_unification.incomplete',
      'A unificação não terminou: alguma cópia não foi excluída. Tente de novo.',
    ],
    ['question.not_found', 'A questão não existe mais.'],
    ['public_notice.not_found', 'Edital não encontrado.'],
    ['ai_usage.invalid_period', 'Período inválido. Escolha até um ano.'],
    ['ai_prompt.not_found', 'Prompt não encontrado.'],
    ['ai_prompt.version_not_found', 'Esta versão não está no histórico do prompt.'],
    ['ai_prompt.read_only', 'Este prompt não é mais usado pelo sistema e não pode ser alterado.'],
    ['ai_prompt.already_current', 'Esta já é a versão em uso.'],
    [
      'ai_prompt.conflict',
      'O prompt foi alterado por outra pessoa depois que você começou. Recarregue a versão nova; o seu texto continua no editor.',
    ],
    [
      'ai_prompt_complement.title_taken',
      'Já existe um complemento com este título nesta categoria.',
    ],
    [
      'ai_prompt_complement.already_used',
      'Este complemento já foi usado em consultas de IA e não pode ser apagado. Você pode desativá-lo.',
    ],
    [
      'ai_prompt_complement.order_conflict',
      'A lista de complementos mudou. Confira a ordem atual e tente de novo.',
    ],
  ])('translates %s', (code, message) => {
    expect(service.message(problem(code))).toBe(message);
    expect(service.code(problem(code))).toBe(code);
  });

  it('translates outdated and invalid classification', () => {
    expect(service.message(problem('question_review.item_outdated'))).toContain(
      'Você pode recusá-lo',
    );
    expect(service.message(problem('question_review.invalid_classification', 422))).toContain(
      'classificação ficaria inválida',
    );
  });

  it.each([
    ['content', 'Prompt content is required.', 'O texto do prompt não pode ficar vazio.'],
    [
      'content',
      'Prompt content must be at most 50000 characters long.',
      'O texto passa do limite de 50.000 caracteres.',
    ],
    [
      'description',
      'Prompt description must be at most 500 characters long.',
      'A descrição passa do limite de 500 caracteres.',
    ],
    ['title', 'Complement title is required.', 'O título do complemento não pode ficar vazio.'],
    [
      'title',
      'Complement title must be at most 100 characters long.',
      'O título passa do limite de 100 caracteres.',
    ],
    ['category', 'Exam category is invalid.', 'Escolha uma categoria de prova válida.'],
    ['other', 'Something.', GENERIC_ERROR_MESSAGE],
  ])('translates the validation of %s: %s', (field, title, message) => {
    const error = new HttpErrorResponse({
      status: 400,
      error: { code: 'validation.failed', errors: { [field]: [title] } },
    });

    expect(service.message(error)).toBe(message);
  });

  it('falls back to the generic message and never shows the raw error', () => {
    expect(service.message(problem('something.unknown'))).toBe(GENERIC_ERROR_MESSAGE);
    expect(service.message(problem(undefined, 500))).toBe(GENERIC_ERROR_MESSAGE);
    expect(service.message(new Error('boom'))).toBe(GENERIC_ERROR_MESSAGE);
    expect(service.message(new HttpErrorResponse({ status: 502, error: 'Bad gateway' }))).toBe(
      GENERIC_ERROR_MESSAGE,
    );
    expect(service.code(new Error('boom'))).toBeNull();
  });

  it('translates the review failure reasons', () => {
    expect(service.reviewErrorLabel('publish_failed')).toBe('Não foi possível enviar o pedido');
    expect(service.reviewErrorLabel('timeout')).toBe('Tempo esgotado');
    expect(service.reviewErrorLabel('provider_error')).toBe('Erro do provedor de IA');
    expect(service.reviewErrorLabel('invalid_response')).toBe('Resposta inválida da IA');
    expect(service.reviewErrorLabel('prompt_not_found')).toBe('Prompt de revisão não cadastrado');
    expect(service.reviewErrorLabel('other')).toBe('Falha na revisão');
    expect(service.reviewErrorLabel(null)).toBe('');
  });
});
