import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, Subject, throwError } from 'rxjs';
import { ReviewChange, ReviewDetail, ReviewUpdatedEvent } from '../../../../models/question-review';
import { QuestionReviewService } from '../../../../services/question-review.service';
import { ReviewPanel } from './review-panel';

const change = (
  id: string,
  removed: string,
  inserted: string,
  labels: string[] = [],
): ReviewChange => ({
  id,
  removed,
  inserted,
  start: 0,
  contextBefore: 'esforços com os ',
  contextAfter: ' países',
  labels,
  decision: null,
});

const detail = (overrides: Partial<ReviewDetail> = {}): ReviewDetail => ({
  reviewId: 'r1',
  questionId: 'q1',
  publicNoticeId: 'n1',
  status: 'AwaitingDecision',
  error: null,
  requestedBy: 'u1',
  requestedAt: '2026-12-19T10:00:00Z',
  completedAt: '2026-12-19T10:01:00Z',
  decidedAt: null,
  summary: 'Erros de OCR',
  prompts: null,
  defects: [{ type: 'OCR', description: 'Letra trocada', severity: 'Média' }],
  items: [
    {
      field: 'statement',
      kind: 'Statement',
      before: '<p>Qual e a pena?</p>',
      after: '<p>Qual é a pena?</p>',
      state: 'Pending',
      typographyOnly: false,
      supportUsageCount: null,
      decidedBy: null,
      decidedAt: null,
      changes: [change('c1', 'o ', ''), change('c2', 'UniãoEuropéia', 'União Européia')],
      hiddenChanges: [{ removed: 'x', inserted: 'y', note: 'Está no caderno oficial.' }],
    },
    {
      field: 'support:s1',
      kind: 'Support',
      before: '<p>Texto</p>',
      after: '<p>Texto.</p>',
      state: 'Outdated',
      typographyOnly: true,
      supportUsageCount: 3,
      decidedBy: null,
      decidedAt: null,
      changes: [change('c3', '\u201D', '"', ['curly-double-quote>straight-double-quote'])],
      hiddenChanges: [],
    },
  ],
  ...overrides,
});

