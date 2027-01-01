import {
  afterNextRender,
  Component,
  computed,
  ElementRef,
  inject,
  Injector,
  input,
  OnInit,
  signal,
} from '@angular/core';
import { MatDialog } from '@angular/material/dialog';
import { RouterLink } from '@angular/router';
import { filter, switchMap } from 'rxjs';
import { ApiErrorService } from '../../../../../core/services/api-error.service';
import { MATERIAL_MODULES } from '../../../../../shared/imports/material.imports';
import { ExamCategoryPipe } from '../../../../../shared/pipes/exam-category.pipe';
import { ExamCategory } from '../../../../exams/models/exam-category';
import {
  complementStatusLabel,
  formatDateTime,
  PROMPT_CONFLICT_MESSAGE,
  shortHash,
  UNKNOWN_AUTHOR_LABEL,
} from '../../../models/ai-prompt';
import {
  AiPromptComplement,
  AiPromptComplementCategory,
} from '../../../models/ai-prompt-complement';
import { AiPromptComplementService } from '../../../services/ai-prompt-complement.service';
import { ConfirmDialog, ConfirmDialogData } from '../confirm-dialog/confirm-dialog';
import { FinalTextDialog, FinalTextDialogData } from '../final-text-dialog/final-text-dialog';

/** Complementos de um prompt padrão, por categoria de prova, na ordem em que vão para a IA. */
@Component({
  imports: [ExamCategoryPipe, RouterLink, ...MATERIAL_MODULES],
  selector: 'app-prompt-complements',
  styleUrl: './prompt-complements.css',
  templateUrl: './prompt-complements.html',
})
export class PromptComplements implements OnInit {
  private readonly service = inject(AiPromptComplementService);
  private readonly errors = inject(ApiErrorService);
  private readonly dialog = inject(MatDialog);
  private readonly element = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly injector = inject(Injector);

  readonly prompt = input.required<string>();
  readonly defaultInUse = input.required<boolean>();

  readonly categories = signal<AiPromptComplementCategory[] | null>(null);
  /** As categorias sem complemento só aparecem no menu de adicionar. */
  readonly withComplements = computed(() =>
    (this.categories() ?? []).filter((group) => group.complements.length > 0),
  );
  readonly busy = signal(false);
  readonly error = signal<string | null>(null);

  readonly statusLabel = complementStatusLabel;
  readonly unknownAuthor = UNKNOWN_AUTHOR_LABEL;
  readonly shortHash = shortHash;
  readonly formatDateTime = formatDateTime;

  ngOnInit(): void {
    this.load();
  }

  openFinalText(category: ExamCategory): void {
    this.dialog.open<FinalTextDialog, FinalTextDialogData>(FinalTextDialog, {
      data: { prompt: this.prompt(), category },
      maxWidth: '95vw',
      width: '60rem',
    });
  }

  toggle(complement: AiPromptComplement): void {
    const isActive = !complement.isActive;
    this.dialog
      .open<ConfirmDialog, ConfirmDialogData, boolean>(ConfirmDialog, {
        data: toggleConfirmation(complement.title, isActive),
        maxWidth: '32rem',
      })
      .afterClosed()
      .pipe(
        filter((confirmed) => confirmed === true),
        switchMap(() => {
          this.start();
          return this.service.setActive(complement.name, {
            isActive,
            expectedRevision: complement.revision,
          });
        }),
      )
      .subscribe({ next: () => this.load(), error: (error) => this.fail(error) });
  }

  move(category: AiPromptComplementCategory, index: number, offset: -1 | 1): void {
    const names = category.complements.map((complement) => complement.name);
    const [name] = names.splice(index, 1);
    names.splice(index + offset, 0, name);

    this.start();
    this.service
      .reorder({
        prompt: this.prompt(),
        category: category.category,
        names,
        expectedRevision: category.orderRevision,
      })
      .subscribe({
        next: (saved) => {
          this.categories.update(
            (current) =>
              current?.map((item) => (item.category === saved.category ? saved : item)) ?? null,
          );
          this.busy.set(false);
          this.focusMove(name, offset);
        },
        error: (error) => this.fail(error),
      });
  }

  /** O botão é desabilitado ao gravar e perde o foco; sem isto, quem usa o teclado recomeça da página. */
  private focusMove(name: string, offset: -1 | 1): void {
    afterNextRender(
      () => {
        const buttons = Array.from(
          this.element.nativeElement.querySelectorAll<HTMLButtonElement>('button[data-move]'),
        ).filter((button) => button.dataset['name'] === name && !button.disabled);
        (
          buttons.find((button) => button.dataset['move'] === String(offset)) ?? buttons[0]
        )?.focus();
      },
      { injector: this.injector },
    );
  }

  private start(): void {
    this.busy.set(true);
    this.error.set(null);
  }

  /** A lista na tela pode estar velha: recarrega e mantém a mensagem. */
  private fail(error: unknown): void {
    this.error.set(
      this.errors.code(error) === 'ai_prompt.conflict'
        ? PROMPT_CONFLICT_MESSAGE
        : this.errors.message(error),
    );
    this.load();
  }

  private load(): void {
    this.busy.set(true);
    this.service.list(this.prompt()).subscribe({
      next: (categories) => {
        this.categories.set(categories);
        this.busy.set(false);
      },
      error: (error) => {
        this.busy.set(false);
        this.error.set(this.errors.message(error));
      },
    });
  }
}

/** Confirmação de ligar ou desligar um complemento, igual na lista e na tela dele. */
export function toggleConfirmation(title: string, isActive: boolean): ConfirmDialogData {
  return isActive
    ? {
        title: 'Ativar complemento',
        message: `"${title}" passa a ser enviado nas próximas consultas de IA da categoria.`,
        confirmLabel: 'Ativar',
      }
    : {
        title: 'Desativar complemento',
        message: `"${title}" deixa de ser enviado nas próximas consultas de IA. O texto e o histórico continuam guardados.`,
        confirmLabel: 'Desativar',
      };
}
