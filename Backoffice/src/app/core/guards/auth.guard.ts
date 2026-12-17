import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from '../../modules/login/auth.service';
import { map } from 'rxjs';

export const authGuard: CanActivateFn = (route, state) => {
  const authService = inject(AuthService);
  const router = inject(Router);

  return authService.checkAuth().pipe(
    map((isAuthenticated) => {
      if (isAuthenticated) {
        return true;
      }

      return router.createUrlTree(['/login'], {
        queryParams: state.url && state.url !== '/' ? { returnUrl: state.url } : undefined,
      });
    })
  );
};

export const guestGuard: CanActivateFn = () => {
  const authService = inject(AuthService);
  const router = inject(Router);

  return authService.checkAuth().pipe(
    map((isAuthenticated) => {
      if (!isAuthenticated) {
        return true;
      }

      return router.createUrlTree(['/']);
    })
  );
};

export const backofficeGuard: CanActivateFn = () => {
  const authService = inject(AuthService);
  const router = inject(Router);

  return authService.checkAuth().pipe(
    map((isAuthenticated) => {
      const roles = authService.currentUser()?.roles ?? [];
      return isAuthenticated && roles.some((role) => role === 'Admin' || role === 'Backoffice')
        ? true
        : router.createUrlTree(['/']);
    })
  );
};
