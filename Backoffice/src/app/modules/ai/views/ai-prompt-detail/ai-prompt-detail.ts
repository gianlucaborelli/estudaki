import {
  afterRenderEffect,
  Component,
  computed,
  DestroyRef,
  ElementRef,
  inject,
  OnInit,
  signal,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatDialog } from '@angular/material/dialog';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { filter, forkJoin, Observable, Subscription, switchMap } from 'rxjs';
import { ApiErrorService } from '../../../../core/services/api-error.service';
import { MATERIAL_MODULES } from '../../../../shared/imports/material.imports';
import { ExamCategoryPipe } from '../../../../shared/pipes/exam-category.pipe';
import {
  AI_PROMPT_REASON_LABELS,
  AI_PROMPT_STATUS_LABELS,
  AiPromptDetail as Prompt,
  AiPromptHistory,
  AiPromptVersion,
  complementStatusLabel,
  consultationCount,
  formatDateTime,
  PROMPT_CONFLICT_MESSAGE,
  promptPurpose,
  promptWarning,
  shortHash,
  UNKNOWN_AUTHOR_LABEL,
} from '../../models/ai-prompt';
import { AiPromptComplementService } from '../../services/ai-prompt-complement.service';
import { AiPromptService } from '../../services/ai-prompt.service';
import { ConfirmDialog, ConfirmDialogData } from '../components/confirm-dialog/confirm-dialog';
import {
  PromptComplements,
  toggleConfirmation,
} from '../components/prompt-complements/prompt-complements';
import { PromptMarkdownView } from '../components/prompt-markdown-view/prompt-markdown-view';
import { TextDiffView } from '../components/text-diff-view/text-diff-view';

