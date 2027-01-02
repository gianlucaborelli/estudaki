import { Component, computed, inject, OnInit, signal, WritableSignal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MatDialog } from '@angular/material/dialog';
import { ActivatedRoute, Router } from '@angular/router';
import { filter, Observable, switchMap } from 'rxjs';
import { ApiErrorService } from '../../../../core/services/api-error.service';
import { FieldErrorStateMatcher } from '../../../../shared/forms/field-error-state-matcher';
import { MATERIAL_MODULES } from '../../../../shared/imports/material.imports';
import { ExamCategoryPipe } from '../../../../shared/pipes/exam-category.pipe';
import { ExamCategory } from '../../../exams/models/exam-category';
import { AiPromptDetail, AiPromptSaveOutcome, AiPromptSaveResult } from '../../models/ai-prompt';
import { MAX_COMPLEMENT_TITLE_LENGTH } from '../../models/ai-prompt-complement';
import { AiPromptComplementService } from '../../services/ai-prompt-complement.service';
import { AiPromptService } from '../../services/ai-prompt.service';
import { parsePromptMarkdown } from '../../services/prompt-markdown';
import { PromptMarkdownView } from '../components/prompt-markdown-view/prompt-markdown-view';
import { SavePromptDialog, SavePromptDialogData } from './save-prompt-dialog';
import { HasUnsavedChanges } from './unsaved-changes.guard';

const MAX_DESCRIPTION_LENGTH = 500;
const PROMPT_FIELDS = ['content', 'description'];
const COMPLEMENT_FIELDS = ['content', 'title', 'category'];

const OUTCOME_MESSAGES: Record<AiPromptSaveOutcome, string> = {
  Created: 'Nova versão em uso.',
  Reused: 'Nova versão em uso.',
  DescriptionUpdated: 'Descrição atualizada.',
  TitleUpdated: 'Título atualizado.',
  Reactivated: 'Prompt reativado.',
  Unchanged: 'O texto não mudou.',
};

/**
 * Editor de um prompt em texto puro, com pré-visualização e confirmação das diferenças. Um complemento
 * (#49) tem título no lugar da descrição; na criação, `name` é o do prompt padrão e `prompt`, o detalhe dele.
 */
