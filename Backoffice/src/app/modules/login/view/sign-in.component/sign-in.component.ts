import { Component, inject, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { ActivatedRoute, Router } from '@angular/router';
import { AuthService } from '../../auth.service';
import { MATERIAL_MODULES } from '../../../../shared/imports/material.imports';

const LOGIN_ERROR_MESSAGES: Record<number, string> = {
  400: 'Informe um e-mail válido e a senha.',
  401: 'E-mail ou senha inválidos.',
  403: 'Esta conta ainda não foi confirmada.',
  423: 'Conta bloqueada por excesso de tentativas. Tente novamente em 30 minutos.',
  429: 'Muitas tentativas em pouco tempo. Aguarde um minuto e tente novamente.',
};

const GENERIC_LOGIN_ERROR = 'Não foi possível entrar agora. Tente novamente em instantes.';

@Component({
  imports: [...MATERIAL_MODULES],
  selector: 'app-sign-in.component',
  styleUrl: './sign-in.component.css',
  templateUrl: './sign-in.component.html',
})
export class SignInComponent {
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  readonly errorMessage = signal<string | null>(null);
  readonly isSubmitting = signal(false);

  login(email: string, password: string): void {
    if (this.isSubmitting()) {
      return;
    }

    if (!email.trim() || !password) {
      this.errorMessage.set('Informe e-mail e senha.');
      return;
    }

    this.errorMessage.set(null);
    this.isSubmitting.set(true);

    this.authService.login(email.trim(), password).subscribe({
      next: () => {
        this.isSubmitting.set(false);
        this.router.navigateByUrl(this.safeReturnUrl());
      },
      error: (error: unknown) => {
        this.isSubmitting.set(false);
        const status = error instanceof HttpErrorResponse ? error.status : 0;
        this.errorMessage.set(LOGIN_ERROR_MESSAGES[status] ?? GENERIC_LOGIN_ERROR);
      },
    });
  }

  /**
   * Only paths inside the backoffice are accepted, so a crafted link cannot send the
   * user to another site after login (open redirect).
   */
  private safeReturnUrl(): string {
    const returnUrl = this.route.snapshot.queryParamMap.get('returnUrl');
    const isInternalPath =
      !!returnUrl &&
      returnUrl.startsWith('/') &&
      !returnUrl.startsWith('//') &&
      !returnUrl.startsWith('/\\');

    return isInternalPath ? returnUrl : '/';
  }
}
