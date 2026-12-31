import { Component, computed, input } from '@angular/core';
import { diffLines } from '../../../services/text-diff';

/** Diferenças linha a linha entre dois textos. */
@Component({
  selector: 'app-text-diff-view',
  styleUrl: './text-diff-view.css',
  templateUrl: './text-diff-view.html',
})
export class TextDiffView {
  readonly before = input.required<string>();
  readonly after = input.required<string>();

  readonly lines = computed(() => diffLines(this.before(), this.after()));
  readonly changed = computed(() => this.lines().some((line) => line.kind !== 'equal'));
  readonly signs = { equal: ' ', added: '+', removed: '-' };
}