@Component({
  host: { '(window:beforeunload)': 'onBeforeUnload($event)' },
  imports: [ExamCategoryPipe, FormsModule, PromptMarkdownView, ...MATERIAL_MODULES],
  selector: 'app-ai-prompt-editor',
  styleUrl: './ai-prompt-editor.css',
  templateUrl: './ai-prompt-editor.html',
})
export class AiPromptEditor implements OnInit, HasUnsavedChanges {
  private readonly service = inject(AiPromptService);
  private readonly complements = inject(AiPromptComplementService);
  private readonly errors = inject(ApiErrorService);
  private readonly dialog = inject(MatDialog);

  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute).snapshot;

  readonly name = this.route.paramMap.get('name') ?? '';
  readonly creating = this.route.data['newComplement'] === true;
  readonly categories = Object.values(ExamCategory);

  /** Prompt como está no servidor: a base das diferenças e da `revision` enviada. */
  readonly prompt = signal<AiPromptDetail | null>(null);
  readonly content = signal('');
  readonly description = signal('');
  readonly title = signal('');
  readonly category = signal<ExamCategory | null>(
    this.categories.find((category) => category === this.route.queryParamMap.get('category')) ??
      null,
  );
  readonly activate = signal(true);
  readonly loading = signal(true);
  readonly saving = signal(false);
  readonly conflict = signal(false);
  readonly error = signal<string | null>(null);
  readonly notice = signal<string | null>(null);
  /** Campos recusados pela API no último envio. */
  readonly fieldErrors = signal<Record<string, string>>({});
  readonly matchers = Object.fromEntries(
    [...PROMPT_FIELDS, ...COMPLEMENT_FIELDS].map((field) => [
      field,
      new FieldErrorStateMatcher(() => !!this.fieldErrors()[field]),
    ]),
  );

  private created = false;

  readonly maxDescriptionLength = MAX_DESCRIPTION_LENGTH;
  readonly maxTitleLength = MAX_COMPLEMENT_TITLE_LENGTH;
  readonly isComplement = computed(() => this.creating || !!this.prompt()?.complement);
  readonly heading = computed(() => {
    const prompt = this.prompt();
    if (this.creating) {
      return `Novo complemento de ${this.name}`;
    }
    const action = prompt?.status === 'NotRegistered' ? 'Cadastrar' : 'Editar';
    return `${action} ${prompt?.complement?.title ?? this.name}`;
  });
  readonly maxLength = computed(() => this.prompt()?.maxLength ?? 0);
  readonly blank = computed(() => this.content().trim() === '');
  readonly tooLong = computed(() => this.content().length > this.maxLength());
  readonly descriptionTooLong = computed(() => this.description().length > MAX_DESCRIPTION_LENGTH);
  readonly unclosedCode = computed(() =>
    parsePromptMarkdown(this.content()).warnings.includes('unclosedCodeBlock'),
  );
  readonly titleLength = computed(() => this.title().trim().length);
  readonly titleTooLong = computed(() => this.titleLength() > MAX_COMPLEMENT_TITLE_LENGTH);
  readonly contentChanged = computed(
    () => this.content() !== (this.creating ? '' : savedContent(this.prompt())),
  );
  readonly titleChanged = computed(() => this.title().trim() !== savedTitle(this.prompt()));
  readonly descriptionChanged = computed(
    () => this.description().trim() !== savedDescription(this.prompt()),
  );
  readonly canSave = computed(
    () =>
      !!this.prompt()?.editable &&
      !this.saving() &&
      !this.blank() &&
      !this.tooLong() &&
      (this.isComplement()
        ? this.titleLength() > 0 && !this.titleTooLong() && (!this.creating || !!this.category())
        : !this.descriptionTooLong()),
  );

  ngOnInit(): void {
    this.service.get(this.name).subscribe({
      next: (prompt) => {
        if (this.creating) {
          this.prompt.set(prompt);
        } else {
          this.show(prompt);
        }
        this.loading.set(false);
      },
      error: (error) => {
        this.loading.set(false);
        this.error.set(this.errors.inlineMessage(error));
      },
    });
  }

  edit(field: WritableSignal<string>, value: string): void {
    field.set(value);
    this.notice.set(null);
  }

  hasUnsavedChanges(): boolean {
    if (this.prompt() === null || this.created) {
      return false;
    }
    return (
      this.contentChanged() ||
      (this.isComplement() ? this.titleChanged() : this.descriptionChanged())
    );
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
    this.fieldErrors.set({});
    if (this.creating) {
      this.createComplement();
      return;
    }
    if (!this.hasUnsavedChanges()) {
      this.notice.set(
        prompt.status === 'Inactive' && !prompt.complement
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
          otherField: prompt.complement ? 'o título' : 'a descrição',
          otherChanged: prompt.complement ? this.titleChanged() : this.descriptionChanged(),
          inactive: !!prompt.complement && prompt.status === 'Inactive',
        },
        maxWidth: '95vw',
        width: '60rem',
      })
      .afterClosed()
      .pipe(
        filter((confirmed) => confirmed === true),
        switchMap(() => {
          this.saving.set(true);
          return this.request(prompt);
        }),
      )
      .subscribe({
        next: (result) => {
          this.saving.set(false);
          this.conflict.set(false);
          this.show(result.prompt);
          this.notice.set(outcomeMessage(result));
        },
        error: (error) => {
          this.saving.set(false);
          this.conflict.set(this.errors.code(error) === 'ai_prompt.conflict');
          if (this.conflict()) {
            this.error.set(this.errors.message(error));
          } else {
            this.showFailure(error);
          }
        },
      });
  }

  private createComplement(): void {
    this.saving.set(true);
    this.complements
      .create({
        prompt: this.name,
        category: this.category()!,
        title: this.title().trim(),
        content: this.content(),
        isActive: this.activate(),
      })
      .subscribe({
        next: (complement) => {
          this.created = true;
          this.router.navigate(['/ai/prompts', complement.name]);
        },
        error: (error) => {
          this.saving.set(false);
          this.showFailure(error);
        },
      });
  }

  private showFailure(error: unknown): void {
    this.fieldErrors.set(this.errors.fieldErrors(error));
    this.errors.notify(error, this.isComplement() ? COMPLEMENT_FIELDS : PROMPT_FIELDS);
  }

  private request(prompt: AiPromptDetail): Observable<AiPromptSaveResult> {
    // Sem mudança no texto, vai o original: o navegador troca as quebras de linha e isso criaria uma versão.
    const content = this.contentChanged() ? this.content() : (prompt.content ?? '');
    const expectedRevision = prompt.revision;
    return prompt.complement
      ? this.complements.save(this.name, { title: this.title().trim(), content, expectedRevision })
      : this.service.save(this.name, {
          content,
          description: this.description().trim() || null,
          expectedRevision,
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
        const title = this.titleChanged() ? this.title() : savedTitle(prompt);
        this.show(prompt);
        this.title.set(title);
        this.content.set(content);
        this.description.set(description);
        this.conflict.set(false);
        this.error.set(null);
        this.notice.set(
          'Versão nova carregada. O seu texto foi mantido; salve para conferir as diferenças.',
        );
      },
      error: (error) => this.errors.notify(error),
    });
  }

  private show(prompt: AiPromptDetail): void {
    this.prompt.set(prompt);
    this.content.set(savedContent(prompt));
    this.description.set(savedDescription(prompt));
    this.title.set(savedTitle(prompt));
  }
}

function outcomeMessage({ outcome, prompt }: AiPromptSaveResult): string {
  const newVersion = outcome === 'Created' || outcome === 'Reused';
  return newVersion && prompt.complement && prompt.status === 'Inactive'
    ? 'Nova versão salva. O complemento continua inativo.'
    : OUTCOME_MESSAGES[outcome];
}

/** Texto salvo como o `<textarea>` o devolve, só com `\n`. */
function savedContent(prompt: AiPromptDetail | null): string {
  return (prompt?.content ?? '').replace(/\r\n?/g, '\n');
}

function savedDescription(prompt: AiPromptDetail | null): string {
  return (prompt?.description ?? '').trim();
}

function savedTitle(prompt: AiPromptDetail | null): string {
  return prompt?.complement?.title ?? '';
}
