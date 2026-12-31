import { NgTemplateOutlet } from '@angular/common';
import { Component, computed, input, signal } from '@angular/core';
import { MATERIAL_MODULES } from '../../../../../shared/imports/material.imports';
import { parsePromptMarkdown } from '../../../services/prompt-markdown';

/** Texto de um prompt, formatado ou puro. */
@Component({
  imports: [NgTemplateOutlet, ...MATERIAL_MODULES],
  selector: 'app-prompt-markdown-view',
  styleUrl: './prompt-markdown-view.css',
  templateUrl: './prompt-markdown-view.html',
})
export class PromptMarkdownView {
  readonly text = input.required<string>();

  readonly formatted = signal(true);
  readonly blocks = computed(() => parsePromptMarkdown(this.text()).blocks);
}
