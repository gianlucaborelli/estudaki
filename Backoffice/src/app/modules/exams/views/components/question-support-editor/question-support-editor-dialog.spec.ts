import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { of, Subject, throwError } from 'rxjs';
import {
  apiError,
  snackbarMessages,
  validationError,
} from '../../../../../shared/testing/api-error.fixture';
import { PublicNotice } from '../../../models/publicNotice';
import { QuestionSupport } from '../../../models/question';
import { ExamService } from '../../../services/exam.service';
import { QuestionSupportEditorDialog } from './question-support-editor-dialog';

describe('QuestionSupportEditorDialog', () => {
  const dialogRef = { close: vi.fn(), disableClose: false };
  const service = { createQuestionSupport: vi.fn(), updateQuestionSupport: vi.fn() };
  let fixture: ComponentFixture<QuestionSupportEditorDialog>;
  let component: QuestionSupportEditorDialog;
  let messages: () => string[];

  const element = () => fixture.nativeElement as HTMLElement;
  const buttons = () =>
    Array.from(element().querySelectorAll<HTMLButtonElement>('mat-dialog-actions button'));
  const save = async () => {
    buttons()[1].click();
    await fixture.whenStable();
  };

  async function open(questionSupport?: QuestionSupport) {
    TestBed.configureTestingModule({
      imports: [QuestionSupportEditorDialog],
      providers: [
        { provide: MatDialogRef, useValue: dialogRef },
        {
          provide: MAT_DIALOG_DATA,
          useValue: { publicNotice: { id: 'notice-1' } as PublicNotice, questionSupport },
        },
        { provide: ExamService, useValue: service },
      ],
    });
    messages = snackbarMessages();
    fixture = TestBed.createComponent(QuestionSupportEditorDialog);
    component = fixture.componentInstance;
    component.questionSupport.content = '<p>Digitado</p>';
    await fixture.whenStable();
  }

  beforeEach(() => {
    vi.resetAllMocks();
    dialogRef.disableClose = false;
  });

  afterEach(() => vi.restoreAllMocks());

  const support: QuestionSupport = { id: 's1', content: 'x', publicNoticeId: 'notice-1' };

  describe.each([
    ['creating', undefined, service.createQuestionSupport, 'questionSupportDto.content'],
    ['editing', support, service.updateQuestionSupport, 'questionSupport.content'],
  ])('%s', (_, current, request, field) => {
    beforeEach(() => open(current));

    it('closes only after the answer and sends once', async () => {
      const answer = new Subject<unknown>();
      request.mockReturnValue(answer);
      await save();
      component.save();

      expect(request).toHaveBeenCalledTimes(1);
      expect(buttons().every((button) => button.disabled)).toBe(true);
      expect(dialogRef.disableClose).toBe(true);
      expect(dialogRef.close).not.toHaveBeenCalled();

      answer.next({});
      expect(dialogRef.close).toHaveBeenCalledWith(
        expect.objectContaining({ content: '<p>Digitado</p>' }),
      );
    });

    // Issue #3: the failure used to go only to the console, as if it had been saved.
    it('warns and stays open with the content when saving fails', async () => {
      request.mockReturnValue(
        throwError(() => apiError('question_support.not_found', 'O texto de apoio não existe.')),
      );
      await save();

      expect(messages()).toEqual(['O texto de apoio não existe.']);
      expect(dialogRef.close).not.toHaveBeenCalled();
      expect(component.questionSupport.content).toBe('<p>Digitado</p>');
      expect(buttons().some((button) => button.disabled)).toBe(false);
      expect(dialogRef.disableClose).toBe(false);
    });

    it('highlights the content and clears it on the next try', async () => {
      request.mockReturnValue(
        throwError(() => validationError({ [field]: ['O texto de apoio está vazio.'] })),
      );
      await save();

      expect(messages()).toEqual(['Há campos inválidos.']);
      expect(element().querySelector('.field-error')?.textContent).toContain('está vazio');

      request.mockReturnValue(of({}));
      await save();
      expect(element().querySelector('.field-error')).toBeNull();
    });
  });
});