describe('ReviewPanel', () => {
  let fixture: ComponentFixture<ReviewPanel>;
  let component: ReviewPanel;
  let updates: Subject<ReviewUpdatedEvent>;
  let service: Record<string, ReturnType<typeof vi.fn>>;

  async function create(latestReviewId: string | null = 'r1') {
    updates = new Subject<ReviewUpdatedEvent>();
    service = {
      getReview: vi.fn(() => of(detail())),
      decide: vi.fn(() => of(detail({ status: 'Decided' }))),
      requestQuestionReview: vi.fn(() => of({ reviewId: 'r2', status: 'Pending' })),
      getHistory: vi.fn(() => of([])),
      getNotes: vi.fn(() => of([])),
    };

    await TestBed.configureTestingModule({
      imports: [ReviewPanel],
      providers: [{ provide: QuestionReviewService, useValue: service }],
    }).compileComponents();

    fixture = TestBed.createComponent(ReviewPanel);
    component = fixture.componentInstance;
    fixture.componentRef.setInput('questionId', 'q1');
    fixture.componentRef.setInput('latestReviewId', latestReviewId);
    fixture.componentRef.setInput('status', latestReviewId ? 'AwaitingDecision' : 'None');
    fixture.componentRef.setInput('updates', updates);
    fixture.detectChanges();
  }

  const buttons = () =>
    Array.from((fixture.nativeElement as HTMLElement).querySelectorAll('button'));

  it('renders each change highlighted, with accept only for pending items and no bulk action', async () => {
    await create();

    expect(service['getReview']).toHaveBeenCalledWith('r1');
    const element = fixture.nativeElement as HTMLElement;
    expect(element.textContent).toContain('usado por 3 questões');
    expect(element.textContent).toContain('Desatualizado');
    expect(element.querySelectorAll('.change').length).toBe(3);
    expect(element.querySelector('.change del')?.textContent).toBe('o·');
    expect(Array.from(element.querySelectorAll('ins')).map((ins) => ins.textContent)).toContain(
      'União·Européia',
    );
    // Two changes of the pending item can be accepted; the outdated one cannot.
    expect(buttons().filter((b) => b.textContent?.trim() === 'Aceitar').length).toBe(2);
    expect(buttons().some((b) => /tudo|todos/i.test(b.textContent ?? ''))).toBe(false);
  });

  it('shows the typography labels and the hidden repeated suggestions', async () => {
    await create();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('aspas curvas → aspas retas');
    expect(text).toContain('Só pontuação/tipografia');
    expect(text).toContain('1 sugestão repetida escondida');
    expect(text).toContain('Está no caderno oficial.');
  });

  it('confirms an item only when every change is decided, sending each decision and note', async () => {
    await create();
    const changed = vi.fn();
    component.changed.subscribe(changed);
    const item = component.detail()!.items[0];

    component.choose(item, item.changes[1], 'accept');
    expect(component.canConfirm(item)).toBe(false);

    component.choose(item, item.changes[0], 'note');
    expect(component.canConfirm(item)).toBe(false);
    component.setNote(item, item.changes[0], '   ');
    expect(component.canConfirm(item)).toBe(false);
    component.setNote(item, item.changes[0], '  Está assim no caderno oficial. ');
    expect(component.canConfirm(item)).toBe(true);

    component.confirm(item);

    expect(service['decide']).toHaveBeenCalledWith('r1', 'statement', [
      { changeId: 'c1', decision: 'Rejected', note: 'Está assim no caderno oficial.' },
      { changeId: 'c2', decision: 'Accepted' },
    ]);
    expect(component.detail()!.status).toBe('Decided');
    expect(changed).toHaveBeenCalled();
    expect(component.choice(item, item.changes[0])).toBeNull();
  });

  it('only lets an outdated item be rejected', async () => {
    await create();
    const outdated = component.detail()!.items[1];

    component.choose(outdated, outdated.changes[0], 'accept');
    expect(component.choice(outdated, outdated.changes[0])).toBeNull();

    component.choose(outdated, outdated.changes[0], 'reject');
    component.confirm(outdated);
    expect(service['decide']).toHaveBeenCalledWith('r1', 'support:s1', [
      { changeId: 'c3', decision: 'Rejected' },
    ]);
  });

  it('shows the translated error and reloads when the item was already decided', async () => {
    await create();
    service['decide'].mockReturnValue(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 409,
            error: { code: 'question_review.item_already_decided' },
          }),
      ),
    );

    const item = component.detail()!.items[0];
    item.changes.forEach((c) => component.choose(item, c, 'reject'));
    component.confirm(item);

    expect(component.message()).toBe('Este item já foi decidido por outra pessoa.');
    expect(service['getReview']).toHaveBeenCalledTimes(2);
  });

  it('reloads when the open review is updated by the stream', async () => {
    await create();

    updates.next({
      reviewId: 'r1',
      questionId: 'q1',
      status: 'Decided',
      error: null,
      counts: {} as never,
    });
    updates.next({
      reviewId: 'r9',
      questionId: 'other',
      status: 'Decided',
      error: null,
      counts: {} as never,
    });

    expect(service['getReview']).toHaveBeenCalledTimes(2);
  });

  it('offers a review for a question never reviewed, and translates the conflict', async () => {
    await create(null);

    expect(service['getReview']).not.toHaveBeenCalled();
    expect(component.canRequestReview()).toBe(true);

    service['requestQuestionReview'].mockReturnValue(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 409,
            error: { code: 'question_review.already_in_progress' },
          }),
      ),
    );
    component.requestReview();
    expect(component.message()).toBe('Esta questão já tem uma revisão em andamento.');
  });

  it('opens an older review read-only and goes back to the latest', async () => {
    await create();
    service['getReview'].mockReturnValue(of(detail({ reviewId: 'r0' })));

    component.openHistoryEntry({
      reviewId: 'r0',
      status: 'AwaitingDecision',
      error: null,
      requestedBy: 'u1',
      requestedAt: '2026-12-18T10:00:00Z',
      completedAt: null,
      decidedAt: null,
      acceptedCount: 0,
      rejectedCount: 0,
      partiallyAcceptedCount: 0,
    });
    fixture.detectChanges();

    expect(component.isReadOnly()).toBe(true);
    const buttons = Array.from((fixture.nativeElement as HTMLElement).querySelectorAll('button'));
    expect(buttons.some((b) => b.textContent?.includes('Aceitar'))).toBe(false);

    service['getReview'].mockReturnValue(of(detail()));
    component.backToLatest();
    expect(component.isReadOnly()).toBe(false);
  });

  it('disables the history when the question was never reviewed', async () => {
    await create(null);

    const history = Array.from(
      (fixture.nativeElement as HTMLElement).querySelectorAll('button'),
    ).find((b) => b.textContent?.includes('Histórico')) as HTMLButtonElement;
    expect(history.disabled).toBe(true);
  });

  it('loads the history and the review notes on demand', async () => {
    await create();
    service['getNotes'].mockReturnValue(
      of([
        {
          id: 'n1',
          field: 'statement',
          targetType: 'QuestionSupport',
          removed: 'o ',
          inserted: '',
          contextBefore: 'com os ',
          contextAfter: 'países',
          note: 'Está assim no caderno oficial.',
          reviewId: 'r0',
          createdBy: 'ana',
          createdAt: '2026-12-19T10:00:00Z',
        },
      ]),
    );

    component.toggleHistory();
    fixture.detectChanges();

    expect(service['getHistory']).toHaveBeenCalledWith('q1');
    expect(service['getNotes']).toHaveBeenCalledWith('q1');
    expect(component.history()).toEqual([]);
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Está assim no caderno oficial.');
    expect(text).toContain('Texto de apoio');
  });

  describe('prompts used (#49)', () => {
    const prompts = () =>
      (fixture.nativeElement as HTMLElement)
        .querySelector('.prompts')
        ?.textContent?.replace(/\s+/g, ' ')
        .trim();

    async function open(value: ReviewDetail['prompts'], reviewId = 'r1') {
      await create();
      service['getReview'].mockReturnValue(of(detail({ reviewId, prompts: value })));
      fixture.componentRef.setInput('latestReviewId', 'r2');
      fixture.detectChanges();
      await fixture.whenStable();
      fixture.detectChanges();
    }

    const complements = [
      { title: 'Áreas da OAB', hash: 'b'.repeat(64) },
      { title: 'Formato da FGV', hash: 'c'.repeat(64) },
    ];

    // With `r1` the panel shows an earlier review, as when it is opened from the history.
    it.each(['r2', 'r1'])('lists the prompts in the order sent (review %s)', async (reviewId) => {
      await open({ name: 'review-question', hash: 'a'.repeat(64), complements }, reviewId);

      expect(prompts()).toContain('Prompts usados: review-question (aaaaaaaaaaaa)');
      expect(
        Array.from((fixture.nativeElement as HTMLElement).querySelectorAll('.prompts ol li')).map(
          (item) => item.textContent?.trim(),
        ),
      ).toEqual(['Áreas da OAB (bbbbbbbbbbbb)', 'Formato da FGV (cccccccccccc)']);
    });

    it('says when only the default prompt was used', async () => {
      await open({ name: 'review-question', hash: 'a'.repeat(64), complements: [] });

      expect(prompts()).toContain('Só o prompt padrão foi usado.');
    });

    it('shows nothing without a record', async () => {
      await open(null);

      expect(prompts()).toBeUndefined();
    });
  });
});
