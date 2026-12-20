import { Component, computed, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MAT_DIALOG_DATA } from '@angular/material/dialog';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { Subject } from 'rxjs';
import { ApiErrorService } from '../../../../../core/services/api-error.service';
import { MATERIAL_MODULES } from '../../../../../shared/imports/material.imports';
import {
  REVIEW_STATUS_LABELS,
  RequestReviewResult,
  ReviewCounts,
  ReviewProgressItem,
  ReviewStatus,
  ReviewUpdatedEvent,
} from '../../../models/question-review';
import { QuestionReviewService } from '../../../services/question-review.service';
import { QuestionReviewDialogData } from './question-review-dialog-data';
import { ReviewPanel } from './review-panel/review-panel';

const EMPTY_COUNTS: ReviewCounts = {
  pending: 0,
  failed: 0,
  awaitingDecision: 0,
  decided: 0,
  none: 0,
};

/**
 * Modal da revisão por IA de um edital: lista as questões com a situação da revisão mais recente,
 * dispara a revisão de todas (com confirmação) e acompanha o andamento por SSE.
 */
@Component({
  imports: [...MATERIAL_MODULES, MatProgressSpinnerModule, ReviewPanel],
  selector: 'app-question-review-dialog',
  styleUrl: './question-review-dialog.css',
  templateUrl: './question-review-dialog.html',
})
export class QuestionReviewDialog implements OnInit {
  private readonly data = inject<QuestionReviewDialogData>(MAT_DIALOG_DATA);
  private readonly reviews = inject(QuestionReviewService);
  private readonly errors = inject(ApiErrorService);
  private readonly destroyRef = inject(DestroyRef);

  readonly questions = signal<ReviewProgressItem[]>([]);
  readonly counts = signal<ReviewCounts>(EMPTY_COUNTS);
  readonly isLoading = signal(false);
  readonly isSending = signal(false);
  readonly confirmation = signal<RequestReviewResult | null>(null);
  readonly message = signal<string | null>(null);
  readonly selectedQuestionId = signal<string | null>(this.data.selectedQuestionId ?? null);

  /** Avisa o painel quando chega `review-updated` da questão aberta. */
  readonly selectedQuestionUpdates = new Subject<ReviewUpdatedEvent>();

  readonly selectedItem = computed(
    () => this.questions().find((item) => item.questionId === this.selectedQuestionId()) ?? null,
  );

  readonly statusLabels = REVIEW_STATUS_LABELS;

  ngOnInit(): void {
    this.loadProgress();
    this.reviews
      .events(this.data.publicNoticeId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((event) => {
        if (event.type === 'open') {
          // Sem replay no SSE: a cada (re)conexão o andamento é recarregado.
          this.loadProgress();
        } else {
          this.applyUpdate(event.data);
        }
      });
  }

  get publicNoticeId(): string {
    return this.data.publicNoticeId;
  }

  loadProgress(): void {
    this.isLoading.set(true);
    this.reviews.getProgress(this.data.publicNoticeId).subscribe({
      next: (progress) => {
        this.questions.set(this.sortQuestions(progress.questions));
        this.counts.set(progress.counts);
        this.isLoading.set(false);
      },
      error: (error) => {
        this.isLoading.set(false);
        this.message.set(this.errors.message(error));
      },
    });
  }

  applyUpdate(update: ReviewUpdatedEvent): void {
    this.questions.update((items) =>
      items.map((item) =>
        item.questionId === update.questionId
          ? { ...item, latestReviewId: update.reviewId, status: update.status, error: update.error }
          : item,
      ),
    );
    this.counts.set(update.counts);
    if (update.questionId === this.selectedQuestionId()) {
      this.selectedQuestionUpdates.next(update);
    }
  }

  /** Primeiro passo de "Revisar tudo": só conta (dryRun) e pede confirmação. */
  askReviewAll(): void {
    this.message.set(null);
    this.isSending.set(true);
    this.reviews.requestPublicNoticeReview(this.data.publicNoticeId, true).subscribe({
      next: (result) => {
        this.isSending.set(false);
        this.confirmation.set(result);
      },
      error: (error) => {
        this.isSending.set(false);
        this.message.set(this.errors.message(error));
      },
    });
  }

  cancelReviewAll(): void {
    this.confirmation.set(null);
  }

  confirmReviewAll(): void {
    this.confirmation.set(null);
    this.isSending.set(true);
    this.reviews.requestPublicNoticeReview(this.data.publicNoticeId, false).subscribe({
      next: (result) => {
        this.isSending.set(false);
        this.message.set(this.summary(result));
        this.loadProgress();
      },
      error: (error) => {
        this.isSending.set(false);
        this.message.set(this.errors.message(error));
      },
    });
  }

  selectQuestion(questionId: string): void {
    this.selectedQuestionId.set(questionId);
  }

  /** O painel avisa quando a situação da questão aberta mudou por uma ação local. */
  onPanelChanged(): void {
    this.loadProgress();
  }

  /** "Questão N" pelo número vindo da API (vale para todas as questões do edital, não só as da página). */
  questionLabel(item: ReviewProgressItem): string {
    const number = this.numberOf(item);
    return number !== null
      ? `Questão ${number}`
      : `Questão sem número (${item.questionId.slice(-6)})`;
  }

  private numberOf(item: ReviewProgressItem): number | null {
    return item.questionNumber ?? this.data.questionNumbers?.[item.questionId] ?? null;
  }

  statusLabel(item: ReviewProgressItem): string {
    const label = this.statusLabels[item.status];
    return item.status === 'Failed' && item.error
      ? `${label}: ${this.errors.reviewErrorLabel(item.error)}`
      : label;
  }

  statusClass(status: ReviewStatus): string {
    return `status-${status.toLowerCase()}`;
  }

  private summary(result: RequestReviewResult): string {
    const parts = [`${result.sent} enviada(s) para revisão`];
    if (result.skippedInProgress > 0) {
      parts.push(`${result.skippedInProgress} pulada(s) por já estarem em revisão`);
    }
    if (result.failedToSend > 0) {
      parts.push(`${result.failedToSend} não puderam ser enviada(s)`);
    }
    return `${parts.join(', ')}.`;
  }

  private sortQuestions(items: ReviewProgressItem[]): ReviewProgressItem[] {
    return [...items].sort(
      (a, b) =>
        (this.numberOf(a) ?? Number.MAX_SAFE_INTEGER) -
        (this.numberOf(b) ?? Number.MAX_SAFE_INTEGER),
    );
  }
}
