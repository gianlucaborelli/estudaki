import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiErrorService } from '../../../../core/services/api-error.service';
import { MATERIAL_MODULES } from '../../../../shared/imports/material.imports';
import { PublicNotice } from '../../../exams/models/publicNotice';
import { ExamService } from '../../../exams/services/exam.service';
import {
  AI_CONSULTATION_TYPE_LABELS,
  AiConsultationType,
  AiUsageReport,
  publicNoticeReference,
} from '../../models/ai-usage';
import { AiUsageService } from '../../services/ai-usage.service';

/** Quantidade de editais carregados para o filtro. */
const PUBLIC_NOTICE_PAGE_SIZE = 200;

/** Tela "Uso de IA": consumo de tokens por período, tipo de consulta, modelo e edital. */
@Component({
  imports: [FormsModule, ...MATERIAL_MODULES],
  selector: 'app-ai-usage',
  styleUrl: './ai-usage.css',
  templateUrl: './ai-usage.html',
})
export class AiUsage implements OnInit {
  private readonly usage = inject(AiUsageService);
  private readonly exams = inject(ExamService);
  private readonly errors = inject(ApiErrorService);

  from = AiUsage.dateValue(AiUsage.daysAgo(29));
  to = AiUsage.dateValue(new Date());
  type: AiConsultationType | '' = '';
  model = '';
  publicNoticeId = '';

  readonly report = signal<AiUsageReport | null>(null);
  readonly models = signal<string[]>([]);
  readonly publicNotices = signal<PublicNotice[]>([]);
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);

  readonly typeLabels = AI_CONSULTATION_TYPE_LABELS;
  readonly types = Object.keys(AI_CONSULTATION_TYPE_LABELS) as AiConsultationType[];
  readonly dayColumns = ['date', 'model', 'consultations', 'inputTokens', 'outputTokens'];
  readonly modelColumns = ['model', 'consultations', 'inputTokens', 'outputTokens'];

  ngOnInit(): void {
    this.exams.getPubicNoticeList(1, PUBLIC_NOTICE_PAGE_SIZE).subscribe({
      next: (page) => this.publicNotices.set(page.items),
      error: (error) => this.error.set(this.errors.inlineMessage(error)),
    });
    this.load();
  }

  load(): void {
    if (!this.from || !this.to || this.from > this.to) {
      this.error.set('Informe um período válido.');
      return;
    }

    this.loading.set(true);
    this.error.set(null);
    this.usage
      .getUsage({
        from: this.from,
        to: this.to,
        type: this.type || null,
        model: this.model || null,
        reference: this.publicNoticeId ? publicNoticeReference(this.publicNoticeId) : null,
      })
      .subscribe({
        next: (report) => {
          this.report.set(report);
          // O filtro de modelo mostra os modelos do período, sem depender do modelo escolhido.
          this.models.set(report.models);
          this.loading.set(false);
        },
        error: (error) => {
          this.report.set(null);
          this.loading.set(false);
          this.error.set(this.errors.inlineMessage(error));
        },
      });
  }

  publicNoticeLabel(notice: PublicNotice): string {
    return [
      notice.number,
      notice.year,
      notice.contractingOrganization ?? notice.examinerOrganization,
    ]
      .filter((part) => part !== null && part !== undefined && part !== '')
      .join(' · ');
  }

  formatNumber(value: number): string {
    return new Intl.NumberFormat('pt-BR').format(value);
  }

  formatDate(value: string): string {
    const [year, month, day] = value.split('-');
    return `${day}/${month}/${year}`;
  }

  modelLabel(model: string | null): string {
    return model ?? 'Sem modelo';
  }

  private static daysAgo(days: number): Date {
    const date = new Date();
    date.setDate(date.getDate() - days);
    return date;
  }

  private static dateValue(date: Date): string {
    const year = date.getFullYear();
    const month = String(date.getMonth() + 1).padStart(2, '0');
    const day = String(date.getDate()).padStart(2, '0');
    return `${year}-${month}-${day}`;
  }
}
