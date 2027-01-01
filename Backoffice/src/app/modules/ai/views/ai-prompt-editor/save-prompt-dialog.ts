import { Component, inject } from '@angular/core';
import { MAT_DIALOG_DATA } from '@angular/material/dialog';
import { MATERIAL_MODULES } from '../../../../shared/imports/material.imports';
import { TextDiffView } from '../components/text-diff-view/text-diff-view';

export interface SavePromptDialogData {
  before: string;
  after: string;
  /** O campo além do texto: a descrição de um prompt ou o título de um complemento. */
  otherField: 'a descrição' | 'o título';
  otherChanged: boolean;
  /** Complemento inativo: salvar não o coloca em uso. */
  inactive: boolean;
}

/** Diferenças em relação à versão em uso, antes de salvar: fecha com `true` ou `false`. */
@Component({
  imports: [TextDiffView, ...MATERIAL_MODULES],
  selector: 'app-save-prompt-dialog',
  templateUrl: './save-prompt-dialog.html',
})
export class SavePromptDialog {
  readonly data = inject<SavePromptDialogData>(MAT_DIALOG_DATA);
}
