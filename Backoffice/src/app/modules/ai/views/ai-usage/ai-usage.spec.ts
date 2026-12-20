import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { ExamService } from '../../../exams/services/exam.service';
import { AiUsageReport } from '../../models/ai-usage';
import { AiUsageService } from '../../services/ai-usage.service';
import { AiUsage } from './ai-usage';

const report: AiUsageReport = {
  consultations: 3,
  failed: 1,
  inputTokens: 1200,
  outputTokens: 300,
  byDay: [
    { date: '2026-12-19', model: 'gpt-x', consultations: 3, inputTokens: 1200, outputTokens: 300 },
  ],
  byModel: [{ model: 'gpt-x', consultations: 3, inputTokens: 1200, outputTokens: 300 }],
  models: ['gpt-x'],
};

describe('AiUsage', () => {
  let fixture: ComponentFixture<AiUsage>;
  let component: AiUsage;
  let usage: { getUsage: ReturnType<typeof vi.fn> };

  beforeEach(async () => {
    usage = { getUsage: vi.fn(() => of(report)) };
    await TestBed.configureTestingModule({
      imports: [AiUsage],
      providers: [
        { provide: AiUsageService, useValue: usage },
        {
          provide: ExamService,
          useValue: {
            getPubicNoticeList: vi.fn(() =>
              of({ items: [{ id: 'n1', number: '01/2026', year: 2026 }] }),
            ),
          },
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(AiUsage);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('loads the last 30 days and shows the totals', () => {
    expect(usage.getUsage).toHaveBeenCalledTimes(1);
    expect(component.report()).toEqual(report);
    expect(component.models()).toEqual(['gpt-x']);
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('1.200');
  });

  it('sends the public notice as a reference', () => {
    component.publicNoticeId = 'n1';
    component.model = 'gpt-x';
    component.load();

    expect(usage.getUsage).toHaveBeenLastCalledWith(
      expect.objectContaining({ reference: 'publicNotice:n1', model: 'gpt-x', type: null }),
    );
  });

  it('does not call the API with an inverted period', () => {
    component.from = '2026-12-31';
    component.to = '2026-12-01';
    component.load();

    expect(usage.getUsage).toHaveBeenCalledTimes(1);
    expect(component.error()).toBe('Informe um período válido.');
  });

  it('translates the API error', () => {
    usage.getUsage.mockReturnValue(
      throwError(
        () => new HttpErrorResponse({ status: 400, error: { code: 'ai_usage.invalid_period' } }),
      ),
    );

    component.load();

    expect(component.error()).toBe('Período inválido. Escolha até um ano.');
  });
});
