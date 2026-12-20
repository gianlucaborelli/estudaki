import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { PLATFORM_ID } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ReviewStreamEvent } from '../models/question-review';
import { QuestionReviewService } from './question-review.service';

/** `EventSource` falso: permite disparar `open` e eventos nomeados. */
export class FakeEventSource extends EventTarget {
  closed = false;
  constructor(readonly url: string) {
    super();
  }
  close(): void {
    this.closed = true;
  }
  open(): void {
    this.dispatchEvent(new Event('open'));
  }
  emit(type: string, data: unknown): void {
    this.dispatchEvent(new MessageEvent(type, { data: JSON.stringify(data) }));
  }
}

describe('QuestionReviewService', () => {
  let service: QuestionReviewService;
  let http: HttpTestingController;

  function setup(platform: 'browser' | 'server' = 'browser') {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: PLATFORM_ID, useValue: platform },
      ],
    });
    service = TestBed.inject(QuestionReviewService);
    http = TestBed.inject(HttpTestingController);
  }

  afterEach(() => http.verify());

  it('requests the review of a public notice', () => {
    setup();
    let result: unknown;
    service.requestPublicNoticeReview('n1', true).subscribe((value) => (result = value));

    const request = http.expectOne('/api/questions/reviews');
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({ publicNoticeId: 'n1', dryRun: true });
    expect(request.request.withCredentials).toBe(true);
    request.flush({ total: 3, sent: 2, skippedInProgress: 1, failedToSend: 0 });

    expect(result).toEqual({ total: 3, sent: 2, skippedInProgress: 1, failedToSend: 0 });
  });

  it('reads the progress of a public notice', () => {
    setup();
    service.getProgress('n 1').subscribe();

    const request = http.expectOne((req) => req.url === '/api/questions/reviews');
    expect(request.request.method).toBe('GET');
    expect(request.request.params.get('publicNoticeId')).toBe('n 1');
    request.flush({ counts: {}, questions: [] });
  });

  it('maps the review, decision, single review and history endpoints', () => {
    setup();
    service.getReview('r1').subscribe();
    http.expectOne('/api/questions/reviews/r1').flush({});

    service
      .decide('r1', 'alternative:B', [
        { changeId: 'c1', decision: 'Accepted' },
        { changeId: 'c2', decision: 'Rejected', note: 'Está no caderno.' },
      ])
      .subscribe();
    const decision = http.expectOne('/api/questions/reviews/r1/decisions');
    expect(decision.request.method).toBe('POST');
    expect(decision.request.body).toEqual({
      field: 'alternative:B',
      changes: [
        { changeId: 'c1', decision: 'Accepted' },
        { changeId: 'c2', decision: 'Rejected', note: 'Está no caderno.' },
      ],
    });
    decision.flush({});

    service.getNotes('q1').subscribe();
    const notes = http.expectOne('/api/questions/q1/review-notes');
    expect(notes.request.method).toBe('GET');
    notes.flush([]);

    service.requestQuestionReview('q1').subscribe();
    const single = http.expectOne('/api/questions/q1/reviews');
    expect(single.request.method).toBe('POST');
    single.flush({ reviewId: 'r2', status: 'Pending' });

    service.getHistory('q1').subscribe();
    const history = http.expectOne(
      (req) => req.method === 'GET' && req.url === '/api/questions/q1/reviews',
    );
    history.flush([]);
  });

  it('emits open on every connection and the review updates, closing on unsubscribe', () => {
    setup();
    let source: FakeEventSource | undefined;
    service.eventSourceFactory = (url) =>
      (source = new FakeEventSource(url)) as unknown as EventSource;
    const events: ReviewStreamEvent[] = [];

    const subscription = service.events('n1').subscribe((event) => events.push(event));
    source!.open();
    source!.emit('review-updated', { reviewId: 'r1', questionId: 'q1', status: 'Decided' });
    source!.open();
    subscription.unsubscribe();

    expect(source!.url).toBe('/api/questions/reviews/events?publicNoticeId=n1');
    expect(events.map((event) => event.type)).toEqual(['open', 'review-updated', 'open']);
    expect(source!.closed).toBe(true);
  });

  it('does not connect during server rendering', () => {
    setup('server');
    const factory = vi.fn();
    service.eventSourceFactory = factory;
    let completed = false;

    service.events('n1').subscribe({ complete: () => (completed = true) });

    expect(factory).not.toHaveBeenCalled();
    expect(completed).toBe(true);
  });
});
