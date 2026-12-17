import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { HttpErrorResponse } from '@angular/common/http';
import { ExamService } from '../../../services/exam.service';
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

  it('shows the server message when resubmission fails', () => {
    examService.resubmitQuestionToIndexNow.mockReturnValue(
      throwError(() => new HttpErrorResponse({ status: 503, error: 'Fila indisponível' })),
    );
    component.publicNotice = publicNotice(true);
    component.selectedQuestion = question('failed');

    component.resubmitToIndexNow();

    expect(component.selectedQuestion?.indexNowStatus).toBe('failed');
    expect(component.indexNowMessage()).toBe('Fila indisponível');
  });
});
