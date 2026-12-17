import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { AnalyticsService } from './analytics.service';

describe('AnalyticsService', () => {
  let service: AnalyticsService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [AnalyticsService, provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(AnalyticsService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('requests visits with the selected period', () => {
    service.getVisits('2026-01-01', '2026-01-07').subscribe();

    const request = http.expectOne(
      '/api/backoffice/analytics/visits?from=2026-01-01&to=2026-01-07',
    );
    expect(request.request.method).toBe('GET');
    request.flush({});
  });

  it('requests the questions dashboard without period parameters for all time', () => {
    service.getQuestions().subscribe();

    const request = http.expectOne('/api/backoffice/analytics/questions');
    expect(request.request.method).toBe('GET');
    request.flush({});
  });
});
