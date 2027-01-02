import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { PLATFORM_ID } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { Router } from '@angular/router';
import { AuthService } from '../../modules/login/auth.service';
import { snackbarMessages } from '../../shared/testing/api-error.fixture';
import { sessionExpiredInterceptor } from './session-expired.interceptor';

const MESSAGE = 'Sua sessão expirou. Entre de novo.';

describe('sessionExpiredInterceptor', () => {
  const dialog = { closeAll: vi.fn() };
  const auth = { clearSession: vi.fn() };
  let router: { url: string; navigate: ReturnType<typeof vi.fn> };
  let finishNavigation: (done: boolean) => void;
  let messages: () => string[];

  function create(platform = 'browser') {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([sessionExpiredInterceptor])),
        provideHttpClientTesting(),
        { provide: PLATFORM_ID, useValue: platform },
        { provide: MatDialog, useValue: dialog },
        { provide: AuthService, useValue: auth },
        { provide: Router, useValue: router },
      ],
    });
    messages = snackbarMessages();
  }

  function fail(url = '/api/exams', code = 'auth.required', status = 401) {
    const failed = vi.fn();
    TestBed.inject(HttpClient).get(url).subscribe({ error: failed });
    TestBed.inject(HttpTestingController)
      .expectOne(url)
      .flush({ code, detail: MESSAGE, title: 'x' }, { status, statusText: 'Error' });
    // A tela ainda recebe o erro, para reabilitar os botões.
    expect(failed).toHaveBeenCalledTimes(1);
  }

  beforeEach(() => {
    vi.clearAllMocks();
    router = {
      url: '/exams/1?page=2',
      navigate: vi.fn(() => new Promise<boolean>((resolve) => (finishNavigation = resolve))),
    };
  });

  afterEach(() => vi.restoreAllMocks());

  it('clears the user, closes the dialogs, warns and goes to the login', () => {
    create();
    fail();

    expect(auth.clearSession).toHaveBeenCalledTimes(1);
    expect(dialog.closeAll).toHaveBeenCalledTimes(1);
    expect(messages()).toEqual([MESSAGE]);
    expect(router.navigate).toHaveBeenCalledWith(['/login'], {
      queryParams: { returnUrl: '/exams/1?page=2' },
    });
  });

  it('warns once for several failures, and again after the navigation, even if cancelled', async () => {
    create();
    fail();
    fail('/api/other');
    expect(messages()).toHaveLength(1);

    finishNavigation(false);
    await new Promise((resolve) => setTimeout(resolve));
    fail();
    expect(messages()).toHaveLength(2);
  });

  it.each([
    ['the login', '/api/identity/login', 'auth.required', 401],
    ['the session check', '/api/identity/me', 'auth.required', 401],
    ['another 401', '/api/exams', 'auth.invalid_credentials', 401],
    ['a missing permission', '/api/exams', 'auth.forbidden', 403],
  ])('ignores %s', (_, url, code, status) => {
    create();
    fail(url, code, status);
    expect(router.navigate).not.toHaveBeenCalled();
    expect(messages()).toEqual([]);
  });

  it('does nothing when the login page is already open', () => {
    router.url = '/login?returnUrl=%2Fexams';
    create();
    fail();
    expect(router.navigate).not.toHaveBeenCalled();
  });

  it('does nothing on the server', () => {
    create('server');
    fail();
    expect(auth.clearSession).not.toHaveBeenCalled();
    expect(router.navigate).not.toHaveBeenCalled();
  });
});
