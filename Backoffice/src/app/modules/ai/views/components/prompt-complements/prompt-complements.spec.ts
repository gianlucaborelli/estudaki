import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { provideRouter, Router } from '@angular/router';
import { of, Subject, throwError } from 'rxjs';
import { complementCategoriesFixture } from '../../../../../shared/testing/ai-prompt.fixture';
import { ExamCategory } from '../../../../exams/models/exam-category';
import { AiPromptComplementCategory } from '../../../models/ai-prompt-complement';
import { AiPromptComplementService } from '../../../services/ai-prompt-complement.service';
import { FinalTextDialog } from '../final-text-dialog/final-text-dialog';
import { PromptComplements } from './prompt-complements';

describe('PromptComplements', () => {
  let fixture: ComponentFixture<PromptComplements>;
  let service: Record<'list' | 'setActive' | 'reorder', ReturnType<typeof vi.fn>>;
  let confirmed: boolean;
  const dialog = { open: vi.fn((..._args: unknown[]) => ({ afterClosed: () => of(confirmed) })) };

  const element = () => fixture.nativeElement as HTMLElement;
  const text = () => element().textContent ?? '';
  const items = () => Array.from(element().querySelectorAll<HTMLElement>('.complement'));
  const button = (label: string, parent: HTMLElement = element()) =>
    Array.from(parent.querySelectorAll<HTMLButtonElement>('button')).find((item) =>
      item.textContent?.includes(label),
    )!;
  async function click(label: string, parent?: HTMLElement): Promise<void> {
    button(label, parent).click();
    await fixture.whenStable();
  }

  async function create(defaultInUse = true): Promise<void> {
    await TestBed.configureTestingModule({
      imports: [PromptComplements],
      providers: [
        provideRouter([]),
        { provide: AiPromptComplementService, useValue: service },
        { provide: MatDialog, useValue: dialog },
      ],
    }).compileComponents();
    fixture = TestBed.createComponent(PromptComplements);
    fixture.componentRef.setInput('prompt', 'review-question');
    fixture.componentRef.setInput('defaultInUse', defaultInUse);
    await fixture.whenStable();
  }

  function reordered(): AiPromptComplementCategory {
    const category = complementCategoriesFixture()[0];
    return { ...category, orderRevision: 6, complements: [...category.complements].reverse() };
  }

  beforeEach(() => {
    confirmed = true;
    dialog.open.mockClear();
    service = {
      list: vi.fn(() => of(complementCategoriesFixture())),
      setActive: vi.fn(() => of({})),
      reorder: vi.fn(() => of(reordered())),
    };
  });

  it('lists the complements by category', async () => {
    await create();

    expect(service.list).toHaveBeenCalledWith('review-question');
    expect(text()).toContain('Exame da Ordem');
    expect(text()).not.toContain('ENEM');
    expect(items()).toHaveLength(2);
    expect(items()[0].querySelector('a')).toBeNull();
    expect(items()[0].textContent).toContain('Ativo');
    expect(items()[0].textContent).toContain('111111111111');
    expect(items()[0].textContent).toContain('ana@example.com');
    expect(items()[1].textContent).toContain('Inativo');
  });

  it.each([
    ['Ver', '/ai/prompts/c1'],
    ['Editar', '/ai/prompts/c1/edit'],
  ])('goes to the complement on %s', async (label, url) => {
    await create();
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);

    await click(label, items()[0]);

    expect(String(navigate.mock.calls[0][0])).toBe(url);
  });

  it('adds a complement after choosing the category', async () => {
    await create();

    await click('Adicionar complemento');

    const options = Array.from(
      document.querySelectorAll<HTMLAnchorElement>('.mat-mdc-menu-panel a'),
    );
    expect(options.map((option) => option.textContent?.trim())).toEqual(['Exame da Ordem', 'ENEM']);
    expect(options[1].getAttribute('href')).toBe(
      '/ai/prompts/review-question/complements/new?category=NationalExam',
    );
  });

  it('says when no category has complements', async () => {
    service.list.mockReturnValue(of([complementCategoriesFixture()[1]]));
    await create();

    expect(element().querySelectorAll('.category')).toHaveLength(0);
    expect(text()).toContain('Nenhum complemento. As revisões usam só o prompt padrão.');
  });

  it('warns when the default prompt is not in use', async () => {
    await create(false);

    expect(text()).toContain('Os complementos só são usados quando o prompt padrão está em uso.');
  });

  it('turns a complement on or off only after confirming', async () => {
    await create();

    confirmed = false;
    await click('Desativar', items()[0]);
    expect(service.setActive).not.toHaveBeenCalled();

    confirmed = true;
    await click('Desativar', items()[0]);
    expect(service.setActive).toHaveBeenLastCalledWith('c1', {
      isActive: false,
      expectedRevision: 3,
    });
    expect(service.list).toHaveBeenCalledTimes(2);

    await click('Ativar', items()[1]);
    expect(service.setActive).toHaveBeenLastCalledWith('c2', {
      isActive: true,
      expectedRevision: 7,
    });
  });

  it('moves a complement right away, except past the ends', async () => {
    await create();
    expect(button('Mover para cima', items()[0]).disabled).toBe(true);
    expect(button('Mover para baixo', items()[1]).disabled).toBe(true);
    expect(button('Mover para baixo', items()[0]).getAttribute('aria-label')).toBe(
      'Mover para baixo: Áreas da OAB',
    );

    await click('Mover para baixo', items()[0]);

    expect(service.reorder).toHaveBeenCalledWith({
      prompt: 'review-question',
      category: ExamCategory.BarExam,
      names: ['c2', 'c1'],
      expectedRevision: 5,
    });
    expect(items()[0].textContent).toContain('Formato da FGV');
    expect(service.list).toHaveBeenCalledTimes(1);
  });

  it('does not accept another move while one is being saved', async () => {
    const response = new Subject<AiPromptComplementCategory>();
    service.reorder.mockReturnValue(response);
    await create();

    await click('Mover para baixo', items()[0]);
    expect(button('Mover para cima', items()[1]).disabled).toBe(true);

    response.next(reordered());
    response.complete();
    await fixture.whenStable();
    expect(button('Mover para cima', items()[1]).disabled).toBe(false);
  });

  it('shows the current list and the reason when the order changed meanwhile', async () => {
    service.reorder.mockReturnValue(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 409,
            error: { code: 'ai_prompt_complement.order_conflict' },
          }),
      ),
    );
    await create();

    await click('Mover para baixo', items()[0]);

    expect(text()).toContain('A lista de complementos mudou');
    expect(service.list).toHaveBeenCalledTimes(2);
  });

  it('opens the final text of a category', async () => {
    await create();

    await click('Ver texto final');

    expect(dialog.open).toHaveBeenCalledWith(
      FinalTextDialog,
      expect.objectContaining({
        data: { prompt: 'review-question', category: ExamCategory.BarExam },
      }),
    );
  });
});
