import { CommonModule } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { Observable } from 'rxjs';
import { ApiErrorService } from '../../../../../core/services/api-error.service';
import { MATERIAL_MODULES } from '../../../../../shared/imports/material.imports';
import { QuestionSupport } from '../../../models/question';
import { ContentEditor } from '../content-editor/content-editor';
import { QuestionSupportEditorDialogData } from './question-support-editor-dialog-data';
import { ExamService } from '../../../services/exam.service';

/** O conteúdo, na criação e na edição. */
const CONTENT_FIELDS = ['questionSupportDto.content', 'questionSupport.content'];

@Component({
  imports: [CommonModule, ...MATERIAL_MODULES, ContentEditor],
  selector: 'app-question-support-editor-dialog',
  styleUrl: './question-support-editor-dialog.css',
  templateUrl: './question-support-editor-dialog.html',
})
export class QuestionSupportEditorDialog {
  private readonly dialogRef = inject(MatDialogRef<QuestionSupportEditorDialog>);

  readonly data = inject<QuestionSupportEditorDialogData>(MAT_DIALOG_DATA);

  service = inject(ExamService);

  private readonly errors = inject(ApiErrorService);

  readonly isSaving = signal(false);
  readonly contentError = signal<string | null>(null);

  questionSupport: QuestionSupport;

  constructor() {
    this.questionSupport = this.cloneQuestionSupport(this.data.questionSupport);
  }

  get isEditing(): boolean {
    return !!this.data.questionSupport;
  }

  get dialogTitle(): string {
    return this.isEditing ? 'Editar suporte de questão' : 'Adicionar suporte de questão';
  }

  save(): void {
    if (this.isSaving()) {
      return;
    }

    const noticeId = this.data.publicNotice.id;
    const request: Observable<unknown> = this.isEditing
      ? this.service.updateQuestionSupport(noticeId, this.questionSupport)
      : this.service.createQuestionSupport(noticeId, this.questionSupport);

    this.setSaving(true);
    this.contentError.set(null);
    request.subscribe({
      next: () => this.dialogRef.close(this.questionSupport),
      error: (error) => {
        this.setSaving(false);
        const fields = this.errors.fieldErrors(error);
        const field = CONTENT_FIELDS.find((name) => fields[name]);
        this.contentError.set(field ? fields[field] : null);
        this.errors.notify(error, CONTENT_FIELDS);
      },
    });
  }

  /** Fechar no meio do salvamento deixaria a lista sem a mudança. */
  private setSaving(isSaving: boolean): void {
    this.isSaving.set(isSaving);
    this.dialogRef.disableClose = isSaving;
  }

  cancel(): void {
    this.dialogRef.close();
  }

  private cloneQuestionSupport(questionSupport?: QuestionSupport): QuestionSupport {
    if (questionSupport) {
      return {
        ...structuredClone(questionSupport),
        publicNoticeId: this.data.publicNotice.id,
      };
    }

    return {
      id: '',
      content: '',
      publicNoticeId: this.data.publicNotice.id,
    };
  }
}
