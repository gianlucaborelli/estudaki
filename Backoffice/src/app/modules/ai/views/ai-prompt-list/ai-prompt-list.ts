import { Component, inject, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ApiErrorService } from '../../../../core/services/api-error.service';
import { MATERIAL_MODULES } from '../../../../shared/imports/material.imports';
import {
  AI_PROMPT_STATUS_LABELS,
  AiPromptStatus,
  AiPromptSummary,
  formatDateTime,
  promptPurpose,
  promptWarning,
  shortHash,
  UNKNOWN_AUTHOR_LABEL,
} from '../../models/ai-prompt';
import { AiPromptService } from '../../services/ai-prompt.service';

/** Tela "Prompts": os prompts que o sistema usa e a versão em uso de cada um. */
@Component({
  imports: [RouterLink, ...MATERIAL_MODULES],
  selector: 'app-ai-prompt-list',
  styleUrl: './ai-prompt-list.css',
  templateUrl: './ai-prompt-list.html',
})
export class AiPromptList implements OnInit {
  private readonly service = inject(AiPromptService);
  private readonly errors = inject(ApiErrorService);

  readonly prompts = signal<AiPromptSummary[]>([]);
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);

  readonly columns = ['name', 'purpose', 'version', 'inUseSince', 'status', 'actions'];
  readonly statusLabel = (status: AiPromptStatus) => AI_PROMPT_STATUS_LABELS[status];
  readonly unknownAuthor = UNKNOWN_AUTHOR_LABEL;
  readonly purpose = promptPurpose;
  readonly warning = promptWarning;
  readonly shortHash = shortHash;
  readonly formatDateTime = formatDateTime;

  ngOnInit(): void {
    this.service.list().subscribe({
      next: (prompts) => {
        this.prompts.set(prompts);
        this.loading.set(false);
      },
      error: (error) => {
        this.loading.set(false);
        this.error.set(this.errors.inlineMessage(error));
      },
    });
  }
}
