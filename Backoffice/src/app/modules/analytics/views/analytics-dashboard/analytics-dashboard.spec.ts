import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { apiError } from '../../../../shared/testing/api-error.fixture';
import { AnalyticsService } from '../../services/analytics.service';
import { AnalyticsQuestions, AnalyticsVisits } from '../../models/analytics.models';
import { AnalyticsDashboard } from './analytics-dashboard';

const visits: AnalyticsVisits = {
  uniqueVisitors: 2,
  totalSessions: 3,
  newVisitors: 1,
  returningVisitors: 1,
  averageSessionsPerVisitor: 1.5,
  returningVisitorPercentage: 50,
  averageViewsPerSession: 1,
  visitorsByDay: [{ date: '2026-12-17T00:00:00', count: 2 }],
  sessionsByDay: [{ date: '2026-12-17T00:00:00', count: 3 }],
  sessionsPerVisitor: [],
};

const questions: AnalyticsQuestions = {
  totalViews: 4,
  searchImpressions: 37,
  totalAttempts: 3,
  distinctViewedQuestions: 2,
  distinctAttemptedQuestions: 2,
  interactionRate: 33.3,
  viewsByDay: [],
  attemptsByDay: [],
  topViewed: [],
  topAttempted: [],
};

describe('AnalyticsDashboard', () => {
  let fixture: ComponentFixture<AnalyticsDashboard>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AnalyticsDashboard],
      providers: [
        {
          provide: AnalyticsService,
          useValue: { getVisits: () => of(visits), getQuestions: () => of(questions) },
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(AnalyticsDashboard);
    fixture.componentInstance.activeTab = 1;
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  });

  it('shows the API message in place of the numbers', () => {
    const service = TestBed.inject(AnalyticsService);
    service.getVisits = () =>
      throwError(() => apiError('analytics.invalid_period', 'Período inválido.', { status: 400 }));
    fixture.componentInstance.load();
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Período inválido.');
  });

  it('shows search impressions apart from question page views', () => {
    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('Impressões na busca');
    expect(text).toContain('37');
    expect(text).toContain('Visualizações da questão');
  });
});
