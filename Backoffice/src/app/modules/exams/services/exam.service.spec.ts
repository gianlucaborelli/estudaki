import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ExamService } from './exam.service';

describe('ExamService', () => {
  let service: ExamService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(ExamService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('returns the publication summary', () => {
    let result: unknown;
    service.publishPublicNotice('notice-1').subscribe((value) => (result = value));

    const request = http.expectOne('/api/exams/notice-1/publication');
    expect(request.request.method).toBe('POST');
    request.flush({ questionCount: 3, indexNowQueued: true });

    expect(result).toEqual({ questionCount: 3, indexNowQueued: true });
  });

  it('resubmits a question to IndexNow', () => {
    service.resubmitQuestionToIndexNow('notice-1', 'question-1').subscribe();

    const request = http.expectOne('/api/exams/notice-1/questions/question-1/indexnow');
    expect(request.request.method).toBe('POST');
    expect(request.request.withCredentials).toBe(true);
    request.flush(null, { status: 202, statusText: 'Accepted' });
  });
});
