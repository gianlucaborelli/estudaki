import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MAT_DIALOG_DATA } from '@angular/material/dialog';
import { of, Subject, throwError } from 'rxjs';
import { apiError, snackbarMessages } from '../../../../../shared/testing/api-error.fixture';
import { ReviewCounts, ReviewProgress, ReviewStreamEvent } from '../../../models/question-review';
import { QuestionReviewService } from '../../../services/question-review.service';
import { QuestionReviewDialog } from './question-review-dialog';
import { QuestionReviewDialogData } from './question-review-dialog-data';

const counts = (overrides: Partial<ReviewCounts> = {}): ReviewCounts => ({
  pending: 0,
  failed: 0,
  awaitingDecision: 0,
  decided: 0,
  none: 2,
  ...overrides,
});

const progress = (): ReviewProgress => ({
  counts: counts(),
  questions: [
    { questionId: 'q2', questionNumber: 2, latestReviewId: null, status: 'None', error: null },
    { questionId: 'q1', questionNumber: null, latestReviewId: null, status: 'None', error: null },
    {
      questionId: '507f1f77bcf86cd799439011',
      questionNumber: 45,
      latestReviewId: null,
      status: 'None',
      error: null,
    },
    {
      questionId: '507f1f77bcf86cd799439099',
      questionNumber: null,
      latestReviewId: null,
      status: 'None',
      error: null,
    },
  ],
});

describe('QuestionReviewDialog', () => {
  let fixture: ComponentFixture<QuestionReviewDialog>;
  let component: QuestionReviewDialog;
  let events: Subject<ReviewStreamEvent>;
  let service: {
    getProgress: ReturnType<typeof vi.fn>;
    events: ReturnType<typeof vi.fn>;
    requestPublicNoticeReview: ReturnType<typeof vi.fn>;
    getReview: ReturnType<typeof vi.fn>;
  };

  beforeEach(async () => {
    events = new Subject<ReviewStreamEvent>();
    service = {
      getProgress: vi.fn(() => of(progress())),
      events: vi.fn(() => events),
      requestPublicNoticeReview: vi.fn((_: string, dryRun: boolean) =>
        of(
          dryRun
            ? { total: 2, sent: 2, skippedInProgress: 0, failedToSend: 0 }
            : { total: 2, sent: 1, skippedInProgress: 1, failedToSend: 0 },
        ),
      ),
      getReview: vi.fn(),
    };

    await TestBed.configureTestingModule({
      imports: [QuestionReviewDialog],
      providers: [
        { provide: QuestionReviewService, useValue: service },
        {
          provide: MAT_DIALOG_DATA,
          useValue: {
            publicNoticeId: 'n1',
            // Só a página aberta da tabela: as outras questões dependem do número vindo da API.
            questionNumbers: { q1: 1, q2: 2 },
          } satisfies QuestionReviewDialogData,
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(QuestionReviewDialog);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('loads the progress sorted by question number and subscribes to the events', () => {
    expect(service.getProgress).toHaveBeenCalledWith('n1');
    expect(service.events).toHaveBeenCalledWith('n1');
    expect(component.questions().map((item) => item.questionId)).toEqual([
      'q1',
      'q2',
      '507f1f77bcf86cd799439011',
      '507f1f77bcf86cd799439099',
    ]);
    const [first, , outsidePage, unnumbered] = component.questions();
    expect(component.questionLabel(first)).toBe('Questão 1');
    expect(component.questionLabel(outsidePage)).toBe('Questão 45');
    expect(component.questionLabel(unnumbered)).toBe('Questão sem número (439099)');
  });

  it('updates the right question and the counters on review-updated', () => {
    events.next({
      type: 'review-updated',
      data: {
        reviewId: 'r1',
        questionId: 'q2',
        status: 'AwaitingDecision',
        error: null,
        counts: counts({ awaitingDecision: 1, none: 1 }),
      },
    });

    const q2 = component.questions().find((item) => item.questionId === 'q2')!;
    const q1 = component.questions().find((item) => item.questionId === 'q1')!;
    expect(q2.status).toBe('AwaitingDecision');
    expect(q2.latestReviewId).toBe('r1');
    expect(q1.status).toBe('None');
    expect(component.counts().awaitingDecision).toBe(1);
  });

  it('reloads the progress on every (re)connection', () => {
    events.next({ type: 'open' });
    events.next({ type: 'open' });

    expect(service.getProgress).toHaveBeenCalledTimes(3);
  });

  it('asks for confirmation with the counts before sending', () => {
    component.askReviewAll();

    expect(service.requestPublicNoticeReview).toHaveBeenCalledWith('n1', true);
    expect(component.confirmation()).toEqual({
      total: 2,
      sent: 2,
      skippedInProgress: 0,
      failedToSend: 0,
    });

    component.confirmReviewAll();

    expect(service.requestPublicNoticeReview).toHaveBeenLastCalledWith('n1', false);
    expect(component.confirmation()).toBeNull();
    expect(component.message()).toContain('1 enviada(s)');
    expect(component.message()).toContain('1 pulada(s)');
  });

  it.each([
    ['counting', () => component.askReviewAll()],
    ['sending', () => component.confirmReviewAll()],
  ])('warns when %s fails', (_, action) => {
    const messages = snackbarMessages();
    service.requestPublicNoticeReview.mockReturnValue(
      throwError(() => apiError('public_notice.not_found', 'Edital não encontrado.')),
    );
    action();
    expect(messages()).toEqual(['Edital não encontrado.']);
    expect(component.message()).toBeNull();
    expect(component.isSending()).toBe(false);
  });

  it('shows in the dialog why the progress could not be loaded', () => {
    service.getProgress.mockReturnValue(
      throwError(() => apiError('public_notice.not_found', 'Edital não encontrado.')),
    );
    component.loadProgress();
    expect(component.message()).toBe('Edital não encontrado.');
  });

  it('cancelling the confirmation does not send', () => {
    component.askReviewAll();
    component.cancelReviewAll();

    expect(service.requestPublicNoticeReview).toHaveBeenCalledTimes(1);
    expect(component.confirmation()).toBeNull();
  });

  it('closes the event stream when destroyed', () => {
    fixture.destroy();

    expect(events.observed).toBe(false);
  });
});
