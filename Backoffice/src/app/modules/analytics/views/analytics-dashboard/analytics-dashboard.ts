import { DatePipe, NgTemplateOutlet } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { forkJoin } from 'rxjs';
import { ApiErrorService } from '../../../../core/services/api-error.service';
import { MATERIAL_MODULES } from '../../../../shared/imports/material.imports';
import { AnalyticsService } from '../../services/analytics.service';
import { AnalyticsQuestions, AnalyticsVisits } from '../../models/analytics.models';

type Period = '7' | '30' | '90' | 'all' | 'custom';

@Component({
  imports: [DatePipe, FormsModule, NgTemplateOutlet, ...MATERIAL_MODULES],
  selector: 'app-analytics-dashboard',
  styleUrl: './analytics-dashboard.css',
  templateUrl: './analytics-dashboard.html',
})
export class AnalyticsDashboard {
  private analyticsService = inject(AnalyticsService);
  private readonly errors = inject(ApiErrorService);

  period: Period = '30';
  from = '';
  to = '';
  activeTab = 0;
  loading = signal(false);
  error = signal('');
  visits = signal<AnalyticsVisits | null>(null);
  questions = signal<AnalyticsQuestions | null>(null);

  constructor() {
    this.load();
  }

  load(): void {
    const range = this.getRange();
    if (!range.valid) {
      this.error.set('Informe um intervalo de datas válido.');
      return;
    }

    this.loading.set(true);
    this.error.set('');
    forkJoin({
      visits: this.analyticsService.getVisits(range.from, range.to),
      questions: this.analyticsService.getQuestions(range.from, range.to),
    }).subscribe({
      next: (data) => {
        this.visits.set(data.visits);
        this.questions.set(data.questions);
        this.loading.set(false);
      },
      error: (error) => {
        this.error.set(this.errors.inlineMessage(error));
        this.loading.set(false);
      },
    });
  }

  onPeriodChanged(): void {
    if (this.period !== 'custom') {
      this.from = '';
      this.to = '';
      this.load();
    }
  }

  max(values: number[]): number {
    return Math.max(...values, 1);
  }

  formatNumber(value: number): string {
    return new Intl.NumberFormat('pt-BR', { maximumFractionDigits: 2 }).format(value);
  }

  private getRange(): { from?: string; to?: string; valid: boolean } {
    if (this.period === 'all') {
      return { valid: true };
    }
    if (this.period === 'custom') {
      return {
        from: this.from || undefined,
        to: this.to || undefined,
        valid: !!this.from && !!this.to && this.from <= this.to,
      };
    }

    const end = new Date();
    const start = new Date(end);
    start.setDate(start.getDate() - Number(this.period) + 1);
    return {
      from: this.dateValue(start),
      to: this.dateValue(end),
      valid: true,
    };
  }

  private dateValue(date: Date): string {
    const year = date.getFullYear();
    const month = String(date.getMonth() + 1).padStart(2, '0');
    const day = String(date.getDate()).padStart(2, '0');
    return `${year}-${month}-${day}`;
  }
}
