import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { of, Subject, throwError } from 'rxjs';
import { apiError, snackbarMessages } from '../../../../../../shared/testing/api-error.fixture';
import { DuplicateQuestion, QuestionComparison } from '../../../../models/duplicate-question';
import { Exam } from '../../../../models/exam';
import { DuplicateQuestionService } from '../../../../services/duplicate-question.service';
import { DuplicateGroup } from './duplicate-group';

const question = (id: string, isPublished = false): DuplicateQuestion => ({
  questionId: id,
  isPublished,
  contentHash: `analysis-${id}`,
  exams: [{ examId: `exam-${id}`, questionNumber: 5 }],
});

const comparison = (id: string): QuestionComparison => ({
  questionId: id,
  contentHash: `shown-${id}`,
  statement: {
    parts: [
      { kind: 'equal', text: 'Assinale a ' },
      { kind: 'removed', text: 'correta' },
      { kind: 'inserted', text: 'incorreta' },
    ],
    images: ['https://example.com/figura.png'],
  },
  alternatives: [
    { referenceOption: 'A', option: 'C', parts: [{ kind: 'equal', text: 'Brasília' }], images: [] },
  ],
});

const problem = (code: string, questionIds: string[] = []) =>
  throwError(() => apiError(code, 'Mensagem da API.', { questionIds }));

