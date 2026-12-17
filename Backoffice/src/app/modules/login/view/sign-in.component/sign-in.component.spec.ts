import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpErrorResponse } from '@angular/common/http';
import { ActivatedRoute, convertToParamMap, Router } from '@angular/router';
import { of, throwError } from 'rxjs';
import { AuthService } from '../../auth.service';
import { SignInComponent } from './sign-in.component';

describe('SignInComponent', () => {
  let component: SignInComponent;
  let fixture: ComponentFixture<SignInComponent>;
  let authService: { login: ReturnType<typeof vi.fn> };
  let router: { navigateByUrl: ReturnType<typeof vi.fn> };

  async function createComponent(returnUrl?: string): Promise<void> {
    await TestBed.configureTestingModule({
      imports: [SignInComponent],
      providers: [
        { provide: AuthService, useValue: authService },
        { provide: Router, useValue: router },
        {
          provide: ActivatedRoute,
          useValue: {
            snapshot: { queryParamMap: convertToParamMap(returnUrl ? { returnUrl } : {}) },
          },
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(SignInComponent);
    component = fixture.componentInstance;
    await fixture.whenStable();
  }

  function failWith(status: number): void {
    authService.login.mockReturnValue(
      throwError(() => new HttpErrorResponse({ status, url: '/api/identity/login' })),
    );
  }

  function shownText(): string {
    fixture.detectChanges();
    return (fixture.nativeElement as HTMLElement).textContent ?? '';
  }

  beforeEach(() => {
    authService = { login: vi.fn().mockReturnValue(of({})) };
    router = { navigateByUrl: vi.fn() };
  });

  it('should create', async () => {
    await createComponent();
    expect(component).toBeTruthy();
  });

  // Issue #19 (A3): a wrong password used to send the user back to the form in silence.
  it('shows "E-mail ou senha inválidos" when the API answers 401', async () => {
    failWith(401);
    await createComponent();

    component.login('admin@example.com', 'wrong-password');

    expect(component.errorMessage()).toBe('E-mail ou senha inválidos.');
    expect(shownText()).toContain('E-mail ou senha inválidos.');
    expect(router.navigateByUrl).not.toHaveBeenCalled();
  });

  it('tells the user the account is locked when the API answers 423', async () => {
    failWith(423);
    await createComponent();

    component.login('admin@example.com', 'wrong-password');

    expect(component.errorMessage()).toBe(
      'Conta bloqueada por excesso de tentativas. Tente novamente em 30 minutos.',
    );
  });

  it('asks the user to wait when the API answers 429', async () => {
    failWith(429);
    await createComponent();

    component.login('admin@example.com', 'any-password');

    expect(component.errorMessage()).toBe(
      'Muitas tentativas em pouco tempo. Aguarde um minuto e tente novamente.',
    );
  });

  it('shows a generic message when the API is unreachable', async () => {
    failWith(0);
    await createComponent();

    component.login('admin@example.com', 'any-password');

    expect(component.errorMessage()).toBe(
      'Não foi possível entrar agora. Tente novamente em instantes.',
    );
  });

  it('asks for e-mail and password before calling the API', async () => {
    await createComponent();

    component.login('', '');

    expect(component.errorMessage()).toBe('Informe e-mail e senha.');
    expect(authService.login).not.toHaveBeenCalled();
  });

  // Issue #19 (K3): the guard sends ?returnUrl=..., the login page ignored it.
  it('returns to the page the user tried to open', async () => {
    await createComponent('/exams/6760f0b5c8a1d2e3f4a5b6c7');

    component.login('admin@example.com', 'right-password');

    expect(router.navigateByUrl).toHaveBeenCalledWith('/exams/6760f0b5c8a1d2e3f4a5b6c7');
  });

  it.each(['https://evil.example/phish', '//evil.example', '/\\evil.example'])(
    'ignores a returnUrl outside the backoffice (%s)',
    async (returnUrl) => {
      await createComponent(returnUrl);

      component.login('admin@example.com', 'right-password');

      expect(router.navigateByUrl).toHaveBeenCalledWith('/');
    },
  );
});
