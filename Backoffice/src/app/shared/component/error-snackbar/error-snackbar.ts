import { Clipboard } from '@angular/cdk/clipboard';
import { Component, ElementRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import {
  MAT_SNACK_BAR_DATA,
  MatSnackBarAction,
  MatSnackBarActions,
  MatSnackBarLabel,
  MatSnackBarRef,
} from '@angular/material/snack-bar';

export interface ErrorSnackbarData {
  message: string;
  traceId: string;
}

/** Aviso de erro interno, com o código que o suporte usa para achar o erro nos logs. */
@Component({
  imports: [MatButtonModule, MatSnackBarAction, MatSnackBarActions, MatSnackBarLabel],
  selector: 'app-error-snackbar',
  styleUrl: './error-snackbar.css',
  template: `
    <div matSnackBarLabel>
      {{ data.message }}
      <span class="code">Código para o suporte: {{ data.traceId }}</span>
    </div>
    <div matSnackBarActions>
      <button mat-button matSnackBarAction type="button" (click)="copy()">
        {{ copied() ? 'Código copiado' : 'Copiar código' }}
      </button>
      <button mat-button matSnackBarAction type="button" (click)="close()">Fechar</button>
    </div>
  `,
})
export class ErrorSnackbar {
  private readonly clipboard = inject(Clipboard);
  private readonly snackBarRef = inject<MatSnackBarRef<ErrorSnackbar>>(MatSnackBarRef);

  private readonly element = inject<ElementRef<HTMLElement>>(ElementRef);

  readonly data = inject<ErrorSnackbarData>(MAT_SNACK_BAR_DATA);
  readonly copied = signal(false);

  constructor() {
    // Um diálogo aberto depois cobriria o aviso, e não haveria como fechá-lo.
    inject(MatDialog)
      .afterOpened.pipe(takeUntilDestroyed())
      .subscribe(() => this.bringToFront());
  }

  copy(): void {
    this.copied.set(this.clipboard.copy(this.data.traceId));
  }

  close(): void {
    this.snackBarRef.dismiss();
  }

  /** As camadas do CDK são popovers, empilhados na ordem em que são mostrados. */
  private bringToFront(): void {
    const layer = this.element.nativeElement.closest<HTMLElement>('[popover]');
    layer?.hidePopover();
    layer?.showPopover();
  }
}
