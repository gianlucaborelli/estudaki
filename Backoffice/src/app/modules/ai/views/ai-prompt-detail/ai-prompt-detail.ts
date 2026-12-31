import {
  afterRenderEffect,
  Component,
  computed,
  ElementRef,
  inject,
  OnInit,
  signal,
  viewChild,
} from '@angular/core';
import { MatDialog } from '@angular/material/dialog';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { filter, forkJoin, Observable, switchMap } from 'rxjs';
import { ApiErrorService } from '../../../../core/services/api-error.service';
import { MATERIAL_MODULES } from '../../../../shared/imports/material.imports';
import {
  AI_PROMPT_REASON_LABELS,
  AI_PROMPT_STATUS_LABELS,
  AiPromptDetail as Prompt,
  AiPromptHistory,
  AiPromptVersion,
  consultationCount,
  formatDateTime,
  promptPurpose,
  promptWarning,
  shortHash,
  UNKNOWN_AUTHOR_LABEL,
} from '../../models/ai-prompt';
import { AiPromptService } from '../../services/ai-prompt.service';
import { ConfirmDialog, ConfirmDialogData } from '../components/confirm-dialog/confirm-dialog';
import { PromptMarkdownView } from '../components/prompt-markdown-view/prompt-markdown-view';
import { TextDiffView } from '../components/text-diff-view/text-diff-view';

const CONFLICT_MESSAGE =
  'O prompt foi alterado por outra pessoa. Confira a versão em uso e tente de novo.';

/** Tela de um prompt: texto em uso, histórico e volta de versão. */
@Component({
  imports: [RouterLink, PromptMarkdownView, TextDiffView, ...MATERIAL_MODULES],
  selector: 'app-ai-prompt-detail',
  styleUrl: './ai-prompt-detail.css',
  templateUrl: './ai-prompt-detail.html',
})
export class AiPromptDetail implements OnInit {
  private readonly service = inject(AiPromptService);
  private readonly errors = inject(ApiErrorService);
  private readonly dialog = inject(MatDialog);

  readonly name = inject(ActivatedRoute).snapshot.paramMap.get('name') ?? '';

  readonly prompt = signal<Prompt | null>(null);
  readonly history = signal<AiPromptHistory | null>(null);
  readonly opened = signal<AiPromptVersion | null>(null);
  readonly busy = signal(false);
  readonly error = signal<string | null>(null);
  readonly notice = signal<string | null>(null);

  private readonly openedPanel = viewChild('openedPanel', { read: ElementRef });

  readonly warning = computed(() => {
    const prompt = this.prompt();
    return prompt ? promptWarning(prompt.status) : null;
  });

  readonly statusLabels = AI_PROMPT_STATUS_LABELS;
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
    this.load();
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

  revert(hash: string): void {
    const prompt = this.prompt();
    if (!prompt) {
      return;
    }
    this.change(
      {
        title: 'Voltar para esta versão',
        message: `A versão ${shortHash(hash)} passa a ser usada nas próximas consultas de IA. Nada é apagado do histórico.`,
        confirmLabel: 'Voltar para esta versão',
      },
      () => this.service.revert(this.name, { hash, expectedRevision: prompt.revision }),
      `Versão ${shortHash(hash)} em uso.`,
    );
  }

  /** Confirma, altera e recarrega; num erro também recarrega, pois a tela pode estar velha. */
  private change(
    data: ConfirmDialogData,
    request: () => Observable<unknown>,
    success: string,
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
          this.notice.set(success);
          this.opened.set(null);
          this.load();
        },
        error: (error) => {
          this.error.set(
            this.errors.code(error) === 'ai_prompt.conflict'
              ? CONFLICT_MESSAGE
              : this.errors.message(error),
          );
          this.load();
        },
      });
  }

  private load(): void {
    this.busy.set(true);
    forkJoin({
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
