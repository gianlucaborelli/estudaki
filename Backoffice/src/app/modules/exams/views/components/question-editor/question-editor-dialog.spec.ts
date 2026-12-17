import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { ExamService } from '../../../services/exam.service';
import { QuestionEditorDialog } from './question-editor-dialog';
import { QuestionEditorDialogData } from './question-editor-dialog-data';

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
});
