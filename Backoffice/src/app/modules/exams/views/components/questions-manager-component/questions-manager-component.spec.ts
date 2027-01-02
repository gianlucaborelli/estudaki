import { SimpleChange } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { of, throwError } from 'rxjs';
import { buildQuestion } from '../../../../../shared/testing/question.fixture';
import { apiError, snackbarMessages } from '../../../../../shared/testing/api-error.fixture';
import { ExamService } from '../../../services/exam.service';
import { Exam } from '../../../models/exam';
import { PublicNotice } from '../../../models/publicNotice';
import { Question } from '../../../models/question';
import { QuestionsManagerComponent } from './questions-manager-component';

describe('QuestionsManagerComponent', () => {
  let component: QuestionsManagerComponent;
  let fixture: ComponentFixture<QuestionsManagerComponent>;
  const examService = {
    resubmitQuestionToIndexNow: vi.fn(),
    getImagesByPublicNoticeId: vi.fn(() => of([])),
    getQuestionSupportByPublicNoticeIdPaged: vi.fn(() => of({ items: [], totalItems: 0 })),
    getQuestionsByExamId: vi.fn(() => of({ items: [] as Question[], totalItems: 0 })),
  };

  const dialog = { open: vi.fn() };

  const publicNotice = (isPublished: boolean) =>
    ({ id: 'notice-1', isPublished, exams: [] }) as unknown as PublicNotice;
  const question = (indexNowStatus: Question['indexNowStatus'], isPublished = true) =>
    ({ questionId: 'question-1', isPublished, indexNowStatus }) as Question;

  beforeEach(async () => {
    vi.clearAllMocks();
    await TestBed.configureTestingModule({
      imports: [QuestionsManagerComponent],
      providers: [
        { provide: ExamService, useValue: examService },
        { provide: MatDialog, useValue: dialog },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(QuestionsManagerComponent);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it.each([
    [true, 'failed' as const, true, true],
    [true, 'pending' as const, true, true],
    [true, null, false, true],
    [true, 'submitted' as const, true, false],
    [false, 'failed' as const, true, false],
  ])(
    'notice published=%s, status=%s, question published=%s → can resubmit=%s',
    (noticePublished, status, questionPublished, expected) => {
      component.publicNotice = publicNotice(noticePublished);
      component.selectedQuestion.set(question(status, questionPublished));
      expect(component.canResubmitToIndexNow()).toBe(expected);
    },
  );

  it('resubmits the selected question and marks it as pending', () => {
    examService.resubmitQuestionToIndexNow.mockReturnValue(of(undefined));
    component.publicNotice = publicNotice(true);
    component.selectedQuestion.set(question('failed'));

    component.resubmitToIndexNow();

    expect(examService.resubmitQuestionToIndexNow).toHaveBeenCalledWith('notice-1', 'question-1');
    expect(component.selectedQuestion()?.indexNowStatus).toBe('pending');
    expect(component.selectedQuestion()?.isPublished).toBe(true);
    expect(component.indexNowMessage()).toContain('reenviada');
  });

  it('warns with the API message when resubmitting fails', () => {
    const messages = snackbarMessages();
    examService.resubmitQuestionToIndexNow.mockReturnValue(
      throwError(() => apiError('index_now.resubmit_not_allowed', 'Não precisa reenviar.')),
    );
    component.publicNotice = publicNotice(true);
    component.selectedQuestion.set(question('failed'));

    component.resubmitToIndexNow();

    expect(component.selectedQuestion()?.indexNowStatus).toBe('failed');
    expect(component.isResubmitting()).toBe(false);
    expect(component.indexNowMessage()).toBeNull();
    expect(messages()).toEqual(['Não precisa reenviar.']);
  });

  it('warns when the questions, the supports or the images cannot be loaded', () => {
    const messages = snackbarMessages();
    const fail = (detail: string) => () => throwError(() => apiError('a.b', detail)) as never;
    examService.getQuestionsByExamId.mockImplementationOnce(fail('Questões.'));
    examService.getQuestionSupportByPublicNoticeIdPaged.mockImplementationOnce(fail('Apoios.'));
    examService.getImagesByPublicNoticeId.mockImplementationOnce(fail('Imagens.'));
    component.selectedExam = { id: 'exam-1' } as Exam;
    component.publicNotice = publicNotice(false);

    component.onQuestionsChanged();
    component.ngOnChanges({
      publicNotice: new SimpleChange(null, component.publicNotice, false),
    });

    expect(messages().sort()).toEqual(['Apoios.', 'Imagens.', 'Questões.']);
    expect(component.isLoading()).toBe(false);
  });

  it('reloads the list and clears the selection when the questions changed', () => {
    component.publicNotice = publicNotice(false);
    component.selectedExam = { id: 'exam-1' } as Exam;
    component.selectedQuestion.set(question(null));

    component.onQuestionsChanged();

    expect(component.selectedQuestion()).toBeNull();
    expect(examService.getQuestionsByExamId).toHaveBeenCalledTimes(1);
  });

  it('tells which exam the selected version came from', () => {
    component.publicNotice = {
      ...publicNotice(false),
      exams: [{ id: 'exam-1', position: 'Contador' }],
    } as PublicNotice;
    expect(component.sourceNotice()).toBeNull();
    component.selectedQuestion.set({ ...question(null), sourceExamId: 'exam-1', examCount: 2 });
    expect(component.sourceNotice()).toContain('Contador');
  });

  describe('list', () => {
    const choices = (...correct: boolean[]) =>
      correct.map((isCorrect) => ({ option: '', explanation: '', contentBlocks: [], isCorrect }));

    async function show(...questions: Question[]) {
      examService.getQuestionsByExamId.mockReturnValue(
        of({ items: questions, totalItems: questions.length }),
      );
      component.publicNotice = publicNotice(true);
      component.onExamSelected({ id: 'exam-1' } as Exam);
      await fixture.whenStable();
    }

    const cell = (row: number, column: string) =>
      (fixture.nativeElement as HTMLElement).querySelectorAll(`td.mat-column-${column}`)[row];
    const status = (row: number, column: string) => {
      const icon = cell(row, column).querySelector('mat-icon')!;
      return [icon.textContent?.trim(), icon.getAttribute('aria-label'), icon.className];
    };

    it('counts the alternatives and the correct ones', async () => {
      await show(
        buildQuestion({ questionId: '1', choices: choices(false, false, false) }),
        buildQuestion({ questionId: '2', choices: choices(false, true, false) }),
        buildQuestion({ questionId: '3', choices: choices(true, true) }),
        buildQuestion({ questionId: '4', choices: [] }),
        buildQuestion({ questionId: '5', choices: null as unknown as Question['choices'] }),
      );
      const counts = [0, 1, 2, 3, 4].map((row) => [
        cell(row, 'ChoicesCount').textContent?.trim(),
        cell(row, 'CorrectChoicesCount').textContent?.trim(),
      ]);
      expect(counts).toEqual([
        ['3', '0'],
        ['3', '1'],
        ['2', '2'],
        ['0', '0'],
        ['0', '0'],
      ]);
    });

    it('shows with icon and text whether each question is published and reviewed', async () => {
      await show(
        buildQuestion({ questionId: '1', isPublished: true, isReviewed: true }),
        buildQuestion({ questionId: '2', isPublished: false, isReviewed: false }),
        buildQuestion({ questionId: '3', isReviewed: undefined }),
      );
      expect(status(0, 'Published')).toEqual([
        'public',
        'Publicada',
        expect.stringContaining('status-ok'),
      ]);
      expect(status(1, 'Published')).toEqual([
        'public_off',
        'Não publicada',
        expect.stringContaining('status-pending'),
      ]);
      expect(status(0, 'Reviewed').slice(0, 2)).toEqual(['check_circle', 'Revisada']);
      expect(status(1, 'Reviewed').slice(0, 2)).toEqual(['cancel', 'Não revisada']);
      expect(status(2, 'Reviewed').slice(0, 2)).toEqual(['cancel', 'Não revisada']);
    });

    it('highlights only the selected question', async () => {
      await show(buildQuestion({ questionId: '1' }), buildQuestion({ questionId: '2' }));
      component.onQuestionRowClick(component.questionDataSource()[1]);
      await fixture.whenStable();
      const rows = (fixture.nativeElement as HTMLElement).querySelectorAll('tr.mat-mdc-row');
      expect(Array.from(rows).map((row) => row.classList.contains('selected-row'))).toEqual([
        false,
        true,
      ]);
    });

    it('selects the reloaded question after editing', async () => {
      const before = buildQuestion({ statement: 'antes' });
      await show(before);
      component.onQuestionRowClick(before);
      const saved = buildQuestion({ statement: 'depois', isReviewed: true });
      examService.getQuestionsByExamId.mockReturnValue(of({ items: [saved], totalItems: 1 }));
      dialog.open.mockReturnValue({ afterClosed: () => of({ ...saved }) });

      component.openQuestionEditorModal(before);
      await fixture.whenStable();

      expect(component.selectedQuestion()).toBe(saved);
      expect(status(0, 'Reviewed')[1]).toBe('Revisada');
    });

    // The created question comes back without id: editing it again would create a copy.
    it('selects nothing after creating a question', async () => {
      await show(buildQuestion());
      component.onQuestionRowClick(component.questionDataSource()[0]);
      dialog.open.mockReturnValue({ afterClosed: () => of(buildQuestion({ questionId: '' })) });

      component.openQuestionEditorModal(null);

      expect(component.selectedQuestion()).toBeNull();
      expect(examService.getQuestionsByExamId).toHaveBeenCalledTimes(2);
    });

    it('keeps the selection when the editor is cancelled', async () => {
      await show(buildQuestion());
      component.onQuestionRowClick(component.questionDataSource()[0]);
      dialog.open.mockReturnValue({ afterClosed: () => of(undefined) });

      component.openQuestionEditorModal(component.selectedQuestion());

      expect(component.selectedQuestion()?.questionId).toBe('question-1');
      expect(examService.getQuestionsByExamId).toHaveBeenCalledTimes(1);
    });

    it.each([
      ['confirmed', () => of(undefined)],
      // The question is published even when the IndexNow queue is unavailable.
      [
        'queue unavailable',
        () =>
          throwError(() => apiError('index_now.queue_unavailable', 'Fila fora.', { status: 503 })),
      ],
    ])('shows the row as published after resubmitting (%s)', async (_, answer) => {
      await show(buildQuestion());
      // After an edition the selection may be another object than the row.
      component.selectedQuestion.set(buildQuestion());
      examService.resubmitQuestionToIndexNow.mockReturnValue(answer());

      component.resubmitToIndexNow();
      await fixture.whenStable();

      expect(status(0, 'Published')[1]).toBe('Publicada');
      expect(component.selectedQuestion()?.isPublished).toBe(true);
    });

    it('keeps the row as not published when resubmitting fails', async () => {
      await show(buildQuestion());
      component.onQuestionRowClick(component.questionDataSource()[0]);
      examService.resubmitQuestionToIndexNow.mockReturnValue(
        throwError(() => apiError('a.b', 'Falhou.', { status: 503 })),
      );

      component.resubmitToIndexNow();
      await fixture.whenStable();

      expect(status(0, 'Published')[1]).toBe('Não publicada');
    });
  });
});
