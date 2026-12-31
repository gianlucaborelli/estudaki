import { Component, inject } from '@angular/core';
import { MAT_DIALOG_DATA } from '@angular/material/dialog';
import { MATERIAL_MODULES } from '../../../../../shared/imports/material.imports';

export interface ConfirmDialogData {
  title: string;
  message: string;
  confirmLabel: string;
}

/** Confirmação simples: fecha com `true` ou `false`. */
@Component({
  imports: [...MATERIAL_MODULES],
  selector: 'app-confirm-dialog',
  templateUrl: './confirm-dialog.html',
})
export class ConfirmDialog {
  readonly data = inject<ConfirmDialogData>(MAT_DIALOG_DATA);
}
