import { Component, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { MAT_DIALOG_DATA } from '@angular/material/dialog';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { Subscription } from 'rxjs';
import { ApiErrorService } from '../../../../../core/services/api-error.service';
import { MATERIAL_MODULES } from '../../../../../shared/imports/material.imports';
import {
  DEFAULT_SIMILARITY,
  DuplicateQuestionGroup,
  questionExamLabels,
  SIMILARITY_LEVELS,
  SimilarityLevel,
} from '../../../models/duplicate-question';
import { DuplicateQuestionService } from '../../../services/duplicate-question.service';
import { DuplicateGroup } from './duplicate-group/duplicate-group';
import { QuestionUnifyDialogData } from './question-unify-dialog-data';

/** Grupo na lista; a chave muda a cada análise, para descartar os ajustes da anterior. */
interface ListedGroup {
  key: string;
  group: DuplicateQuestionGroup;
}

/** Modal com a tabela de grupos de prováveis repetidas e, ao lado, as questões do grupo escolhido. */
@Component({
  imports: [...MATERIAL_MODULES, MatProgressSpinnerModule, DuplicateGroup],
  selector: 'app-question-unify-dialog',
  styleUrl: './question-unify-dialog.css',
  templateUrl: './question-unify-dialog.html',
})
export class QuestionUnifyDialog implements OnInit {
  readonly data = inject<QuestionUnifyDialogData>(MAT_DIALOG_DATA);
  private readonly service = inject(DuplicateQuestionService);
  private readonly errors = inject(ApiErrorService);

  readonly levels = SIMILARITY_LEVELS;
  readonly level = signal<SimilarityLevel>(DEFAULT_SIMILARITY);
  readonly groups = signal<ListedGroup[]>([]);
  readonly selectedKey = signal<string | null>(null);
  /** Grupos já abertos: continuam montados, para guardar escolhas e retiradas. */
  readonly openedKeys = signal<ReadonlySet<string>>(new Set());
  readonly isLoading = signal(false);
  readonly error = signal<string | null>(null);
  readonly message = signal<string | null>(null);
  readonly nothingToCompare = signal(false);
  /** Alguma questão foi alterada; quem abriu o modal recarrega a lista. */
  readonly changed = signal(false);

  private analysis?: Subscription;
  private analysisNumber = 0;

  constructor() {
    inject(DestroyRef).onDestroy(() => this.analysis?.unsubscribe());
  }

  ngOnInit(): void {
    this.analyze();
  }

  changeLevel(level: SimilarityLevel): void {
    this.level.set(level);
    this.analyze();
  }

  analyze(): void {
    // Uma resposta atrasada do nível anterior não pode substituir a atual.
    this.analysis?.unsubscribe();
    const number = ++this.analysisNumber;
    this.groups.set([]);
    this.selectedKey.set(null);
    this.openedKeys.set(new Set());
    this.error.set(null);
    this.message.set(null);
    this.isLoading.set(true);
    this.analysis = this.service.getGroups(this.data.publicNoticeId, this.level()).subscribe({
      next: (result) => {
        this.isLoading.set(false);
        this.nothingToCompare.set(this.data.exams.length < 2 || result.questionCount === 0);
        this.groups.set(
          result.groups.map((group, index) => ({ key: `${number}-${index}`, group })),
        );
        this.select(this.groups()[0]?.key ?? null);
      },
      error: (error) => {
        this.isLoading.set(false);
        this.error.set(this.errors.inlineMessage(error));
      },
    });
  }

  select(key: string | null): void {
    this.selectedKey.set(key);
    if (key !== null) {
      this.openedKeys.update((keys) => new Set(keys).add(key));
    }
  }

  /** "Contador, nº 5 e mais 3 provas", para mostrar de onde vem o grupo. */
  summary(group: DuplicateQuestionGroup): string {
    const labels = group.questions.flatMap((question) =>
      questionExamLabels(question, this.data.exams),
    );
    const others = labels.length - 1;
    return others > 0
      ? `${labels[0]} e mais ${others} ${others === 1 ? 'prova' : 'provas'}`
      : labels[0];
  }

  onUnified(key: string, removedCount: number): void {
    this.changed.set(true);
    const index = this.groups().findIndex((group) => group.key === key);
    this.groups.update((groups) => groups.filter((group) => group.key !== key));
    if (this.selectedKey() === key) {
      const remaining = this.groups();
      this.select((remaining[index] ?? remaining[index - 1])?.key ?? null);
    }
    this.message.set(
      `Questões unificadas. ${removedCount} ${removedCount === 1 ? 'cópia excluída' : 'cópias excluídas'}.`,
    );
  }
}
