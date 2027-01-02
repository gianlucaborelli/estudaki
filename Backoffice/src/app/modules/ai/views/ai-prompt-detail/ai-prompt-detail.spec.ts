import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { ActivatedRoute, convertToParamMap, provideRouter, Router } from '@angular/router';
import { BehaviorSubject, of, throwError } from 'rxjs';
import { apiError, snackbarMessages } from '../../../../shared/testing/api-error.fixture';
import { AiPromptDetail as Prompt } from '../../models/ai-prompt';
import {
  complementCategoriesFixture,
  complementFixture,
  HASH_ONE,
  historyFixture,
  promptFixture,
} from '../../../../shared/testing/ai-prompt.fixture';
import { AiPromptComplementService } from '../../services/ai-prompt-complement.service';
import { AiPromptService } from '../../services/ai-prompt.service';
import { AiPromptDetail } from './ai-prompt-detail';

describe('AiPromptDetail', () => {
  let fixture: ComponentFixture<AiPromptDetail>;
  let service: Record<'get' | 'history' | 'version' | 'revert' | 'save', ReturnType<typeof vi.fn>>;
  let complements: Record<'list' | 'setActive' | 'delete', ReturnType<typeof vi.fn>>;
  let params: BehaviorSubject<ReturnType<typeof convertToParamMap>>;
  let confirmed: boolean;
  const dialog = { open: vi.fn((..._args: unknown[]) => ({ afterClosed: () => of(confirmed) })) };

  const element = () => fixture.nativeElement as HTMLElement;
  const text = () => element().textContent ?? '';
  const button = (label: string) =>
    Array.from(element().querySelectorAll<HTMLElement>('button, a')).find((item) =>
      item.textContent?.includes(label),
    );
  async function click(label: string): Promise<void> {
    button(label)!.click();
    await fixture.whenStable();
  }

  async function create(prompt: Prompt = promptFixture()): Promise<void> {
    service.get.mockReturnValue(of(prompt));
    params = new BehaviorSubject(convertToParamMap({ name: prompt.name }));
    await TestBed.configureTestingModule({
      imports: [AiPromptDetail],
      providers: [
        provideRouter([]),
        {
          provide: ActivatedRoute,
          useValue: { paramMap: params },
        },
        { provide: AiPromptService, useValue: service },
        { provide: AiPromptComplementService, useValue: complements },
        { provide: MatDialog, useValue: dialog },
      ],
    }).compileComponents();
    fixture = TestBed.createComponent(AiPromptDetail);
    await fixture.whenStable();
  }

  beforeEach(() => {
    confirmed = true;
    dialog.open.mockClear();
    complements = {
      list: vi.fn(() => of(complementCategoriesFixture())),
      setActive: vi.fn(() => of(complementFixture())),
      delete: vi.fn(() => of(undefined)),
    };
    service = {
      get: vi.fn(),
      history: vi.fn(() => of(historyFixture())),
      version: vi.fn(() =>
        of({
          hash: HASH_ONE,
          content: 'texto antigo',
          createdAt: '2026-12-20T10:00:00Z',
          createdBy: null,
          isCurrent: false,
        }),
      ),
      revert: vi.fn(() => of(promptFixture())),
      save: vi.fn(() => of({ outcome: 'Reactivated', prompt: promptFixture() })),
    };
  });

  it('shows the text in use formatted, with the edit link', async () => {
    await create();

    expect(element().querySelector('app-prompt-markdown-view h1')?.textContent).toContain('Papel');
    expect(button('Editar')?.getAttribute('href')).toBe('/ai/prompts/review-question/edit');
    expect(button('Reativar')).toBeUndefined();
  });

  it('invites to register the first version', async () => {
    complements.list.mockReturnValue(of([]));
    service.history.mockReturnValue(
      of(historyFixture({ currentHash: null, versions: [], changes: [], preHistory: [] })),
    );
    await create(promptFixture({ status: 'NotRegistered', content: null, currentHash: null }));

    expect(button('Cadastrar primeira versão')).toBeDefined();
    expect(button('Editar')).toBeUndefined();
  });

  it('does not change a prompt that the system no longer uses', async () => {
    await create(promptFixture({ status: 'NotUsed', editable: false }));

    expect(button('Editar')).toBeUndefined();
    expect(button('Voltar para esta versão')).toBeUndefined();
  });

  it('reactivates an inactive prompt with what was loaded, after confirming', async () => {
    await create(promptFixture({ status: 'Inactive', content: 'a\r\nb' }));

    confirmed = false;
    await click('Reativar');
    expect(service.save).not.toHaveBeenCalled();

    confirmed = true;
    await click('Reativar');
    expect(service.save).toHaveBeenCalledWith('review-question', {
      content: 'a\r\nb',
      description: 'Revisa uma questão.',
      expectedRevision: 2,
    });
    expect(text()).toContain('Prompt reativado');
    expect(service.get).toHaveBeenCalledTimes(2);
  });

  it('explains a conflict and loads what changed', async () => {
    service.save.mockReturnValue(
      throwError(() => apiError('ai_prompt.conflict', 'Alterado por outra pessoa.')),
    );
    await create(promptFixture({ status: 'Inactive' }));
    const messages = snackbarMessages();

    await click('Reativar');

    expect(messages()).toEqual(['Alterado por outra pessoa.']);
    expect(service.get).toHaveBeenCalledTimes(2);
  });

  it('lists the versions with their use and the changes', async () => {
    await create();

    const rows = Array.from(element().querySelectorAll('.version'));
    expect(rows).toHaveLength(2);
    expect(rows[0].textContent).toContain('Em uso');
    expect(rows[0].textContent).toContain('12 consultas');
    expect(rows[0].textContent).not.toContain('Voltar para esta versão');
    expect(rows[1].textContent).toContain('230 consultas');
    expect(rows[1].textContent).toContain('anterior ao histórico');
    expect(rows[1].textContent).toContain('Voltar para esta versão');
    expect(text()).toContain('Versões anteriores ao histórico');
    expect(text()).toContain('40 consultas');
    expect(text()).toContain('Nova versão');
    expect(text()).toContain('Início do histórico');
  });

  it('opens a version and compares it with the one in use', async () => {
    await create();

    element().querySelectorAll<HTMLElement>('.version button.open')[1].click();
    await fixture.whenStable();

    expect(service.version).toHaveBeenCalledWith('review-question', HASH_ONE);
    expect(text()).toContain('texto antigo');
    expect(element().querySelector('app-text-diff-view .added')?.textContent).toContain(
      'texto antigo',
    );
  });

  it('brings the opened version into view', async () => {
    const scroll = vi.fn();
    Element.prototype.scrollIntoView = scroll;
    await create();
    expect(scroll).not.toHaveBeenCalled();

    element().querySelectorAll<HTMLElement>('.version button.open')[1].click();
    await fixture.whenStable();

    expect(scroll).toHaveBeenCalledTimes(1);
  });

  it('goes back to a version only after confirming, and reloads', async () => {
    await create();

    confirmed = false;
    await click('Voltar para esta versão');
    expect(service.revert).not.toHaveBeenCalled();

    confirmed = true;
    await click('Voltar para esta versão');
    expect(service.revert).toHaveBeenCalledWith('review-question', {
      hash: HASH_ONE,
      expectedRevision: 2,
    });
    expect(service.get).toHaveBeenCalledTimes(2);
    expect(service.history).toHaveBeenCalledTimes(2);
  });

  describe('complements (#49)', () => {
    const fact = (label: string) =>
      Array.from(element().querySelectorAll('.facts > div'))
        .find((item) => item.querySelector('dt')?.textContent?.includes(label))
        ?.querySelector('dd')?.textContent;

    it('lists the complements only in a default prompt used by the system', async () => {
      await create();
      expect(element().querySelector('app-prompt-complements')).not.toBeNull();
      expect(complements.list).toHaveBeenCalledWith('review-question');
    });

    it.each([
      ['not used', promptFixture({ status: 'NotUsed', editable: false, consultationType: null })],
      ['a complement', complementFixture()],
    ])('does not list complements when it is %s', async (_, prompt) => {
      await create(prompt);
      expect(element().querySelector('app-prompt-complements')).toBeNull();
    });

    it('shows a complement with its category', async () => {
      await create(complementFixture());

      expect(element().querySelector('h1')?.textContent).toContain('Áreas da OAB');
      expect(button('Editar')?.getAttribute('href')).toBe('/ai/prompts/review-question-0f3c/edit');
      expect(fact('Categoria')).toContain('Exame da Ordem');
      expect(fact('Situação')).toContain('Ativo');
      expect(fact('Em uso desde')).toContain('ana@example.com');
    });

    it('does not say that the consultations fail when a complement is inactive', async () => {
      await create(complementFixture({ status: 'Inactive' }));

      expect(text()).not.toContain('falham');
      expect(fact('Situação')).toContain('Inativo');
      expect(fact('Versão definida em')).toContain('ana@example.com');
      expect(button('Reativar')).toBeUndefined();

      await click('Ativar');
      expect(complements.setActive).toHaveBeenCalledWith('review-question-0f3c', {
        isActive: true,
        expectedRevision: 4,
      });
    });

    it('warns that going back to a version keeps an inactive complement inactive', async () => {
      await create(complementFixture({ status: 'Inactive' }));

      await click('Voltar para esta versão');

      expect(dialog.open).toHaveBeenLastCalledWith(
        expect.anything(),
        expect.objectContaining({
          data: expect.objectContaining({ message: expect.stringContaining('continua inativo') }),
        }),
      );
      expect(service.revert).toHaveBeenCalled();
      expect(text()).not.toContain('em uso.');
    });

    it('deletes after confirming and goes to the default prompt', async () => {
      await create(complementFixture());
      const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

      confirmed = false;
      await click('Apagar');
      expect(complements.delete).not.toHaveBeenCalled();

      confirmed = true;
      await click('Apagar');
      expect(complements.delete).toHaveBeenCalledWith('review-question-0f3c', 4);
      expect(navigate).toHaveBeenCalledWith(['/ai/prompts', 'review-question']);
      expect(service.get).toHaveBeenCalledTimes(1);
    });

    it('explains why a used complement cannot be deleted', async () => {
      const complement = complementFixture().complement!;
      await create(complementFixture({ complement: { ...complement, canDelete: false } }));

      expect(button('Apagar')).toBeUndefined();
      expect(text()).toContain('Já usado em consultas de IA: só pode ser desativado.');
    });

    it('loads the other prompt when the route only changes its name', async () => {
      await create();
      service.get.mockReturnValue(of(complementFixture()));

      params.next(convertToParamMap({ name: 'review-question-0f3c' }));
      await fixture.whenStable();

      expect(service.get).toHaveBeenLastCalledWith('review-question-0f3c');
      expect(service.history).toHaveBeenLastCalledWith('review-question-0f3c');
      expect(element().querySelector('h1')?.textContent).toContain('Áreas da OAB');
    });
  });
});
