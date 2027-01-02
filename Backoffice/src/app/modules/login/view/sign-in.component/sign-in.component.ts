import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { AuthService } from '../../auth.service';
import { ApiErrorService } from '../../../../core/services/api-error.service';
import { FieldErrorStateMatcher } from '../../../../shared/forms/field-error-state-matcher';
import { MATERIAL_MODULES } from '../../../../shared/imports/material.imports';

@Component({
  imports: [FormsModule, ...MATERIAL_MODULES],
  selector: 'app-sign-in.component',
  styleUrl: './sign-in.component.css',
  templateUrl: './sign-in.component.html',
})
export class SignInComponent {
  private readonly authService = inject(AuthService);
  private readonly errors = inject(ApiErrorService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  readonly errorMessage = signal<string | null>(null);
  readonly fieldErrors = signal<Record<string, string>>({});
  readonly isSubmitting = signal(false);

  readonly emailMatcher = new FieldErrorStateMatcher(() => !!this.fieldErrors()['email']);
  readonly passwordMatcher = new FieldErrorStateMatcher(() => !!this.fieldErrors()['password']);

  login(email: string, password: string): void {
    if (this.isSubmitting()) {
      return;
    }

    this.fieldErrors.set({});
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
        this.fieldErrors.set(this.errors.fieldErrors(error));
        const isOnFields = ['email', 'password'].some((field) => this.fieldErrors()[field]);
        this.errorMessage.set(isOnFields ? null : this.errors.inlineMessage(error));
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
