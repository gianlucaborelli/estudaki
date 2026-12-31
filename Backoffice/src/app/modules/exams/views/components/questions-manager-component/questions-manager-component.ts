import {
  Component,
  inject,
  Input,
  OnChanges,
  SimpleChanges,
  signal,
  ViewChild,
} from '@angular/core';
import { MATERIAL_MODULES } from '../../../../../shared/imports/material.imports';
import { PublicNotice } from '../../../models/publicNotice';
import { EducationLevelPipe } from '../../../../../shared/pipes/education-level.pipe';
import { QuestionTypePipe } from '../../../../../shared/pipes/question-type.pipe';
import { Exam } from '../../../models/exam';
import { Question, QuestionSupport } from '../../../models/question';
import { sourceExamNotice } from '../../../models/source-exam';
import { ExamService } from '../../../services/exam.service';
import { QuestionRender } from '../../../../../shared/component/question-render/question-render';
import { QuestionEditorDialog } from '../question-editor/question-editor-dialog';
import { QuestionSupportEditorDialog } from '../question-support-editor/question-support-editor-dialog';
import { MatDialog } from '@angular/material/dialog';
import { ContentRender } from '../../../../../shared/component/content-render/content-render';
import { MatPaginator } from '@angular/material/paginator';
import { MatSort } from '@angular/material/sort';
import { ImagePickerDialog } from '../image-picker-dialog/image-picker-dialog';
import { HttpErrorResponse } from '@angular/common/http';
import type { QuestionReviewDialogData } from '../question-review-dialog/question-review-dialog-data';

/** Mensagens exibidas ao reenviar uma questão ao IndexNow, pelo status HTTP da resposta. */
const RESUBMIT_ERROR_MESSAGES: Record<number, string> = {
  404: 'Questão não encontrada.',
  409: 'Esta questão não precisa ser reenviada: o edital não está publicado ou o IndexNow já confirmou.',
  503: 'A fila do IndexNow está indisponível. A questão foi publicada; tente reenviar mais tarde.',
};
const GENERIC_RESUBMIT_ERROR = 'Não foi possível reenviar a questão ao IndexNow.';

@Component({
  imports: [
    ...MATERIAL_MODULES,
    EducationLevelPipe,
    QuestionTypePipe,
    QuestionRender,
    ContentRender,
  ],
  selector: 'app-questions-manager-component',
  styleUrl: './questions-manager-component.css',
  templateUrl: './questions-manager-component.html',
})
export class QuestionsManagerComponent implements OnChanges {
  examService = inject(ExamService);

  @Input()
  publicNotice: PublicNotice | null = null;
  selectedExam: Exam | null = null;

  questionSupportDataSource = signal<QuestionSupport[]>([]);
  selectedQuestionSupport: QuestionSupport | null = null;

  imageDataSource = signal<string[]>([]);
  selectedImage: string | null = null;

  questionDataSource = signal<Question[]>([]);
  readonly selectedQuestion = signal<Question | null>(null);

  private readonly dialog = inject(MatDialog);

  readonly isLoading = signal(false);
  isResubmitting = signal(false);
  indexNowMessage = signal<string | null>(null);

  questionDisplayedColumns = [
    'QuestionNumber',
    'ChoicesCount',
    'CorrectChoicesCount',
    'Published',
    'Reviewed',
  ];

  questionSupportDisplayedColumns = ['id', 'contentsCount'];

  private questionPaginatorRef?: MatPaginator;
  private questionSortRef?: MatSort;
  private supportPaginatorRef?: MatPaginator;
  private supportSortRef?: MatSort;

  @ViewChild('questionPaginator') set questionPaginator(paginator: MatPaginator | undefined) {
    this.questionPaginatorRef = paginator;

    if (paginator) {
      paginator.page.subscribe(() => this.loadQuestions());
    }
  }

  @ViewChild('questionSort') set questionSort(sort: MatSort | undefined) {
    this.questionSortRef = sort;

    if (sort) {
      sort.sortChange.subscribe(() => {
        this.questionPaginatorRef?.firstPage();
        this.loadQuestions();
      });
    }
  }

  @ViewChild('supportPaginator') set supportPaginator(paginator: MatPaginator | undefined) {
    this.supportPaginatorRef = paginator;

    if (paginator) {
      paginator.page.subscribe(() => this.loadSupports());

      if (this.publicNotice) {
        this.loadSupports();
      }
    }
  }

  @ViewChild('supportSort') set supportSort(sort: MatSort | undefined) {
    this.supportSortRef = sort;

    if (sort) {
      sort.sortChange.subscribe(() => {
        this.supportPaginatorRef?.firstPage();
        this.loadSupports();
      });
    }
  }

