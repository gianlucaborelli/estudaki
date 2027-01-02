import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { of, Subject, throwError } from 'rxjs';
import {
  apiError,
  snackbarMessages,
  validationError,
} from '../../../../../shared/testing/api-error.fixture';
import { buildQuestion } from '../../../../../shared/testing/question.fixture';
import { Exam } from '../../../models/exam';
import { Question } from '../../../models/question';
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

describe('QuestionEditorDialog saving', () => {
  const dialogRef = { close: vi.fn(), disableClose: false };
  const service = { updateQuestion: vi.fn(), createQuestion: vi.fn() };
  let fixture: ComponentFixture<QuestionEditorDialog>;
  let component: QuestionEditorDialog;
  let messages: () => string[];

  async function open(question?: Question) {
    TestBed.configureTestingModule({
      imports: [QuestionEditorDialog],
      providers: [
        { provide: MatDialogRef, useValue: dialogRef },
        {
          provide: MAT_DIALOG_DATA,
          useValue: {
            question,
            availableQuestionSupports: [],
            examId: 'exam-1',
            publicNoticeId: 'notice-1',
          } satisfies QuestionEditorDialogData,
        },
        { provide: ExamService, useValue: service },
      ],
    });
    messages = snackbarMessages();
    fixture = TestBed.createComponent(QuestionEditorDialog);
    component = fixture.componentInstance;
    await fixture.whenStable();
  }

  const element = () => fixture.nativeElement as HTMLElement;
  const footer = () =>
    Array.from(element().querySelectorAll<HTMLButtonElement>('mat-dialog-actions button'));
  const click = async (label: string) => {
    Array.from(element().querySelectorAll('button'))
      .find((button) => button.textContent?.trim() === label)!
      .click();
    await fixture.whenStable();
  };

  beforeEach(() => {
    vi.resetAllMocks();
    dialogRef.disableClose = false;
    service.updateQuestion.mockReturnValue(of({}));
    service.createQuestion.mockReturnValue(of({}));
    vi.spyOn(console, 'error').mockImplementation(() => undefined);
  });

  afterEach(() => vi.restoreAllMocks());

  const editing = () => buildQuestion();
  const creating = () => undefined;

  describe.each([
    ['editing', editing, service.updateQuestion, 4],
    ['creating', creating, service.createQuestion, 3],
  ])('%s', (_, question, request, reviewedIndex) => {
    beforeEach(() => open(question()));

    it('shows the three buttons in order, without the reviewed notice', () => {
      expect(footer().map((button) => button.textContent?.trim())).toEqual([
        'Cancelar',
        'Salvar como Revisado',
        'Salvar',
      ]);
      expect(element().textContent).not.toContain('já foi revisada');
    });

    it.each([
      ['Salvar', null],
      ['Salvar como Revisado', true],
    ])('%s sends reviewed = %s and closes', async (label, reviewed) => {
      component.question.isNullified = true;
      await click(label);
      expect(request).toHaveBeenCalledTimes(1);
      expect(request.mock.calls[0][reviewedIndex]).toBe(reviewed);
      expect(request.mock.calls[0][reviewedIndex - 1].isNullified).toBe(true);
      expect(dialogRef.close.mock.calls[0][0].isReviewed ?? false).toBe(reviewed === true);
    });

    it('sends nothing when cancelled', async () => {
      await click('Cancelar');
      expect(request).not.toHaveBeenCalled();
      expect(dialogRef.close).toHaveBeenCalledWith();
    });

    it('blocks the buttons while saving', async () => {
      const answer = new Subject<unknown>();
      request.mockReturnValue(answer);
      await click('Salvar');
      expect(footer().every((button) => button.disabled)).toBe(true);
      expect(dialogRef.disableClose).toBe(true);
      component.save(true);
      expect(request).toHaveBeenCalledTimes(1);
      answer.next({});
      expect(dialogRef.close).toHaveBeenCalledTimes(1);
    });

    it('stays open with the content and a message when saving fails', async () => {
      request.mockReturnValue(
        throwError(() => apiError('exam.not_found', 'A prova não existe mais.', { status: 404 })),
      );
      component.question.statement = '<p>Digitado</p>';
      await click('Salvar como Revisado');
      expect(dialogRef.close).not.toHaveBeenCalled();
      expect(messages()).toEqual(['A prova não existe mais.']);
      expect(component.question.statement).toBe('<p>Digitado</p>');
      expect(footer().some((button) => button.disabled)).toBe(false);
      expect(dialogRef.disableClose).toBe(false);

      request.mockReturnValue(of({}));
      await click('Salvar');
      expect(dialogRef.close).toHaveBeenCalledTimes(1);
    });
  });

  describe('with fields refused by the API', () => {
    const fail = (errors: Record<string, string[]>) =>
      service.updateQuestion.mockReturnValue(throwError(() => validationError(errors)));
    const errorTabs = () =>
      Array.from(element().querySelectorAll('.mdc-tab'))
        .filter((tab) => tab.querySelector('.tab-error'))
        .map((tab) => tab.textContent?.trim().split(/\s+/)[0]);

    beforeEach(() =>
      open(
        buildQuestion({
          choices: ['A', 'B'].map((option) => ({
            option,
            isCorrect: false,
            explanation: option,
            contentBlocks: [],
          })),
        }),
      ),
    );

    it('highlights the number, the statement and the tab of each error', async () => {
      fail({
        'question.questionNumber': ['Número inválido.'],
        'question.statement': ['Enunciado vazio.'],
        'question.choices[1].explanation': ['Alternativa vazia.'],
      });
      await click('Salvar');

      expect(messages()).toEqual(['Há campos inválidos.']);
      expect(element().querySelector('mat-error')?.textContent).toContain('Número inválido.');
      expect(element().querySelector('.field-error')?.textContent).toContain('Enunciado vazio.');
      expect(errorTabs()).toEqual(['Enunciado', 'Alternativas']);
      expect(component.choiceError(0)).toBeNull();
      expect(component.choiceError(1)).toBe('Alternativa vazia.');
    });

    it('puts in the notice the fields that are not on the screen', async () => {
      fail({ 'question.statement': ['Enunciado vazio.'], examId: ['Prova inválida.'] });
      await click('Salvar');
      expect(messages()).toEqual(['Há campos inválidos. Prova inválida.']);
    });

    it('drops the messages of the alternatives when they change places', async () => {
      fail({
        'question.statement': ['Enunciado vazio.'],
        'question.choices[1].explanation': ['Alternativa vazia.'],
      });
      await click('Salvar');
      component.moveChoiceUp(1);
      expect(component.hasChoiceError()).toBe(false);
      expect(component.statementError()).toBe('Enunciado vazio.');
    });

    it('clears the highlights on the next try', async () => {
      fail({ 'question.statement': ['Enunciado vazio.'] });
      await click('Salvar');
      service.updateQuestion.mockReturnValue(new Subject());
      await click('Salvar');
      expect(element().querySelector('.field-error')).toBeNull();
      expect(errorTabs()).toEqual([]);
    });
  });

  describe('with a reviewed question', () => {
    beforeEach(async () => {
      await open(buildQuestion({ isReviewed: true }));
    });

    const sent = () => service.updateQuestion.mock.calls[0][4];

    it('tells it was reviewed and keeps the mark when saving', async () => {
      expect(element().textContent).toContain('Esta questão já foi revisada.');
      await click('Salvar');
      expect(sent()).toBeNull();
      expect(dialogRef.close.mock.calls[0][0].isReviewed).toBe(true);
    });

    it('removes the mark only when saving', async () => {
      await click('Remover marcação');
      expect(element().textContent).toContain('A marcação de revisada será removida ao salvar.');
      expect(service.updateQuestion).not.toHaveBeenCalled();
      await click('Salvar');
      expect(sent()).toBe(false);
      expect(dialogRef.close.mock.calls[0][0].isReviewed).toBe(false);
    });

    it('can undo the removal', async () => {
      await click('Remover marcação');
      await click('Desfazer');
      await click('Salvar');
      expect(sent()).toBeNull();
    });

    it('marks it again when saved as reviewed after the removal', async () => {
      await click('Remover marcação');
      await click('Salvar como Revisado');
      expect(sent()).toBe(true);
    });

    it('discards the removal when cancelled', async () => {
      await click('Remover marcação');
      await click('Cancelar');
      expect(service.updateQuestion).not.toHaveBeenCalled();
    });
  });
});
