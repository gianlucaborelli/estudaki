import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { buildQuestion } from '../../../../../shared/testing/question.fixture';
import { Exam } from '../../../models/exam';
import { ExamService } from '../../../services/exam.service';
import { QuestionEditorDialog } from './question-editor-dialog';
import { QuestionEditorDialogData } from './question-editor-dialog-data';
import { ContentEditor } from '../content-editor/content-editor';

describe('QuestionEditorDialog', () => {
  let component: QuestionEditorDialog;
  let fixture: ComponentFixture<QuestionEditorDialog>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [QuestionEditorDialog],
      providers: [
        { provide: MatDialogRef, useValue: { close: vi.fn() } },
        {
          provide: MAT_DIALOG_DATA,
          useValue: {
            availableQuestionSupports: [],
            examId: 'exam-1',
            publicNoticeId: 'notice-1',
          } satisfies QuestionEditorDialogData,
        },
        { provide: ExamService, useValue: {} },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(QuestionEditorDialog);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('opens in creation mode when no question is provided', () => {
    expect(component.isEditing).toBe(false);
    expect(component.dialogTitle).toBe('Adicionar questão');
  });

  // Issue #12: a new question must know its public notice, otherwise the image
  // picker calls /api/exams//contents/images and fails.
  it('creates the new question linked to the public notice and exam of the dialog', () => {
    expect(component.question.publicNoticeId).toBe('notice-1');
    expect(component.question.examId).toBe('exam-1');
  });

  it('passes the public notice of the dialog to every content editor of a new question', () => {
    fixture.detectChanges();

    const editors = fixture.debugElement
      .queryAll(By.directive(ContentEditor))
      .map((debugElement) => debugElement.componentInstance as ContentEditor);

    expect(editors.length).toBeGreaterThan(0);
    editors.forEach((editor) => expect(editor.publicNoticeId()).toBe('notice-1'));
  });

  it('does not mention a source exam for a new question', () => {
    expect(component.sourceNotice).toBeNull();
  });
});

describe('QuestionEditorDialog with a unified question', () => {
  it('tells which exam gives the order of the alternatives', () => {
    TestBed.configureTestingModule({
      imports: [QuestionEditorDialog],
      providers: [
        { provide: MatDialogRef, useValue: { close: vi.fn() } },
        {
          provide: MAT_DIALOG_DATA,
          useValue: {
            question: buildQuestion({ sourceExamId: 'exam-2', examCount: 3 }),
            availableQuestionSupports: [],
            examId: 'exam-1',
            publicNoticeId: 'notice-1',
            exams: [{ id: 'exam-2', position: 'Contador' } as Exam],
          } satisfies QuestionEditorDialogData,
        },
        { provide: ExamService, useValue: {} },
      ],
    });
    const component = TestBed.createComponent(QuestionEditorDialog).componentInstance;
    expect(component.sourceNotice).toContain('Versão da prova: Contador');
  });
});
