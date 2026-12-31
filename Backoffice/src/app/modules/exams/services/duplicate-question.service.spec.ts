import { HttpErrorResponse, provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { DuplicateQuestionService } from './duplicate-question.service';

describe('DuplicateQuestionService', () => {
  let service: DuplicateQuestionService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(DuplicateQuestionService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('asks for the groups at the chosen level', () => {
    service.getGroups('n1', 75).subscribe();
    const request = http.expectOne('/api/exams/n1/duplicate-questions?minimumSimilarity=75');
    expect(request.request.method).toBe('GET');
    request.flush({ minimumSimilarity: 75, questionCount: 0, groups: [] });
  });

  it('unwraps the comparison', () => {
    const received = vi.fn();
    service.compare('n1', 'q1', ['q1', 'q2']).subscribe(received);
    const request = http.expectOne('/api/exams/n1/duplicate-questions/comparison');
    expect(request.request.body).toEqual({ referenceQuestionId: 'q1', questionIds: ['q1', 'q2'] });
    request.flush({ questions: [] });
    expect(received).toHaveBeenCalledWith([]);
  });

  it('sends the unification', () => {
    const body = { keptQuestionId: 'q1', questions: [], confirmedPublishedQuestionIds: ['q2'] };
    service.unify('n1', body).subscribe();
    const request = http.expectOne('/api/exams/n1/duplicate-questions/unification');
    expect(request.request.body).toEqual(body);
    request.flush({ questionId: 'q1', examCount: 2, removedCount: 1 });
  });

  it('reads the questions of an error and tolerates any other body', () => {
    const error = (body: unknown) => new HttpErrorResponse({ status: 409, error: body });
    expect(service.errorQuestionIds(error({ questionIds: ['q2'] }))).toEqual(['q2']);
    expect(service.errorQuestionIds(error('boom'))).toEqual([]);
    expect(service.errorQuestionIds(new Error('x'))).toEqual([]);
  });
});
