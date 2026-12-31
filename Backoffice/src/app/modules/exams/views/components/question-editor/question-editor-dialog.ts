import { Component, inject, signal } from '@angular/core';
import { QuestionEditorDialogData } from './question-editor-dialog-data';
import { ExamCategory } from '../../../models/exam-category';
import { Question, QuestionSupport } from '../../../models/question';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { MATERIAL_MODULES } from '../../../../../shared/imports/material.imports';
import { QuestionType } from '../../../models/question-type';
import { ContentEditor } from '../content-editor/content-editor';
import { FormsModule } from '@angular/forms';
import { sourceExamNotice } from '../../../models/source-exam';
import { ApiErrorService } from '../../../../../core/services/api-error.service';
import { ExamService } from '../../../services/exam.service';

@Component({
  imports: [...MATERIAL_MODULES, ContentEditor, FormsModule],
  selector: 'app-question-editor-dialog',
  styleUrl: './question-editor-dialog.css',
  templateUrl: './question-editor-dialog.html',
})
export class QuestionEditorDialog {
  private readonly dialogRef = inject(MatDialogRef<QuestionEditorDialog>);

  readonly data = inject<QuestionEditorDialogData>(MAT_DIALOG_DATA);

  readonly service = inject(ExamService);

  private readonly errors = inject(ApiErrorService);

  readonly QuestionType = QuestionType;

  readonly isSaving = signal(false);
  readonly error = signal<string | null>(null);
  /** A pessoa pediu para tirar a marcação de revisada; só vale ao salvar. */
  readonly removeReviewed = signal(false);

  question: Question;

  readonly sourceNotice: string | null;

  constructor() {
    this.question = this.cloneQuestion(this.data.question ?? null);
    this.sourceNotice = sourceExamNotice(this.question, this.data.exams ?? []);
  }

  get isEditing(): boolean {
    return !!this.question.questionId;
  }

  get dialogTitle(): string {
    return this.isEditing ? 'Editar questão' : 'Adicionar questão';
  }

  addChoice(): void {
    const nextOption = this.getNextOption();

    this.question.choices.push({
      option: nextOption,
      isCorrect: false,
      explanation: '',
      contentBlocks: [],
    });
  }

  removeChoice(index: number): void {
    this.question.choices.splice(index, 1);

    this.reorganizeOptions();
  }

  moveChoiceUp(index: number): void {
    if (index <= 0) {
      return;
    }

    const previous = this.question.choices[index - 1];

    this.question.choices[index - 1] = this.question.choices[index];

    this.question.choices[index] = previous;

    this.reorganizeOptions();
  }

  moveChoiceDown(index: number): void {
    if (index < 0 || index >= this.question.choices.length - 1) {
      return;
    }

    const next = this.question.choices[index + 1];

    this.question.choices[index + 1] = this.question.choices[index];

    this.question.choices[index] = next;

    this.reorganizeOptions();
  }

  addSubArea(): void {
    this.question.subAreas.push('');
  }

  removeSubArea(index: number): void {
    this.question.subAreas.splice(index, 1);
  }

  toggleSupport(support: QuestionSupport): void {
    const index = this.question.questionSupports.findIndex((s) => s.id === support.id);

    if (index >= 0) {
      this.question.questionSupports.splice(index, 1);
      return;
    }

    this.question.questionSupports.push(support);
  }

  isSupportSelected(support: QuestionSupport): boolean {
    return this.question.questionSupports.some((s) => s.id === support.id);
  }

  save(markAsReviewed = false): void {
    if (this.isSaving()) {
      return;
    }

    const reviewed = markAsReviewed ? true : this.removeReviewed() ? false : null;
    const { publicNoticeId, examId } = this.data;
    const request = this.isEditing
      ? this.service.updateQuestion(
          publicNoticeId,
          examId,
          this.question.questionId,
          this.question,
          reviewed,
        )
      : this.service.createQuestion(publicNoticeId, examId, this.question, reviewed);

    this.setSaving(true);
    this.error.set(null);
    request.subscribe({
      next: () => {
        this.dialogRef.close({
          ...this.question,
          isReviewed: reviewed ?? this.question.isReviewed,
        });
      },
      error: (error) => {
        this.setSaving(false);
        this.error.set(this.errors.message(error));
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

  private isValid(): boolean {
    if (this.question.questionNumber <= 0) {
      return false;
    }

    if (this.isHtmlEmpty(this.question.statement)) {
      return false;
    }

    return this.question.choices.every((choice) => !this.isHtmlEmpty(choice.explanation));
  }

  private isHtmlEmpty(html: string | null | undefined): boolean {
    if (!html) {
      return true;
    }

    const text = new DOMParser().parseFromString(html, 'text/html').body.textContent?.trim();

    return !text;
  }

  private getNextOption(): string {
    const index = this.question.choices.length;

    return String.fromCharCode(65 + index);
  }

  private reorganizeOptions(): void {
    this.question.choices.forEach((choice, index) => {
      choice.option = String.fromCharCode(65 + index);
    });
  }

  private cloneQuestion(question: Question | null): Question {
    if (!question) {
      return {
        questionId: '',
        publicNoticeId: this.data.publicNoticeId,
        examId: this.data.examId,
        sourceExamId: null,
        examCount: 0,
        publicNoticeNumber: '',
        year: new Date().getFullYear(),
        examinerOrganization: '',
        contractingOrganization: '',
        examCategory: ExamCategory.PublicServiceExam,
        phase: '',
        positions: [],
        area: '',
        educationLevel: '',
        publicNoticeFileUrl: '',
        examBookletUrl: '',
        answerKeyUrl: '',
        questionNumber: 1,
        mainArea: '',
        subAreas: [],
        questionType: QuestionType.MultipleChoice,
        statement: '',
        questionContents: [],
        choices: [
          {
            option: 'A',
            isCorrect: false,
            explanation: '',
            contentBlocks: [],
          },
          {
            option: 'B',
            isCorrect: false,
            explanation: '',
            contentBlocks: [],
          },
        ],
        questionSupports: [],
        isNullified: false,
        isPublished: false,
        indexNowStatus: null,
        createdAt: new Date().toISOString(),
      };
    }

    return structuredClone(question);
  }
}
