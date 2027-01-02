import { HttpErrorResponse } from '@angular/common/http';
import { PLATFORM_ID } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { MatSnackBar } from '@angular/material/snack-bar';
import { Subject } from 'rxjs';
import { ErrorSnackbar } from '../../shared/component/error-snackbar/error-snackbar';
import { apiError, validationError } from '../../shared/testing/api-error.fixture';
import { ApiErrorService, GENERIC_ERROR_MESSAGE } from './api-error.service';

describe('ApiErrorService', () => {
  const snackBar = { open: vi.fn(), openFromComponent: vi.fn() };
  let dismissed: Subject<void>;
  let service: ApiErrorService;

  const shown = () => snackBar.open.mock.calls.map(([message]) => message);
  const internalError = (detail = 'Erro interno.', traceId = 'trace-1') =>
    apiError('internal.error', detail, { status: 500, traceId });

  function create(platform = 'browser') {
    TestBed.configureTestingModule({
      providers: [
        { provide: MatSnackBar, useValue: snackBar },
        { provide: PLATFORM_ID, useValue: platform },
      ],
    });
    service = TestBed.inject(ApiErrorService);
  }

  beforeEach(() => {
    vi.resetAllMocks();
    dismissed = new Subject();
    snackBar.openFromComponent.mockImplementation(() => ({ afterDismissed: () => dismissed }));
    vi.spyOn(console, 'error').mockImplementation(() => undefined);
    create();
  });

  afterEach(() => vi.restoreAllMocks());

  it('reads the code and the localized message', () => {
    const error = apiError('exam.not_found', 'A prova não existe mais.', { status: 404 });

    expect(service.code(error)).toBe('exam.not_found');
    expect(service.message(error)).toBe('A prova não existe mais.');
    expect(console.error).not.toHaveBeenCalled();
  });

  it.each([
    ['network failure', new HttpErrorResponse({ status: 0, error: new ProgressEvent('error') })],
    ['HTML', new HttpErrorResponse({ status: 502, error: '<html>Bad gateway</html>' })],
    ['proxy JSON', new HttpErrorResponse({ status: 502, error: { message: 'down' } })],
    ['no code', new HttpErrorResponse({ status: 500, error: { detail: 'Raw', title: 'Raw' } })],
    ['no detail', new HttpErrorResponse({ status: 500, error: { code: 'a.b', title: 'Raw' } })],
    ['not HTTP', new Error('boom')],
  ])('uses the generic message for an invalid body: %s', (_, error) => {
    expect(service.code(error)).toBeNull();
    expect(service.message(error)).toBe(GENERIC_ERROR_MESSAGE);
    expect(service.inlineMessage(error)).toBe(GENERIC_ERROR_MESSAGE);
    expect(service.fieldErrors(error)).toEqual({});
    service.notify(error);
    expect(shown()).toEqual([GENERIC_ERROR_MESSAGE]);
  });

  it('joins the messages of a field, only for validation errors', () => {
    expect(
      service.fieldErrors(validationError({ title: ['Curto.', 'Inválido.'], empty: [] })),
    ).toEqual({ title: 'Curto. Inválido.' });
    expect(service.fieldErrors(apiError('a.b', 'x', { errors: { title: ['y'] } }))).toEqual({});
    expect(service.fieldErrors(apiError('validation.failed', 'x', { errors: null }))).toEqual({});
  });

  describe('notify', () => {
    it('shows the message for 8 seconds, with a way to close it', () => {
      service.notify(apiError('exam.not_found', 'A prova não existe mais.'));

      expect(snackBar.open).toHaveBeenCalledExactlyOnceWith('A prova não existe mais.', 'Fechar', {
        duration: 8000,
        politeness: 'assertive',
      });
    });

    it('adds only the fields the screen does not show', () => {
      const error = validationError({ title: ['Título vazio.'], order: ['Ordem inválida.'] });

      service.notify(error, ['title']);

      expect(shown()).toEqual(['Há campos inválidos. Ordem inválida.']);
    });

    it('leaves the expired session to the interceptor', () => {
      service.notify(apiError('auth.required', 'Entre de novo.', { status: 401 }));
      expect(snackBar.open).not.toHaveBeenCalled();
    });

    it('shows nothing on the server', () => {
      TestBed.resetTestingModule();
      create('server');
      service.notify(apiError('a.b', 'x'));
      service.notify(internalError());
      expect(snackBar.open).not.toHaveBeenCalled();
      expect(snackBar.openFromComponent).not.toHaveBeenCalled();
    });

    it('gives the support code of an internal error, with no time limit', () => {
      service.notify(internalError());

      expect(snackBar.open).not.toHaveBeenCalled();
      expect(snackBar.openFromComponent).toHaveBeenCalledExactlyOnceWith(ErrorSnackbar, {
        data: { message: 'Erro interno.', traceId: 'trace-1' },
        politeness: 'assertive',
      });
    });

    it.each([409, 502, 503])('does not give the code for %i', (status) => {
      const error = apiError('a.b', 'Falhou.', { status });
      service.notify(error);
      expect(shown()).toEqual(['Falhou.']);
      expect(service.inlineMessage(error)).toBe('Falhou.');
    });

    it('keeps the internal error until it is closed, then shows the latest notice', () => {
      service.notify(internalError());
      service.notify(apiError('a.b', 'Primeiro.'));
      service.notify(apiError('a.b', 'Segundo.'));
      expect(snackBar.open).not.toHaveBeenCalled();

      dismissed.next();
      expect(shown()).toEqual(['Segundo.']);

      service.notify(apiError('a.b', 'Terceiro.'));
      expect(shown()).toEqual(['Segundo.', 'Terceiro.']);
    });

    it('also makes a second internal error wait', () => {
      service.notify(internalError('Erro interno.', 'trace-1'));
      service.notify(internalError('Erro interno.', 'trace-2'));
      expect(snackBar.openFromComponent).toHaveBeenCalledTimes(1);

      const first = dismissed;
      dismissed = new Subject();
      first.next();
      expect(snackBar.openFromComponent.mock.calls[1][1].data.traceId).toBe('trace-2');
    });
  });

  it('puts the support code next to the message of a loading area', () => {
    expect(service.inlineMessage(internalError())).toBe(
      'Erro interno. Código para o suporte: trace-1',
    );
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