/** Tela de um prompt padrão ou de um complemento: texto em uso, histórico e volta de versão. */
@Component({
  imports: [
    ExamCategoryPipe,
    PromptComplements,
    PromptMarkdownView,
    RouterLink,
    TextDiffView,
    ...MATERIAL_MODULES,
  ],
  selector: 'app-ai-prompt-detail',
  styleUrl: './ai-prompt-detail.css',
  templateUrl: './ai-prompt-detail.html',
})
export class AiPromptDetail implements OnInit {
  private readonly service = inject(AiPromptService);
  private readonly complements = inject(AiPromptComplementService);
  private readonly errors = inject(ApiErrorService);
  private readonly dialog = inject(MatDialog);

  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);

  private name = '';
  private loading?: Subscription;

  readonly prompt = signal<Prompt | null>(null);
  readonly history = signal<AiPromptHistory | null>(null);
  readonly opened = signal<AiPromptVersion | null>(null);
  readonly busy = signal(false);
  readonly error = signal<string | null>(null);
  readonly notice = signal<string | null>(null);

  private readonly openedPanel = viewChild('openedPanel', { read: ElementRef });

  readonly warning = computed(() => {
    const prompt = this.prompt();
    return prompt && !prompt.complement ? promptWarning(prompt.status) : null;
  });

  readonly status = computed(() => {
    const prompt = this.prompt();
    if (!prompt) {
      return '';
    }
    return prompt.complement
      ? complementStatusLabel(prompt.status === 'InUse')
      : AI_PROMPT_STATUS_LABELS[prompt.status];
  });
  readonly inactiveComplement = computed(
    () => !!this.prompt()?.complement && this.prompt()?.status === 'Inactive',
  );

  readonly reasonLabels = AI_PROMPT_REASON_LABELS;
  readonly unknownAuthor = UNKNOWN_AUTHOR_LABEL;
  readonly purpose = promptPurpose;
  readonly shortHash = shortHash;
  readonly formatDateTime = formatDateTime;
  readonly consultationCount = consultationCount;

  constructor() {
    // O painel da versão aberta fica no fim da página, fora da vista de quem clicou em "Ver".
    afterRenderEffect(() => {
      if (this.opened()) {
        this.openedPanel()?.nativeElement.scrollIntoView?.({ block: 'start' });
      }
    });
  }

  ngOnInit(): void {
    // Do prompt padrão para um complemento, e na volta, a rota é a mesma e este componente é mantido.
    this.route.paramMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((params) => {
      this.name = params.get('name') ?? '';
      this.prompt.set(null);
      this.history.set(null);
      this.opened.set(null);
      this.error.set(null);
      this.notice.set(null);
      this.load();
    });
  }

  open(hash: string): void {
    this.error.set(null);
    this.service.version(this.name, hash).subscribe({
      next: (version) => this.opened.set(version),
      error: (error) => this.error.set(this.errors.message(error)),
    });
  }

  reactivate(): void {
    const prompt = this.prompt();
    if (!prompt) {
      return;
    }
    this.change(
      {
        title: 'Reativar prompt',
        message: `O prompt volta a ser usado nas próximas consultas de IA, com a mesma versão (${shortHash(prompt.currentHash ?? '')}).`,
        confirmLabel: 'Reativar',
      },
      () =>
        this.service.save(this.name, {
          content: prompt.content ?? '',
          description: prompt.description,
          expectedRevision: prompt.revision,
        }),
      'Prompt reativado.',
    );
  }

  toggleComplement(): void {
    const prompt = this.prompt();
    if (!prompt?.complement) {
      return;
    }
    const isActive = prompt.status === 'Inactive';
    this.change(
      toggleConfirmation(prompt.complement.title, isActive),
      () => this.complements.setActive(this.name, { isActive, expectedRevision: prompt.revision }),
      isActive ? 'Complemento ativado.' : 'Complemento desativado.',
    );
  }

  deleteComplement(): void {
    const prompt = this.prompt();
    const complement = prompt?.complement;
    if (!complement) {
      return;
    }
    this.change(
      {
        title: 'Apagar complemento',
        message: `"${complement.title}" e o histórico dele são apagados. Isso não pode ser desfeito.`,
        confirmLabel: 'Apagar',
      },
      () => this.complements.delete(this.name, prompt.revision),
      () => this.router.navigate(['/ai/prompts', complement.prompt]),
    );
  }

  revert(hash: string): void {
    const prompt = this.prompt();
    if (!prompt) {
      return;
    }
    const inactive = this.inactiveComplement();
    this.change(
      {
        title: 'Voltar para esta versão',
        message: inactive
          ? `A versão ${shortHash(hash)} volta a ser a do complemento, que continua inativo. Nada é apagado do histórico.`
          : `A versão ${shortHash(hash)} passa a ser usada nas próximas consultas de IA. Nada é apagado do histórico.`,
        confirmLabel: 'Voltar para esta versão',
      },
      () => this.service.revert(this.name, { hash, expectedRevision: prompt.revision }),
      inactive
        ? `O complemento voltou para a versão ${shortHash(hash)} e continua inativo.`
        : `Versão ${shortHash(hash)} em uso.`,
    );
  }

  /** Confirma, altera e recarrega; num erro também recarrega, pois a tela pode estar velha. */
  private change(
    data: ConfirmDialogData,
    request: () => Observable<unknown>,
    success: string | (() => void),
  ): void {
    this.dialog
      .open<ConfirmDialog, ConfirmDialogData, boolean>(ConfirmDialog, { data, maxWidth: '32rem' })
      .afterClosed()
      .pipe(
        filter((confirmed) => confirmed === true),
        switchMap(() => {
          this.busy.set(true);
          this.error.set(null);
          this.notice.set(null);
          return request();
        }),
      )
      .subscribe({
        next: () => {
          if (typeof success !== 'string') {
            success();
            return;
          }
          this.notice.set(success);
          this.opened.set(null);
          this.load();
        },
        error: (error) => {
          this.error.set(
            this.errors.code(error) === 'ai_prompt.conflict'
              ? PROMPT_CONFLICT_MESSAGE
              : this.errors.message(error),
          );
          this.load();
        },
      });
  }

  private load(): void {
    this.busy.set(true);
    this.loading?.unsubscribe();
    this.loading = forkJoin({
      prompt: this.service.get(this.name),
      history: this.service.history(this.name),
    }).subscribe({
      next: ({ prompt, history }) => {
        this.prompt.set(prompt);
        this.history.set(history);
        this.busy.set(false);
      },
      error: (error) => {
        this.busy.set(false);
        this.error.set(this.errors.message(error));
      },
    });
  }
}
