import { NgTemplateOutlet } from '@angular/common';
import {
  Component,
  computed,
  DestroyRef,
  inject,
  input,
  linkedSignal,
  OnInit,
  output,
  signal,
} from '@angular/core';
import { MatDialog } from '@angular/material/dialog';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatRadioModule } from '@angular/material/radio';
import { Subscription } from 'rxjs';
import { ApiErrorService } from '../../../../../../core/services/api-error.service';
import { MATERIAL_MODULES } from '../../../../../../shared/imports/material.imports';
import {
  DuplicateQuestion,
  DuplicateQuestionGroup,
  QuestionComparison,
  questionExamLabels,
} from '../../../../models/duplicate-question';
import { Exam } from '../../../../models/exam';
import { DuplicateQuestionService } from '../../../../services/duplicate-question.service';
import { UnifyConfirmationData, UnifyConfirmationDialog } from '../unify-confirmation-dialog';

/**
 * Um grupo de prováveis repetidas: mostra as diferenças, deixa escolher a versão mantida e retirar
 * questões, e unifica depois da confirmação. Nenhuma versão vem escolhida.
 */
@Component({
  imports: [...MATERIAL_MODULES, MatProgressSpinnerModule, MatRadioModule, NgTemplateOutlet],
  selector: 'app-duplicate-group',
  styleUrl: './duplicate-group.css',
  templateUrl: './duplicate-group.html',
})
export class DuplicateGroup implements OnInit {
  private readonly service = inject(DuplicateQuestionService);
  private readonly errors = inject(ApiErrorService);
  private readonly dialog = inject(MatDialog);

  readonly publicNoticeId = input.required<string>();
  readonly exams = input.required<Exam[]>();
  readonly group = input.required<DuplicateQuestionGroup>();

  /** Quantidade de cópias excluídas quando o grupo é unificado. */
  readonly unified = output<number>();
  /** Alguma questão mudou no servidor, mesmo sem concluir a unificação. */
  readonly questionsChanged = output<void>();

  readonly questions = linkedSignal<DuplicateQuestion[]>(() => this.group().questions);
  readonly keptId = signal<string | null>(null);
  readonly comparisons = signal<Record<string, QuestionComparison>>({});
  readonly isComparing = signal(false);
  readonly isUnifying = signal(false);
  readonly message = signal<string | null>(null);
  readonly comparisonFailed = signal(false);
  /** A unificação foi interrompida: resta excluir as cópias que sobraram. */
  readonly isIncomplete = signal(false);

  readonly referenceId = computed(() => this.keptId() ?? this.questions()[0]?.questionId ?? null);
  readonly hasWithdrawn = computed(
    () => !this.isIncomplete() && this.questions().length < this.group().questions.length,
  );
  /** Só libera depois que as diferenças em relação à versão escolhida estão na tela. */
  readonly canUnify = computed(
    () =>
      this.keptId() !== null &&
      this.questions().length > 1 &&
      !this.isUnifying() &&
      !this.isComparing() &&
      !this.comparisonFailed() &&
      this.questions().every((question) => !!this.comparisons()[question.questionId]),
  );

  private comparison?: Subscription;

  constructor() {
    inject(DestroyRef).onDestroy(() => this.comparison?.unsubscribe());
  }

  labels(question: DuplicateQuestion): string {
    return questionExamLabels(question, this.exams()).join('; ');
  }

  ngOnInit(): void {
    this.compare();
  }

  choose(questionId: string): void {
    if (this.keptId() === questionId) {
      return;
    }
    const previousReference = this.referenceId();
    this.keptId.set(questionId);
    this.message.set(null);
    if (previousReference !== questionId) {
      this.compare();
    }
  }

  withdraw(questionId: string): void {
    const previousReference = this.referenceId();
    if (this.keptId() === questionId) {
      this.keptId.set(null);
    }
    this.questions.update((questions) =>
      questions.filter((question) => question.questionId !== questionId),
    );
    if (this.referenceId() !== previousReference) {
      this.compare();
    }
  }

  compare(): void {
    this.comparison?.unsubscribe();
    const reference = this.referenceId();
    const ids = this.questions().map((question) => question.questionId);
    this.comparisonFailed.set(false);
    this.isComparing.set(false);
    if (!reference || ids.length < 2) {
      return;
    }

    this.isComparing.set(true);
    this.comparison = this.service.compare(this.publicNoticeId(), reference, ids).subscribe({
      next: (comparisons) => {
        this.isComparing.set(false);
        this.comparisons.set(
          Object.fromEntries(comparisons.map((item) => [item.questionId, item])),
        );
      },
      error: (error) => {
        this.isComparing.set(false);
        this.comparisonFailed.set(true);
        this.message.set(this.errors.message(error));
      },
    });
  }

  reloadComparison(): void {
    this.message.set(null);
    this.compare();
  }

  askUnify(): void {
    const kept = this.questions().find((question) => question.questionId === this.keptId());
    if (!kept || !this.canUnify()) {
      return;
    }

    const removed = this.questions().filter((question) => question !== kept);
    const published = removed.filter((question) => question.isPublished);
    const data: UnifyConfirmationData = {
      kept: questionExamLabels(kept, this.exams()),
      received: removed.flatMap((question) => questionExamLabels(question, this.exams())),
      removedCount: removed.length,
      published: published.map((question) => this.labels(question)),
    };
    this.dialog
      .open(UnifyConfirmationDialog, { width: '560px', maxWidth: '95vw', data })
      .afterClosed()
      .subscribe((confirmed) => {
        if (confirmed === true) {
          this.unify(
            kept.questionId,
            published.map((question) => question.questionId),
          );
        }
      });
  }

  private unify(keptQuestionId: string, confirmedPublishedQuestionIds: string[]): void {
    this.isUnifying.set(true);
    this.message.set(null);
    this.service
      .unify(this.publicNoticeId(), {
        keptQuestionId,
        // O texto que a pessoa conferiu é o da última comparação.
        questions: this.questions().map(({ questionId }) => ({
          questionId,
          contentHash: this.comparisons()[questionId].contentHash,
        })),
        confirmedPublishedQuestionIds,
      })
      .subscribe({
        next: (result) => {
          this.isUnifying.set(false);
          this.unified.emit(result.removedCount);
        },
        error: (error) => {
          this.isUnifying.set(false);
          this.handleError(error);
        },
      });
  }

  private handleError(error: unknown): void {
    this.message.set(this.errors.message(error));
    const ids = this.service.errorQuestionIds(error);
    switch (this.errors.code(error)) {
      case 'question_unification.published_not_confirmed':
        // Publicadas depois da análise: a confirmação volta com o aviso.
        this.questions.update((questions) =>
          questions.map((question) =>
            ids.includes(question.questionId) ? { ...question, isPublished: true } : question,
          ),
        );
        this.askUnify();
        break;
      case 'question_unification.content_changed':
        this.keptId.set(null);
        this.compare();
        break;
      case 'question_unification.incomplete':
        this.isIncomplete.set(true);
        this.questions.update((questions) =>
          questions.filter(
            ({ questionId }) => questionId === this.keptId() || ids.includes(questionId),
          ),
        );
        this.questionsChanged.emit();
        break;
    }
  }
}
