import { Component, computed, inject, OnInit, signal, WritableSignal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MatDialog } from '@angular/material/dialog';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { filter, switchMap } from 'rxjs';
import { ApiErrorService } from '../../../../core/services/api-error.service';
import { MATERIAL_MODULES } from '../../../../shared/imports/material.imports';
import { AiPromptDetail, AiPromptSaveOutcome } from '../../models/ai-prompt';
import { AiPromptService } from '../../services/ai-prompt.service';
import { parsePromptMarkdown } from '../../services/prompt-markdown';
import { PromptMarkdownView } from '../components/prompt-markdown-view/prompt-markdown-view';
import { SavePromptDialog, SavePromptDialogData } from './save-prompt-dialog';
import { HasUnsavedChanges } from './unsaved-changes.guard';

const MAX_DESCRIPTION_LENGTH = 500;

const OUTCOME_MESSAGES: Record<AiPromptSaveOutcome, string> = {
  Created: 'Nova versão em uso.',
  Reused: 'Nova versão em uso.',
  DescriptionUpdated: 'Descrição atualizada.',
  Reactivated: 'Prompt reativado.',
  Unchanged: 'O texto não mudou.',
};

/** Editor de um prompt em texto puro, com pré-visualização e confirmação das diferenças. */
@Component({
  host: { '(window:beforeunload)': 'onBeforeUnload($event)' },
  imports: [FormsModule, RouterLink, PromptMarkdownView, ...MATERIAL_MODULES],
  selector: 'app-ai-prompt-editor',
  styleUrl: './ai-prompt-editor.css',
  templateUrl: './ai-prompt-editor.html',
})
export class AiPromptEditor implements OnInit, HasUnsavedChanges {
  private readonly service = inject(AiPromptService);
  private readonly errors = inject(ApiErrorService);
  private readonly dialog = inject(MatDialog);

  readonly name = inject(ActivatedRoute).snapshot.paramMap.get('name') ?? '';

  /** Prompt como está no servidor: a base das diferenças e da `revision` enviada. */
  readonly prompt = signal<AiPromptDetail | null>(null);
  readonly content = signal('');
  readonly description = signal('');
  readonly loading = signal(true);
  readonly saving = signal(false);
  readonly conflict = signal(false);
  readonly error = signal<string | null>(null);
  readonly notice = signal<string | null>(null);

  readonly maxDescriptionLength = MAX_DESCRIPTION_LENGTH;
  readonly maxLength = computed(() => this.prompt()?.maxLength ?? 0);
  readonly blank = computed(() => this.content().trim() === '');
  readonly tooLong = computed(() => this.content().length > this.maxLength());
  readonly descriptionTooLong = computed(() => this.description().length > MAX_DESCRIPTION_LENGTH);
  readonly unclosedCode = computed(() =>
    parsePromptMarkdown(this.content()).warnings.includes('unclosedCodeBlock'),
  );
  readonly contentChanged = computed(() => this.content() !== savedContent(this.prompt()));
  readonly descriptionChanged = computed(
    () => this.description().trim() !== savedDescription(this.prompt()),
  );
  readonly canSave = computed(
    () =>
      !!this.prompt()?.editable &&
      !this.saving() &&
      !this.blank() &&
      !this.tooLong() &&
      !this.descriptionTooLong(),
  );

  ngOnInit(): void {
    this.service.get(this.name).subscribe({
      next: (prompt) => {
        this.show(prompt);
        this.loading.set(false);
      },
      error: (error) => {
        this.loading.set(false);
        this.error.set(this.errors.message(error));
      },
    });
  }

  edit(field: WritableSignal<string>, value: string): void {
    field.set(value);
    this.notice.set(null);
  }

  hasUnsavedChanges(): boolean {
    return this.prompt() !== null && (this.contentChanged() || this.descriptionChanged());
  }

  onBeforeUnload(event: BeforeUnloadEvent): void {
    if (this.hasUnsavedChanges()) {
      event.preventDefault();
    }
  }

  formatNumber(value: number): string {
    return new Intl.NumberFormat('pt-BR').format(value);
  }

  save(): void {
    const prompt = this.prompt();
    if (!prompt || !this.canSave()) {
      return;
    }

    this.error.set(null);
    this.notice.set(null);
    if (!this.hasUnsavedChanges()) {
      this.notice.set(
        prompt.status === 'Inactive'
          ? 'O texto não mudou. Para voltar a usar este prompt, use "Reativar" na tela dele.'
          : OUTCOME_MESSAGES.Unchanged,
      );
      return;
    }

    this.dialog
      .open<SavePromptDialog, SavePromptDialogData, boolean>(SavePromptDialog, {
        data: {
          before: savedContent(prompt),
          after: this.content(),
          descriptionChanged: this.descriptionChanged(),
        },
        maxWidth: '95vw',
        width: '60rem',
      })
      .afterClosed()
      .pipe(
        filter((confirmed) => confirmed === true),
        switchMap(() => {
          this.saving.set(true);
          return this.service.save(this.name, {
            // Sem mudança no texto, vai o original: o navegador troca as quebras de linha e isso criaria uma versão.
            content: this.contentChanged() ? this.content() : (prompt.content ?? ''),
            description: this.description().trim() || null,
            expectedRevision: prompt.revision,
          });
        }),
      )
      .subscribe({
        next: (result) => {
          this.saving.set(false);
          this.conflict.set(false);
          this.show(result.prompt);
          this.notice.set(OUTCOME_MESSAGES[result.outcome]);
        },
        error: (error) => {
          this.saving.set(false);
          this.conflict.set(this.errors.code(error) === 'ai_prompt.conflict');
          this.error.set(this.errors.message(error));
        },
      });
  }

  /** Depois de um conflito: troca a base pela versão nova e mantém o que a pessoa digitou. */
  loadNewVersion(): void {
    this.service.get(this.name).subscribe({
      next: (prompt) => {
        const content = this.contentChanged() ? this.content() : savedContent(prompt);
        const description = this.descriptionChanged()
          ? this.description()
          : savedDescription(prompt);
        this.show(prompt);
        this.content.set(content);
        this.description.set(description);
        this.conflict.set(false);
        this.error.set(null);
        this.notice.set(
          'Versão nova carregada. O seu texto foi mantido; salve para conferir as diferenças.',
        );
      },
      error: (error) => this.error.set(this.errors.message(error)),
    });
  }

  private show(prompt: AiPromptDetail): void {
    this.prompt.set(prompt);
    this.content.set(savedContent(prompt));
    this.description.set(savedDescription(prompt));
  }
}

/** Texto salvo como o `<textarea>` o devolve, só com `\n`. */
function savedContent(prompt: AiPromptDetail | null): string {
  return (prompt?.content ?? '').replace(/\r\n?/g, '\n');
}

function savedDescription(prompt: AiPromptDetail | null): string {
  return (prompt?.description ?? '').trim();
}
