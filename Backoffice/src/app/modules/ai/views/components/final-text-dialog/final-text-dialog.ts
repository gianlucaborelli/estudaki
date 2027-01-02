import { Component, inject, OnInit, signal } from '@angular/core';
import { MAT_DIALOG_DATA } from '@angular/material/dialog';
import { ApiErrorService } from '../../../../../core/services/api-error.service';
import { MATERIAL_MODULES } from '../../../../../shared/imports/material.imports';
import { ExamCategoryPipe } from '../../../../../shared/pipes/exam-category.pipe';
import { ExamCategory } from '../../../../exams/models/exam-category';
import { shortHash } from '../../../models/ai-prompt';
import { AiPromptPreview } from '../../../models/ai-prompt-complement';
import { AiPromptComplementService } from '../../../services/ai-prompt-complement.service';
import { PromptMarkdownView } from '../prompt-markdown-view/prompt-markdown-view';

export interface FinalTextDialogData {
  prompt: string;
  category: ExamCategory;
}

/** Texto exato que uma consulta da categoria enviaria agora, só para leitura. */
@Component({
  imports: [ExamCategoryPipe, PromptMarkdownView, ...MATERIAL_MODULES],
  selector: 'app-final-text-dialog',
  templateUrl: './final-text-dialog.html',
})
export class FinalTextDialog implements OnInit {
  private readonly service = inject(AiPromptComplementService);
  private readonly errors = inject(ApiErrorService);

  readonly data = inject<FinalTextDialogData>(MAT_DIALOG_DATA);
  readonly preview = signal<AiPromptPreview | null>(null);
  readonly error = signal<string | null>(null);
  readonly shortHash = shortHash;

  ngOnInit(): void {
    this.service.preview(this.data.prompt, this.data.category).subscribe({
      next: (preview) => this.preview.set(preview),
      error: (error) => this.error.set(this.errors.inlineMessage(error)),
    });
  }
}