describe('DuplicateGroup', () => {
  let fixture: ComponentFixture<DuplicateGroup>;
  let component: DuplicateGroup;
  const dialog = { open: vi.fn() };
  const service = {
    compare: vi.fn(),
    unify: vi.fn(),
    errorQuestionIds: DuplicateQuestionService.prototype.errorQuestionIds,
  };
  const unified = vi.fn();
  const questionsChanged = vi.fn();

  const text = () => (fixture.nativeElement as HTMLElement).textContent ?? '';
  const unifyButton = () =>
    (fixture.nativeElement as HTMLElement).querySelector<HTMLButtonElement>(
      '.actions button:last-child',
    )!;
  const confirmWith = (answer: boolean) =>
    dialog.open.mockReturnValue({ afterClosed: () => of(answer) });
  const ids = () => component.questions().map((item) => item.questionId);

  function create(questions: DuplicateQuestion[], words: string[] = [], orderDiffers = false) {
    fixture = TestBed.createComponent(DuplicateGroup);
    component = fixture.componentInstance;
    fixture.componentRef.setInput('publicNoticeId', 'n1');
    fixture.componentRef.setInput(
      'exams',
      ['1', '2', '3'].map((id) => ({ id: `exam-${id}`, position: `Cargo ${id}` }) as Exam),
    );
    fixture.componentRef.setInput('group', {
      similarity: 97,
      excerpt: 'Assinale a correta',
      alternativeOrderDiffers: orderDiffers,
      invertedMeaningWords: words,
      questions,
    });
    component.unified.subscribe(unified);
    component.questionsChanged.subscribe(questionsChanged);
    fixture.detectChanges();
  }

  beforeEach(async () => {
    vi.resetAllMocks();
    service.compare.mockImplementation((_: string, __: string, list: string[]) =>
      of(list.map(comparison)),
    );
    await TestBed.configureTestingModule({
      imports: [DuplicateGroup],
      providers: [{ provide: DuplicateQuestionService, useValue: service }],
    })
      .overrideProvider(MatDialog, { useValue: dialog })
      .compileComponents();
  });

  it('opens without a chosen version and compares with the first question', () => {
    create([question('1'), question('2')]);
    expect(component.keptId()).toBeNull();
    expect(unifyButton().disabled).toBe(true);
    expect(service.compare).toHaveBeenCalledWith('n1', '1', ['1', '2']);
    expect(text()).toContain('97% de similaridade');
    expect(text()).toContain('Cargo 2, nº 5');
  });

  it('highlights the differences and shows the images', () => {
    create([question('1'), question('2')]);
    const element = fixture.nativeElement as HTMLElement;
    expect(element.querySelector('del')?.textContent).toBe('correta');
    expect(element.querySelector('ins')?.getAttribute('aria-label')).toContain('incorreta');
    expect(element.querySelector('img')?.src).toBe('https://example.com/figura.png');
    expect(text()).toContain('(A na referência)');
  });

  it('shows the meaning alert and the order only as information', () => {
    create([question('1'), question('2')], ['correta', 'incorreta'], true);
    const element = fixture.nativeElement as HTMLElement;
    expect(element.querySelector('.alert')?.textContent).toContain('correta, incorreta');
    expect(element.querySelector('.info')?.textContent).toContain('ordem diferente');
  });

  it('does not alert when only the order differs', () => {
    create([question('1'), question('2')], [], true);
    expect((fixture.nativeElement as HTMLElement).querySelector('.alert')).toBeNull();
  });

  it('compares with the chosen version', () => {
    create([question('1'), question('2')]);
    component.choose('2');
    fixture.detectChanges();
    expect(service.compare).toHaveBeenLastCalledWith('n1', '2', ['1', '2']);
    expect(unifyButton().disabled).toBe(false);
  });

  it('waits for the differences before allowing the unification', () => {
    create([question('1'), question('2')]);
    service.compare.mockReturnValue(new Subject());
    component.choose('2');
    expect(component.canUnify()).toBe(false);
  });

  it('withdrawing the chosen version undoes the choice and keeps the original notices', () => {
    create([question('1'), question('2'), question('3')], ['não']);
    component.choose('2');
    component.withdraw('2');
    fixture.detectChanges();
    expect(component.keptId()).toBeNull();
    expect(ids()).toEqual(['1', '3']);
    expect(text()).toContain('97% de similaridade');
    expect(text()).toContain('referem-se ao grupo original');
  });

  it('cannot unify a group with a single question', () => {
    create([question('1'), question('2')]);
    component.choose('1');
    component.withdraw('2');
    expect(component.canUnify()).toBe(false);
  });

  it('does nothing when the confirmation is cancelled', () => {
    create([question('1'), question('2')]);
    component.choose('1');
    confirmWith(false);
    component.askUnify();
    expect(service.unify).not.toHaveBeenCalled();
  });

  it('unifies with the text that was shown', () => {
    create([question('1'), question('2')]);
    component.choose('1');
    confirmWith(true);
    service.unify.mockReturnValue(of({ questionId: '1', examCount: 2, removedCount: 1 }));
    component.askUnify();
    expect(service.unify).toHaveBeenCalledWith('n1', {
      keptQuestionId: '1',
      questions: [
        { questionId: '1', contentHash: 'shown-1' },
        { questionId: '2', contentHash: 'shown-2' },
      ],
      confirmedPublishedQuestionIds: [],
    });
    expect(unified).toHaveBeenCalledWith(1);
  });

  it('warns only about the published questions that will be removed', () => {
    create([question('1', true), question('2', true), question('3')]);
    component.choose('1');
    confirmWith(true);
    service.unify.mockReturnValue(of({ questionId: '1', examCount: 3, removedCount: 2 }));
    component.askUnify();
    expect(dialog.open.mock.calls[0][1].data.published).toEqual(['Cargo 2, nº 5']);
    expect(service.unify.mock.calls[0][1].confirmedPublishedQuestionIds).toEqual(['2']);
  });

  it('asks again when a question was published after the analysis', () => {
    create([question('1'), question('2')]);
    component.choose('1');
    dialog.open
      .mockReturnValueOnce({ afterClosed: () => of(true) })
      .mockReturnValueOnce({ afterClosed: () => of(false) });
    service.unify.mockReturnValue(problem('question_unification.published_not_confirmed', ['2']));
    component.askUnify();
    expect(dialog.open).toHaveBeenCalledTimes(2);
    expect(dialog.open.mock.calls[1][1].data.published).toEqual(['Cargo 2, nº 5']);
    expect(service.unify).toHaveBeenCalledTimes(1);
  });

  it('asks for a new check when the text changed', () => {
    const messages = snackbarMessages();
    create([question('1'), question('2')]);
    component.choose('1');
    confirmWith(true);
    service.unify.mockReturnValue(problem('question_unification.content_changed', ['2']));
    service.compare.mockClear();
    component.askUnify();
    expect(component.keptId()).toBeNull();
    expect(service.compare).toHaveBeenCalledTimes(1);
    expect(messages()).toEqual(['Mensagem da API.']);
    expect(unified).not.toHaveBeenCalled();
  });

  it('repeats an interrupted unification only with the remaining questions', () => {
    create([question('1'), question('2'), question('3')]);
    component.choose('1');
    confirmWith(true);
    service.unify.mockReturnValueOnce(problem('question_unification.incomplete', ['3']));
    component.askUnify();
    fixture.detectChanges();
    expect(questionsChanged).toHaveBeenCalled();
    expect(ids()).toEqual(['1', '3']);
    expect(unifyButton().textContent).toContain('Tentar de novo');

    service.unify.mockReturnValue(of({ questionId: '1', examCount: 3, removedCount: 1 }));
    component.askUnify();
    expect(
      service.unify.mock.calls[1][1].questions.map((item: DuplicateQuestion) => item.questionId),
    ).toEqual(['1', '3']);
    expect(unified).toHaveBeenCalledWith(1);
  });

  it('allows reloading the differences after a failure', () => {
    vi.spyOn(console, 'error').mockImplementation(() => undefined);
    service.compare.mockReturnValueOnce(throwError(() => new HttpErrorResponse({ status: 500 })));
    create([question('1'), question('2')]);
    component.choose('1');
    expect(component.canUnify()).toBe(false);
    component.reloadComparison();
    expect(component.message()).toBeNull();
    expect(component.canUnify()).toBe(true);
  });

  it('keeps the group and warns about any other error', () => {
    const messages = snackbarMessages();
    create([question('1'), question('2')]);
    component.choose('1');
    confirmWith(true);
    service.unify.mockReturnValue(problem('question_unification.question_missing', ['2']));
    component.askUnify();
    fixture.detectChanges();
    expect(ids()).toEqual(['1', '2']);
    expect(messages()).toEqual(['Mensagem da API.']);
  });
});
