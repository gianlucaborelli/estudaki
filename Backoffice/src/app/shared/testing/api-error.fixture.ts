import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { MatSnackBar } from '@angular/material/snack-bar';
import { vi } from 'vitest';

/** Erro como a API responde, com o texto pronto em `detail`. */
export function apiError(
  code: string,
  detail: string,
  { status = 409, ...extra }: { status?: number; [key: string]: unknown } = {},
): HttpErrorResponse {
  return new HttpErrorResponse({
    status,
    error: { title: 'English title', status, code, detail, traceId: 'trace-1', ...extra },
  });
}

export function validationError(errors: Record<string, string[]>): HttpErrorResponse {
  return apiError('validation.failed', 'Há campos inválidos.', { status: 400, errors });
}

/** Troca a abertura do snackbar por um espião; devolve as mensagens mostradas. */
export function snackbarMessages(): () => string[] {
  const open = vi.spyOn(TestBed.inject(MatSnackBar), 'open').mockReturnValue(null!);
  return () => open.mock.calls.map(([message]) => message);
}
