import { DatePipe } from '@angular/common';
import {
  Component,
  computed,
  DestroyRef,
  effect,
  inject,
  input,
  output,
  signal,
  untracked,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { Observable, Subscription } from 'rxjs';
import { ApiErrorService } from '../../../../../../core/services/api-error.service';
import { ContentRender } from '../../../../../../shared/component/content-render/content-render';
import { MATERIAL_MODULES } from '../../../../../../shared/imports/material.imports';
import {
  describeLookalike,
  REVIEW_NOTE_MAX_LENGTH,
  REVIEW_STATUS_LABELS,
  ReviewChange,
  ReviewChangeDecisionRequest,
  ReviewDetail,
  ReviewHistoryEntry,
  ReviewItem,
  ReviewNote,
  ReviewStatus,
  ReviewUpdatedEvent,
} from '../../../../models/question-review';
import { shortHash } from '../../../../../ai/models/ai-prompt';
import { QuestionReviewService } from '../../../../services/question-review.service';

/** Códigos que indicam que a revisão mudou por fora: o detalhe é recarregado. */
const RELOAD_CODES = new Set([
  'question_review.item_already_decided',
  'question_review.item_outdated',
  'question_review.not_awaiting_decision',
  'question_review.changes_mismatch',
]);

/** Escolha da pessoa para uma mudança, antes de confirmar o item. */
export type ChangeChoice = 'accept' | 'reject' | 'note';

const ITEM_LABELS: Record<string, string> = {
  Statement: 'Enunciado',
  MainArea: 'Área',
  SubAreas: 'Subáreas',
};

/**
 * Painel de uma questão no modal de revisão: mostra a revisão mais recente (antes/depois por
 * item, defeitos e resumo) com cada mudança destacada; a pessoa aceita, recusa ou recusa com
 * observação cada mudança e confirma o item (sem "aceitar/recusar tudo"). Também pede uma nova
 * revisão e mostra o histórico, com as observações registradas.
 */
@Component({
  imports: [...MATERIAL_MODULES, MatProgressSpinnerModule, ContentRender, DatePipe],
  selector: 'app-review-panel',
  styleUrl: './review-panel.css',
  templateUrl: './review-panel.html',
})
export class ReviewPanel {
  private readonly reviews = inject(QuestionReviewService);
  private readonly errors = inject(ApiErrorService);
  private readonly destroyRef = inject(DestroyRef);

  readonly questionId = input.required<string>();
  readonly latestReviewId = input<string | null>(null);
  readonly status = input<ReviewStatus>('None');
  readonly updates = input<Observable<ReviewUpdatedEvent> | null>(null);

  /** A situação da questão mudou por uma ação feita aqui. */
  readonly changed = output<void>();

  readonly detail = signal<ReviewDetail | null>(null);
  readonly isLoading = signal(false);
  readonly deciding = signal<string | null>(null);
  readonly isRequesting = signal(false);
  readonly message = signal<string | null>(null);
  readonly history = signal<ReviewHistoryEntry[] | null>(null);
  readonly notes = signal<ReviewNote[] | null>(null);
  readonly statusLabels = REVIEW_STATUS_LABELS;
  readonly noteMaxLength = REVIEW_NOTE_MAX_LENGTH;
  readonly describeLookalike = describeLookalike;
  readonly shortHash = shortHash;

  /** Escolhas por mudança (`campo|id`), mantidas até o item ser confirmado. */
  readonly choices = signal<Record<string, ChangeChoice>>({});
  readonly noteTexts = signal<Record<string, string>>({});

  /** Revisão anterior aberta pelo histórico: só leitura. */
  readonly isReadOnly = computed(() => {
    const detail = this.detail();
    return !!detail && detail.reviewId !== this.latestReviewId();
  });

  private updatesSubscription?: Subscription;

  constructor() {
    effect(() => {
      const reviewId = this.latestReviewId();
      this.questionId();
      untracked(() => {
        this.message.set(null);
        this.history.set(null);
        this.notes.set(null);
        this.load(reviewId);
      });
    });

    effect(() => {
      const updates = this.updates();
      untracked(() => {
        this.updatesSubscription?.unsubscribe();
        this.updatesSubscription = updates
          ?.pipe(takeUntilDestroyed(this.destroyRef))
          .subscribe((update) => {
            // Revisão nova chega também por `latestReviewId` (o efeito acima carrega); aqui só a
            // mesma revisão que mudou de situação.
            if (
              update.questionId === this.questionId() &&
              update.reviewId === this.latestReviewId()
            ) {
              this.load(update.reviewId);
            }
          });
      });
    });
  }

  load(reviewId: string | null): void {
    if (!reviewId) {
      this.detail.set(null);
      return;
    }

    this.isLoading.set(true);
    this.reviews.getReview(reviewId).subscribe({
      next: (detail) => {
        if (detail.reviewId !== this.detail()?.reviewId) {
          this.choices.set({});
          this.noteTexts.set({});
        }
        this.detail.set(detail);
        this.isLoading.set(false);
      },
      error: (error) => {
        this.detail.set(null);
        this.isLoading.set(false);
        this.message.set(this.errors.message(error));
      },
    });
  }

  choice(item: ReviewItem, change: ReviewChange): ChangeChoice | null {
    return this.choices()[this.key(item, change)] ?? null;
  }

  choose(item: ReviewItem, change: ReviewChange, choice: ChangeChoice): void {
    if (choice === 'accept' && !this.canAccept(item)) {
      return;
    }
    this.choices.update((choices) => ({ ...choices, [this.key(item, change)]: choice }));
  }

  noteText(item: ReviewItem, change: ReviewChange): string {
    return this.noteTexts()[this.key(item, change)] ?? '';
  }

  setNote(item: ReviewItem, change: ReviewChange, text: string): void {
    this.noteTexts.update((texts) => ({ ...texts, [this.key(item, change)]: text }));
  }

  /** Observação preenchida e dentro do limite. */
  isNoteValid(item: ReviewItem, change: ReviewChange): boolean {
    const text = this.noteText(item, change).trim();
    return text.length > 0 && text.length <= REVIEW_NOTE_MAX_LENGTH;
  }

  /** Um item desatualizado só pode ser recusado (FR-017). */
  canAccept(item: ReviewItem): boolean {
    return item.state === 'Pending';
  }

  /** Todas as mudanças decididas, observações válidas e nenhuma decisão em andamento. */
  canConfirm(item: ReviewItem): boolean {
    return (
      this.deciding() === null &&
      item.changes.length > 0 &&
      item.changes.every((change) => {
        const choice = this.choice(item, change);
        if (choice === 'accept') {
          return this.canAccept(item);
        }
        return choice === 'reject' || (choice === 'note' && this.isNoteValid(item, change));
      })
    );
  }

  /** Confirma o item com a decisão de cada mudança. */
  confirm(item: ReviewItem): void {
    const detail = this.detail();
    if (!detail || !this.canConfirm(item)) {
      return;
    }

    const changes: ReviewChangeDecisionRequest[] = item.changes.map((change) => {
      const choice = this.choice(item, change);
      if (choice === 'accept') {
        return { changeId: change.id, decision: 'Accepted' };
      }
      return choice === 'note'
        ? { changeId: change.id, decision: 'Rejected', note: this.noteText(item, change).trim() }
        : { changeId: change.id, decision: 'Rejected' };
    });

    this.message.set(null);
    this.deciding.set(item.field);
    this.reviews.decide(detail.reviewId, item.field, changes).subscribe({
      next: (updated) => {
        this.deciding.set(null);
        this.forget(item);
        this.detail.set(updated);
        if (updated.status !== detail.status) {
          this.changed.emit();
        }
      },
      error: (error) => {
        this.deciding.set(null);
        this.message.set(this.errors.message(error));
        const code = this.errors.code(error);
        if (code && RELOAD_CODES.has(code)) {
          this.load(detail.reviewId);
        }
      },
    });
  }

  /** Pede uma nova revisão desta questão (US3). */
  requestReview(): void {
    if (this.isRequesting()) {
      return;
    }

    this.message.set(null);
    this.isRequesting.set(true);
    this.reviews.requestQuestionReview(this.questionId()).subscribe({
      next: (result) => {
        this.isRequesting.set(false);
        this.message.set(
          result.status === 'Failed'
            ? this.errors.reviewErrorLabel('publish_failed')
            : 'Questão enviada para revisão.',
        );
        this.changed.emit();
      },
      error: (error) => {
        this.isRequesting.set(false);
        this.message.set(this.errors.message(error));
      },
    });
  }

  /** Abre uma revisão anterior do histórico, só para leitura. */
  openHistoryEntry(entry: ReviewHistoryEntry): void {
    this.message.set(null);
    this.load(entry.reviewId);
  }

  backToLatest(): void {
    this.load(this.latestReviewId());
  }

  toggleHistory(): void {
    if (this.history()) {
      this.history.set(null);
      this.notes.set(null);
      return;
    }

    this.reviews.getHistory(this.questionId()).subscribe({
      next: (entries) => this.history.set(entries),
      error: (error) => this.message.set(this.errors.message(error)),
    });
    this.reviews.getNotes(this.questionId()).subscribe({
      next: (notes) => this.notes.set(notes),
      error: (error) => this.message.set(this.errors.message(error)),
    });
  }

  /** Texto sem tags HTML, para o contexto da mudança. */
  plain(text: string): string {
    return text.replace(/<[^>]*>/g, '');
  }

  /** Deixa espaços visíveis dentro do destaque (FR-014a). */
  visible(text: string): string {
    return this.plain(text)
      .replace(/&nbsp;|\u00A0/g, '⍽')
      .replace(/\r?\n/g, '↵')
      .replace(/ /g, '·');
  }

  private key(item: ReviewItem, change: ReviewChange): string {
    return `${item.field}|${change.id}`;
  }

  private forget(item: ReviewItem): void {
    const prefix = `${item.field}|`;
    const without = <T>(record: Record<string, T>) =>
      Object.fromEntries(Object.entries(record).filter(([key]) => !key.startsWith(prefix)));
    this.choices.update(without);
    this.noteTexts.update(without);
  }

  /** Revisar de novo só quando não há revisão em andamento (FR-004). */
  canRequestReview(): boolean {
    const status = this.detail()?.status ?? this.status();
    return status !== 'Pending' && status !== 'AwaitingDecision';
  }

  itemLabel(item: ReviewItem): string {
    if (item.kind === 'Alternative') {
      return `Alternativa ${item.field.split(':')[1] ?? ''}`.trim();
    }
    if (item.kind === 'Support') {
      return 'Texto de apoio';
    }
    return ITEM_LABELS[item.kind] ?? item.field;
  }

  isList(value: string | string[]): value is string[] {
    return Array.isArray(value);
  }

  isHtml(item: ReviewItem): boolean {
    return item.kind === 'Statement' || item.kind === 'Alternative' || item.kind === 'Support';
  }

  text(value: string | string[]): string {
    return Array.isArray(value) ? value.join(', ') : value;
  }

  errorLabel(error: string | null): string {
    return this.errors.reviewErrorLabel(error);
  }
}
