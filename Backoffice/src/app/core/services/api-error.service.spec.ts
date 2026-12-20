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
    [
      'question_review.changes_mismatch',
      'As mudanças deste item mudaram. Recarregue a revisão e decida de novo.',
    ],
    ['question.not_found', 'A questão não existe mais.'],
    ['public_notice.not_found', 'Edital não encontrado.'],
    ['ai_usage.invalid_period', 'Período inválido. Escolha até um ano.'],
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
