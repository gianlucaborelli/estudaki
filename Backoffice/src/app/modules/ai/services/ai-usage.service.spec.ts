import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { AiUsageService } from './ai-usage.service';

describe('AiUsageService', () => {
  let service: AiUsageService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(AiUsageService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('sends the period and only the filters that were chosen', () => {
    service
      .getUsage({
        from: '2026-12-01',
        to: '2026-12-31',
        type: 'QuestionReview',
        model: null,
        reference: 'publicNotice:n1',
      })
      .subscribe();

    const request = http.expectOne((req) => req.url === '/api/ai/consultations/usage');
    expect(request.request.withCredentials).toBe(true);
    expect(request.request.params.get('from')).toBe('2026-12-01');
    expect(request.request.params.get('to')).toBe('2026-12-31');
    expect(request.request.params.get('type')).toBe('QuestionReview');
    expect(request.request.params.has('model')).toBe(false);
    expect(request.request.params.get('reference')).toBe('publicNotice:n1');
    request.flush({});
  });
});
