import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpErrorResponse } from '@angular/common/http';
import { ActivatedRoute, convertToParamMap, Router } from '@angular/router';
import { of, throwError } from 'rxjs';
import { GENERIC_ERROR_MESSAGE } from '../../../../core/services/api-error.service';
import { apiError, validationError } from '../../../../shared/testing/api-error.fixture';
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

  function failWith(error: HttpErrorResponse): void {
    authService.login.mockReturnValue(throwError(() => error));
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
  it.each([
    [401, 'auth.invalid_credentials', 'E-mail ou senha inválidos.'],
    [423, 'auth.locked_out', 'Conta bloqueada. Tente em 30 minutos.'],
    [429, 'rate_limit.exceeded', 'Aguarde um minuto.'],
  ])('shows the API message for %i', async (status, code, message) => {
    failWith(apiError(code, message, { status }));
    await createComponent();

    component.login('admin@example.com', 'wrong-password');

    expect(component.errorMessage()).toBe(message);
    expect(shownText()).toContain(message);
    expect(router.navigateByUrl).not.toHaveBeenCalled();
    expect(component.isSubmitting()).toBe(false);
  });

  it('highlights the refused fields and clears them on the next try', async () => {
    failWith(validationError({ email: ['E-mail inválido.'], password: ['Senha vazia.'] }));
    await createComponent();

    component.login('admin', 'x');

    shownText();
    const errors = () =>
      Array.from((fixture.nativeElement as HTMLElement).querySelectorAll('mat-error')).map(
        (error) => error.textContent,
      );
    expect(errors()).toEqual(['E-mail inválido.', 'Senha vazia.']);
    expect(component.errorMessage()).toBeNull();

    authService.login.mockReturnValue(of({}));
    component.login('admin@example.com', 'right-password');
    expect(component.fieldErrors()).toEqual({});
  });

  it('shows a generic message when the API is unreachable', async () => {
    vi.spyOn(console, 'error').mockImplementation(() => undefined);
    failWith(new HttpErrorResponse({ status: 0 }));
    await createComponent();

    component.login('admin@example.com', 'any-password');

    expect(component.errorMessage()).toBe(GENERIC_ERROR_MESSAGE);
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
