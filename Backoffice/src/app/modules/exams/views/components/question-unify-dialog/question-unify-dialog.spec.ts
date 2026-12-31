import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MAT_DIALOG_DATA } from '@angular/material/dialog';
import { of, Subject, throwError } from 'rxjs';
import { DuplicateQuestionGroups } from '../../../models/duplicate-question';
import { Exam } from '../../../models/exam';
import { DuplicateQuestionService } from '../../../services/duplicate-question.service';
import { QuestionUnifyDialog } from './question-unify-dialog';

const result = (groupCount: number, questionCount = 10): DuplicateQuestionGroups => ({
  minimumSimilarity: 90,
  questionCount,
  groups: Array.from({ length: groupCount }, (_, index) => ({
    similarity: 99 - index,
    excerpt: `Enunciado do grupo ${index + 1}`,
    alternativeOrderDiffers: false,
    invertedMeaningWords: [],
    questions: ['a', 'b'].map((exam) => ({
      questionId: `${index}${exam}`,
      isPublished: false,
      contentHash: 'h',
      exams: [{ examId: exam, questionNumber: index + 1 }],
    })),
  })),
});

describe('QuestionUnifyDialog', () => {
  let fixture: ComponentFixture<QuestionUnifyDialog>;
  let component: QuestionUnifyDialog;
  const service = { getGroups: vi.fn(), compare: vi.fn(), unify: vi.fn() };
  let exams: Exam[];

  const text = () => {
    fixture.detectChanges();
    return ((fixture.nativeElement as HTMLElement).textContent ?? '').replace(/\s+/g, ' ');
  };

  function create() {
    TestBed.configureTestingModule({
      imports: [QuestionUnifyDialog],
      providers: [
        { provide: DuplicateQuestionService, useValue: service },
        { provide: MAT_DIALOG_DATA, useValue: { publicNoticeId: 'n1', exams } },
      ],
    });
    fixture = TestBed.createComponent(QuestionUnifyDialog);
    component = fixture.componentInstance;
    fixture.detectChanges();
  }

  beforeEach(() => {
    vi.resetAllMocks();
    service.compare.mockReturnValue(of([]));
    exams = [
      { id: 'a', position: 'Contador' },
      { id: 'b', position: 'Analista' },
    ] as Exam[];
  });

  it('starts at 90% and shows the analysis in progress', () => {
    service.getGroups.mockReturnValue(new Subject());
    create();
    expect(service.getGroups).toHaveBeenCalledWith('n1', 90);
    expect(component.levels).toEqual([75, 80, 85, 90, 95]);
    expect(text()).toContain('Comparando as questões do edital…');
  });

  it('lists the groups with exams and numbers', () => {
    service.getGroups.mockReturnValue(of(result(2)));
    create();
    expect(text()).toContain('2 grupos');
    expect(text()).toContain('99% de similaridade');
    expect(text()).toContain('Contador, nº 1');
    expect(text()).toContain('Analista, nº 1');
  });

  it('tells when nothing was found at the level', () => {
    service.getGroups.mockReturnValue(of(result(0)));
    create();
    expect(text()).toContain('Nenhuma questão repetida encontrada com 90% de similaridade.');
  });

  it.each([
    ['no questions', 0, 2],
    ['a single exam', 10, 1],
  ])('tells when there is nothing to compare: %s', (_, questionCount, examCount) => {
    exams = exams.slice(0, examCount);
    service.getGroups.mockReturnValue(of(result(0, questionCount)));
    create();
    expect(text()).toContain('não tem questões de provas diferentes');
  });

  it('allows trying again after a failure', () => {
    vi.spyOn(console, 'error').mockImplementation(() => undefined);
    service.getGroups.mockReturnValue(
      throwError(() => new HttpErrorResponse({ status: 500, error: 'English' })),
    );
    create();
    expect(text()).toContain('Tentar de novo');
    expect(text()).not.toContain('English');
    service.getGroups.mockReturnValue(of(result(1)));
    component.analyze();
    expect(text()).toContain('1 grupo');
  });

  it('analyses again at the new level and ignores the late answer of the previous one', () => {
    const late = new Subject<DuplicateQuestionGroups>();
    service.getGroups.mockReturnValueOnce(late).mockReturnValueOnce(of(result(1)));
    create();
    component.changeLevel(75);
    late.next(result(5));
    expect(service.getGroups).toHaveBeenLastCalledWith('n1', 75);
    expect(component.groups().length).toBe(1);
  });

  it('discards the adjustments when the level changes', () => {
    service.getGroups.mockReturnValue(of(result(1)));
    create();
    const before = component.groups()[0].key;
    component.changeLevel(85);
    expect(component.groups()[0].key).not.toBe(before);
  });

  it('removes only the unified group and reports the change', () => {
    service.getGroups.mockReturnValue(of(result(2)));
    create();
    const [first, second] = component.groups();
    expect(component.changed()).toBe(false);
    component.onUnified(first.key, 1);
    expect(component.groups()).toEqual([second]);
    expect(component.changed()).toBe(true);
    expect(text()).toContain('1 cópia excluída');
  });

  const rows = () =>
    Array.from((fixture.nativeElement as HTMLElement).querySelectorAll('.groups tbody tr'));
  const visibleGroup = () =>
    (fixture.nativeElement as HTMLElement).querySelector('app-duplicate-group:not([hidden])');

  it('shows the groups in a table and the first one beside it', () => {
    service.getGroups.mockReturnValue(of(result(3)));
    create();
    fixture.detectChanges();
    expect(rows().length).toBe(3);
    expect(rows()[0].getAttribute('aria-current')).toBe('true');
    expect(rows()[1].textContent).toContain('Enunciado do grupo 2');
    expect(rows()[1].textContent).toContain('Contador, nº 2 e mais 1 prova');
    expect(visibleGroup()?.textContent).toContain('Contador, nº 1');
    expect(service.compare).toHaveBeenCalledTimes(1);
  });

  it('opens the chosen group and keeps the adjustments of the previous one', () => {
    service.getGroups.mockReturnValue(of(result(2)));
    create();
    fixture.detectChanges();
    const first = visibleGroup();
    rows()[1].querySelector('button')!.click();
    fixture.detectChanges();
    expect(visibleGroup()).not.toBe(first);
    expect(visibleGroup()?.textContent).toContain('Contador, nº 2');
    rows()[0].querySelector('button')!.click();
    fixture.detectChanges();
    expect(visibleGroup()).toBe(first);
    expect(service.compare).toHaveBeenCalledTimes(2);
  });

  it('goes to the next group after a unification, or to the previous one at the end', () => {
    service.getGroups.mockReturnValue(of(result(3)));
    create();
    const [first, second, third] = component.groups();
    component.select(second.key);
    component.onUnified(second.key, 1);
    expect(component.selectedKey()).toBe(third.key);
    component.onUnified(third.key, 1);
    expect(component.selectedKey()).toBe(first.key);
    component.onUnified(first.key, 1);
    expect(component.selectedKey()).toBeNull();
    expect(text()).toContain('Todos os grupos deste nível foram unificados.');
  });

  it('stays in the open group when another one finishes', () => {
    service.getGroups.mockReturnValue(of(result(2)));
    create();
    const [first, second] = component.groups();
    component.select(second.key);
    component.onUnified(first.key, 1);
    expect(component.selectedKey()).toBe(second.key);
  });
});
