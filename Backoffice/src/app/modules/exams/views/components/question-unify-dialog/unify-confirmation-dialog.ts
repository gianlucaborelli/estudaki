import { Component, inject } from '@angular/core';
import { MAT_DIALOG_DATA } from '@angular/material/dialog';
import { MATERIAL_MODULES } from '../../../../../shared/imports/material.imports';

export interface UnifyConfirmationData {
  /** Provas e números da versão mantida. */
  kept: string[];
  /** Provas e números que a mantida passa a ter. */
  received: string[];
  removedCount: number;
  /** Questões publicadas que serão excluídas (provas e números de cada uma). */
  published: string[];
}

/** Confirmação da unificação de um grupo; fecha com `true` quando a pessoa confirma. */
@Component({
  imports: [...MATERIAL_MODULES],
  selector: 'app-unify-confirmation-dialog',
  template: `
    <h2 mat-dialog-title>Unificar questões</h2>
    <mat-dialog-content>
      <p>
        <strong>Versão mantida:</strong> {{ data.kept.join('; ') }}. O texto e a ordem das
        alternativas dela não mudam.
      </p>
      <p><strong>Ela também passa a valer para:</strong></p>
      <ul>
        @for (exam of data.received; track $index) {
          <li>{{ exam }}</li>
        }
      </ul>
      <p>
        {{ data.removedCount }}
        {{ data.removedCount === 1 ? 'questão será excluída' : 'questões serão excluídas' }}. Esta
        ação não pode ser desfeita.
      </p>
      @if (data.published.length > 0) {
        <div class="published" role="alert">
          <p>
            <strong>Atenção: há questões publicadas entre as excluídas.</strong> A URL delas deixará
            de existir:
          </p>
          <ul>
            @for (question of data.published; track $index) {
              <li>{{ question }}</li>
            }
          </ul>
        </div>
      }
    </mat-dialog-content>
    <mat-dialog-actions align="end">
      <button mat-button type="button" [mat-dialog-close]="false">Cancelar</button>
      <button mat-flat-button type="button" [mat-dialog-close]="true">
        {{ data.published.length > 0 ? 'Unificar e excluir publicadas' : 'Unificar' }}
      </button>
    </mat-dialog-actions>
  `,
  styles: `
    .published {
      padding: 4px 16px;
      border: 1px solid #c77700;
      border-radius: 8px;
    }
  `,
})
export class UnifyConfirmationDialog {
  readonly data = inject<UnifyConfirmationData>(MAT_DIALOG_DATA);
}