  ngOnChanges(changes: SimpleChanges) {
    if (changes['publicNotice'] && this.publicNotice) {
      this.loadImages(this.publicNotice.id);

      if (this.supportPaginatorRef) {
        this.supportPaginatorRef.firstPage();
        this.loadSupports();
      }
    }
  }

  onExamSelected(exam: Exam): void {
    this.selectedExam = exam;
    if (this.publicNotice && this.selectedExam) {
      this.questionPaginatorRef?.firstPage();
      this.loadQuestions();
    }
  }

  /** As questões mudaram fora desta tela (unificação): a selecionada pode não existir mais. */
  onQuestionsChanged(): void {
    this.selectedQuestion.set(null);
    this.indexNowMessage.set(null);
    this.loadQuestions();
  }

  /** Prova de origem da questão selecionada, referência da ordem das alternativas. */
  sourceNotice(): string | null {
    const question = this.selectedQuestion();
    return question ? sourceExamNotice(question, this.publicNotice?.exams ?? []) : null;
  }

  loadQuestions(): void {
    if (!this.publicNotice || !this.selectedExam) {
      return;
    }

    const pageNumber = (this.questionPaginatorRef?.pageIndex ?? 0) + 1;
    const pageSize = this.questionPaginatorRef?.pageSize ?? 20;
    const sortColumn = this.questionSortRef?.active || undefined;
    const sortDirection = this.questionSortRef?.direction || undefined;

    this.isLoading.set(true);

    this.examService
      .getQuestionsByExamId(
        this.publicNotice.id,
        this.selectedExam.id,
        pageNumber,
        pageSize,
        sortColumn,
        sortDirection,
      )
      .subscribe({
        next: (result) => {
          this.questionDataSource.set(result.items);
          // A seleção acompanha a versão recarregada, se ela estiver nesta página.
          this.selectedQuestion.update(
            (selected) =>
              result.items.find((item) => item.questionId === selected?.questionId) ?? selected,
          );

          if (this.questionPaginatorRef) {
            this.questionPaginatorRef.length = result.totalItems;
          }

          this.isLoading.set(false);
        },
      });
  }

  loadSupports(): void {
    if (!this.publicNotice) {
      return;
    }

    const pageNumber = (this.supportPaginatorRef?.pageIndex ?? 0) + 1;
    const pageSize = this.supportPaginatorRef?.pageSize ?? 20;
    const sortColumn = this.supportSortRef?.active || undefined;
    const sortDirection = this.supportSortRef?.direction || undefined;

    this.examService
      .getQuestionSupportByPublicNoticeIdPaged(
        this.publicNotice.id,
        pageNumber,
        pageSize,
        sortColumn,
        sortDirection,
      )
      .subscribe({
        next: (result) => {
          this.questionSupportDataSource.set(result.items);

          if (this.supportPaginatorRef) {
            this.supportPaginatorRef.length = result.totalItems;
          }
        },
      });
  }

  private loadImages(publicNoticeId: string) {
    this.examService.getImagesByPublicNoticeId(publicNoticeId).subscribe({
      next: (images) => {
        this.imageDataSource.set(images);
      },
    });
  }

  deleteQuestionSupport() {
    // Not implemented yet: the button exists but the action is pending.
  }

  openQuestionSupportEditorModal(isEditorMode: boolean): void {
    if (!this.publicNotice) {
      return;
    }

    const questionSupport = isEditorMode ? this.selectedQuestionSupport : undefined;

    const dialogRef = this.dialog.open(QuestionSupportEditorDialog, {
      width: '1200px',
      maxWidth: '95vw',
      height: '85vh',
      maxHeight: '95vh',
      autoFocus: false,
      data: {
        publicNotice: this.publicNotice,
        questionSupport,
      },
    });

    dialogRef.afterClosed().subscribe((result?: QuestionSupport) => {
      if (!result) {
        return;
      }
      this.loadSupports();
      this.selectedQuestionSupport = result;
    });
  }

  onQuestionSupportRowClick(support: QuestionSupport): void {
    this.selectedQuestionSupport = support;
  }

  deleteQuestion() {
    // Not implemented yet: the button exists but the action is pending.
  }

