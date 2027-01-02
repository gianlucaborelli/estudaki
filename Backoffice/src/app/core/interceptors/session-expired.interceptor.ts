import { isPlatformServer } from '@angular/common';
import { HttpInterceptorFn } from '@angular/common/http';
import { inject, Injector, PLATFORM_ID, Service } from '@angular/core';
import { MatDialog } from '@angular/material/dialog';
import { Router } from '@angular/router';
import { tap } from 'rxjs';
import { AuthService } from '../../modules/login/auth.service';
import { ApiErrorService } from '../services/api-error.service';

/** Aqui o 401 é uma resposta normal: a tela de login e a verificação da sessão já o tratam. */
const IGNORED_URLS = ['/api/identity/login', '/api/identity/me'];

/** Leva ao login quando a sessão acaba no meio do uso, uma vez só por expiração. */
@Service()
export class SessionExpiration {
  private readonly auth = inject(AuthService);
  private readonly dialog = inject(MatDialog);
  private readonly errors = inject(ApiErrorService);
  private readonly router = inject(Router);

  private isRedirecting = false;

  handle(message: string): void {
    const url = this.router.url;
    if (this.isRedirecting || url.startsWith('/login')) {
      return;
    }

    this.isRedirecting = true;
    this.auth.clearSession();
    this.dialog.closeAll();
    this.errors.announce(message);
    // A navegação pode ser cancelada (alterações não salvas): a próxima falha tenta de novo.
    void this.router
      .navigate(['/login'], { queryParams: url === '/' ? {} : { returnUrl: url } })
      .finally(() => (this.isRedirecting = false));
  }
}

export const sessionExpiredInterceptor: HttpInterceptorFn = (req, next) => {
  if (
    isPlatformServer(inject(PLATFORM_ID)) ||
    IGNORED_URLS.some((url) => req.url.toLowerCase().endsWith(url))
  ) {
    return next(req);
  }

  const injector = inject(Injector);
  return next(req).pipe(
    tap({
      error: (error: unknown) => {
        const errors = injector.get(ApiErrorService);
        if (errors.code(error) === 'auth.required') {
          injector.get(SessionExpiration).handle(errors.message(error));
        }
      },
    }),
  );
};
