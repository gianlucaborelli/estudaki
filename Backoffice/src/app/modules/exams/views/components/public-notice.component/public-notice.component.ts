import { Component, Input, inject, output, signal } from '@angular/core';
import { MatDialog } from '@angular/material/dialog';
import { MATERIAL_MODULES } from '../../../../../shared/imports/material.imports';
import { PublicNotice } from '../../../models/publicNotice';
import { Exam } from '../../../models/exam';
import { ExamCategoryPipe } from '../../../../../shared/pipes/exam-category.pipe';
import { EducationLevelPipe } from '../../../../../shared/pipes/education-level.pipe';
import { ExamService } from '../../../services/exam.service';

@Component({
  imports: [...MATERIAL_MODULES],
  template: `
    <h2 mat-dialog-title>Publicar edital</h2>
    <mat-dialog-content>
      Confirmar a publicação do edital e o envio de suas questões ao IndexNow?
      As questões são publicadas imediatamente e o aviso ao IndexNow é enviado em seguida.
    </mat-dialog-content>
    <mat-dialog-actions align="end">
      <button mat-button type="button" [mat-dialog-close]="false">Cancelar</button>
      <button mat-flat-button type="button" [mat-dialog-close]="true">Publicar</button>
    </mat-dialog-actions>
  `,
})
export class PublishPublicNoticeDialog {}

@Component({
  imports: [
    ...MATERIAL_MODULES,
    ExamCategoryPipe,
    EducationLevelPipe
  ],
  selector: 'app-public-notice',
  styleUrl: './public-notice.component.css',
  templateUrl: './public-notice.component.html',
})
export class PublicNoticeComponent {
  private readonly dialog = inject(MatDialog);
  private readonly examService = inject(ExamService);

  @Input()
  publicNotice: PublicNotice | null = null;
  selectedExam = output<Exam>();
  examSelected = signal<Exam | null>(null);
  isPublishing = signal(false);
  publicationMessage = signal<string | null>(null);

  openEditPublicNoticeDialog() { }

  onSelectedExamChanged(exam: Exam): void {
    this.selectedExam.emit(exam);
  }

  openUploadImagesDialog() { }

  attachNotice() { }

  reviewQuestionsWithAI() { }

  publishPublicNotice(): void {
    const notice = this.publicNotice;
    if (!notice || this.isPublishing()) return;

    this.dialog.open(PublishPublicNoticeDialog, { maxWidth: '95vw' })
      .afterClosed().subscribe(confirmed => {
        if (confirmed !== true) return;

        this.isPublishing.set(true);
        this.publicationMessage.set(null);
        this.examService.publishPublicNotice(notice.id).subscribe({
          next: ({ questionCount, indexNowQueued }) => {
            notice.isPublished = true;
            this.isPublishing.set(false);
            this.publicationMessage.set(
              indexNowQueued
                ? `Edital publicado com ${questionCount} questões publicadas. O aviso ao IndexNow está em andamento.`
                : `Edital publicado com ${questionCount} questões publicadas, mas o aviso ao IndexNow não foi enfileirado. Reenvie as questões pela lista do edital.`
            );
          },
          error: error => {
            this.isPublishing.set(false);
            this.publicationMessage.set('Não foi possível solicitar a publicação. Tente novamente.');
            console.error(error);
          }
        });
      });
  }
}