  openQuestionEditorModal(question: Question | null): void {
    const dialogRef = this.dialog.open(QuestionEditorDialog, {
      width: '1200px',
      maxWidth: '95vw',
      maxHeight: '95vh',
      autoFocus: false,

      data: {
        question,
        availableQuestionSupports: this.questionSupportDataSource(),
        examId: this.selectedExam?.id,
        publicNoticeId: this.publicNotice?.id,
        exams: this.publicNotice?.exams ?? [],
      },
    });

    dialogRef.afterClosed().subscribe((result?: Question) => {
      if (!result) {
        return;
      }

      // A questão recém-criada volta sem id: selecionada, seria criada de novo ao editar.
      this.selectedQuestion.set(result.questionId ? result : null);
      this.loadQuestions();
    });
  }

  /**
   * Abre o modal da revisão por IA do edital (opcionalmente já na questão selecionada). O modal é
   * carregado sob demanda, fora do bundle inicial.
   */
  async openReviewDialog(question: Question | null = null): Promise<void> {
    if (!this.publicNotice) {
      return;
    }

    const questionNumbers = Object.fromEntries(
      this.questionDataSource().map((item) => [item.questionId, item.questionNumber]),
    );
    const data: QuestionReviewDialogData = {
      publicNoticeId: this.publicNotice.id,
      questionNumbers,
      selectedQuestionId: question?.questionId ?? null,
    };

    const { QuestionReviewDialog } =
      await import('../question-review-dialog/question-review-dialog');
    this.dialog
      .open(QuestionReviewDialog, {
        width: '1200px',
        maxWidth: '95vw',
        maxHeight: '95vh',
        autoFocus: false,
        data,
      })
      .afterClosed()
      .subscribe(() => this.loadQuestions());
  }

  openAddExistingQuestionIntoExamModal() {
    // Not implemented yet: the button exists but the action is pending.
  }

  onQuestionRowClick(question: Question) {
    this.selectedQuestion.set(question);
    this.indexNowMessage.set(null);
  }

  /** Edital publicado e questão ainda não publicada ou sem aviso confirmado pelo IndexNow. */
  canResubmitToIndexNow(): boolean {
    const question = this.selectedQuestion();
    return (
      !!this.publicNotice?.isPublished &&
      !!question &&
      (!question.isPublished || question.indexNowStatus !== 'submitted')
    );
  }

  resubmitToIndexNow(): void {
    const question = this.selectedQuestion();
    if (!this.publicNotice || !question || !this.canResubmitToIndexNow() || this.isResubmitting()) {
      return;
    }

    this.isResubmitting.set(true);
    this.indexNowMessage.set(null);
    this.examService
      .resubmitQuestionToIndexNow(this.publicNotice.id, question.questionId)
      .subscribe({
        next: () => {
          this.updateQuestion(question.questionId, {
            isPublished: true,
            indexNowStatus: 'pending',
          });
          this.isResubmitting.set(false);
          this.indexNowMessage.set('Questão publicada e reenviada ao IndexNow.');
        },
        error: (error: HttpErrorResponse) => {
          if (error.status === 503) {
            // Só o aviso falhou: a questão já foi publicada.
            this.updateQuestion(question.questionId, { isPublished: true });
          }
          this.isResubmitting.set(false);
          this.indexNowMessage.set(RESUBMIT_ERROR_MESSAGES[error.status] ?? GENERIC_RESUBMIT_ERROR);
        },
      });
  }

  private updateQuestion(questionId: string, changes: Partial<Question>): void {
    const update = <T extends Question | null>(question: T): T =>
      question?.questionId === questionId ? { ...question, ...changes } : question;
    this.questionDataSource.update((questions) => questions.map(update));
    this.selectedQuestion.update(update);
  }

  correctChoicesCount(question: Question): number {
    return question.choices?.filter((choice) => choice.isCorrect).length ?? 0;
  }

  indexNowStatusLabel(question: Question): string {
    if (!question.isPublished) {
      return 'Não publicada';
    }
    switch (question.indexNowStatus) {
      case 'submitted':
        return 'IndexNow confirmado';
      case 'pending':
        return 'Aviso ao IndexNow pendente';
      case 'failed':
        return 'Aviso ao IndexNow falhou';
      default:
        return 'IndexNow não avisado';
    }
  }

  async addImage() {
    const dialogRef = this.dialog.open(ImagePickerDialog, {
      width: '640px',
      maxWidth: '95vw',
      data: { publicNoticeId: this.publicNotice?.id },
    });

    dialogRef.afterClosed().subscribe((imageUrl?: string) => {
      if (!imageUrl) {
        return;
      }

      this.loadImages(this.publicNotice!.id);
    });
  }

  deleteImage() {
    // Not implemented yet: the button exists but the action is pending.
  }

  onImageClick(image: string) {
    this.selectedImage = this.selectedImage === image ? null : image;
  }
}
