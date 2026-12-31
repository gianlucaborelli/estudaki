import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { HttpErrorResponse } from '@angular/common/http';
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
    getQuestionsByExamId: vi.fn(() => of({ items: [], totalItems: 0 })),
  };

  const publicNotice = (isPublished: boolean) =>
    ({ id: 'notice-1', isPublished, exams: [] }) as unknown as PublicNotice;
  const question = (indexNowStatus: Question['indexNowStatus'], isPublished = true) =>
    ({ questionId: 'question-1', isPublished, indexNowStatus }) as Question;

  beforeEach(async () => {
    vi.clearAllMocks();
    await TestBed.configureTestingModule({
      imports: [QuestionsManagerComponent],
      providers: [{ provide: ExamService, useValue: examService }],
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
      component.selectedQuestion = question(status, questionPublished);
      expect(component.canResubmitToIndexNow()).toBe(expected);
    },
  );

  it('resubmits the selected question and marks it as pending', () => {
    examService.resubmitQuestionToIndexNow.mockReturnValue(of(undefined));
    component.publicNotice = publicNotice(true);
    component.selectedQuestion = question('failed');

    component.resubmitToIndexNow();

    expect(examService.resubmitQuestionToIndexNow).toHaveBeenCalledWith('notice-1', 'question-1');
    expect(component.selectedQuestion?.indexNowStatus).toBe('pending');
    expect(component.selectedQuestion?.isPublished).toBe(true);
    expect(component.indexNowMessage()).toContain('reenviada');
  });

  it.each([
    [
      503,
      'A fila do IndexNow está indisponível. A questão foi publicada; tente reenviar mais tarde.',
    ],
    [
      409,
      'Esta questão não precisa ser reenviada: o edital não está publicado ou o IndexNow já confirmou.',
    ],
    [404, 'Questão não encontrada.'],
    [500, 'Não foi possível reenviar a questão ao IndexNow.'],
  ])('shows a Portuguese message for HTTP %i, never the server text', (status, expected) => {
    examService.resubmitQuestionToIndexNow.mockReturnValue(
      throwError(() => new HttpErrorResponse({ status, error: 'Server-side English message' })),
    );
    component.publicNotice = publicNotice(true);
    component.selectedQuestion = question('failed');

    component.resubmitToIndexNow();

    expect(component.selectedQuestion?.indexNowStatus).toBe('failed');
    expect(component.indexNowMessage()).toBe(expected);
  });

  it('reloads the list and clears the selection when the questions changed', () => {
    component.publicNotice = publicNotice(false);
    component.selectedExam = { id: 'exam-1' } as Exam;
    component.selectedQuestion = question(null);

    component.onQuestionsChanged();

    expect(component.selectedQuestion).toBeNull();
    expect(examService.getQuestionsByExamId).toHaveBeenCalledTimes(1);
  });

  it('tells which exam the selected version came from', () => {
    component.publicNotice = {
      ...publicNotice(false),
      exams: [{ id: 'exam-1', position: 'Contador' }],
    } as PublicNotice;
    expect(component.sourceNotice()).toBeNull();
    component.selectedQuestion = { ...question(null), sourceExamId: 'exam-1', examCount: 2 };
    expect(component.sourceNotice()).toContain('Contador');
  });
});
