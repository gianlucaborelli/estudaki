import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { ActivatedRoute, convertToParamMap, provideRouter, Router } from '@angular/router';
import { firstValueFrom, Observable, of, throwError } from 'rxjs';
import { GENERIC_ERROR_MESSAGE } from '../../../../core/services/api-error.service';
import {
  apiError,
  snackbarMessages,
  validationError,
} from '../../../../shared/testing/api-error.fixture';
import { AiPromptDetail } from '../../models/ai-prompt';
import { complementFixture, promptFixture } from '../../../../shared/testing/ai-prompt.fixture';
import { ExamCategory } from '../../../exams/models/exam-category';
import { AiPromptComplementService } from '../../services/ai-prompt-complement.service';
import { AiPromptService } from '../../services/ai-prompt.service';
import { AiPromptEditor } from './ai-prompt-editor';
import { unsavedChangesGuard } from './unsaved-changes.guard';

describe('AiPromptEditor', () => {
  let fixture: ComponentFixture<AiPromptEditor>;
  let service: Record<'get' | 'save', ReturnType<typeof vi.fn>>;
  let complements: Record<'create' | 'save', ReturnType<typeof vi.fn>>;
  let confirmed: boolean;
  const dialog = { open: vi.fn((..._args: unknown[]) => ({ afterClosed: () => of(confirmed) })) };

  const element = () => fixture.nativeElement as HTMLElement;
  const text = () => element().textContent ?? '';
  const area = () => element().querySelector<HTMLTextAreaElement>('textarea.content')!;
  const button = (label: string) =>
    Array.from(element().querySelectorAll('button')).find((item) =>
      item.textContent?.includes(label),
    )!;

  async function type(field: HTMLTextAreaElement | HTMLInputElement, value: string) {
    field.value = value;
    field.dispatchEvent(new Event('input'));
    await fixture.whenStable();
  }
  async function click(label: string): Promise<void> {
    button(label).click();
    await fixture.whenStable();
  }
  const conflict = () =>
    throwError(() => apiError('ai_prompt.conflict', 'Prompt alterado por outra pessoa.'));

  async function create(
    prompt: AiPromptDetail = promptFixture(),
    newComplement = false,
    category?: string,
  ): Promise<void> {
    service.get.mockReturnValue(of(prompt));
    await TestBed.configureTestingModule({
      imports: [AiPromptEditor],
      providers: [
        provideRouter([]),
        {
          provide: ActivatedRoute,
          useValue: {
            snapshot: {
              paramMap: convertToParamMap({ name: prompt.name }),
              queryParamMap: convertToParamMap(category ? { category } : {}),
              data: { newComplement },
            },
          },
        },
        { provide: AiPromptService, useValue: service },
        { provide: AiPromptComplementService, useValue: complements },
        { provide: MatDialog, useValue: dialog },
      ],
    }).compileComponents();
    fixture = TestBed.createComponent(AiPromptEditor);
    await fixture.whenStable();
  }

  beforeEach(() => {
    confirmed = true;
    dialog.open.mockClear();
    service = { get: vi.fn(), save: vi.fn() };
    complements = { create: vi.fn(), save: vi.fn() };
  });

  it('updates the preview while typing', async () => {
    await create();
    expect(area().value).toBe('# Papel\nVocê revisa.');

    await type(area(), '## Novo papel');

    expect(element().querySelector('app-prompt-markdown-view h2')?.textContent).toContain(
      'Novo papel',
    );
  });

  it('blocks a blank or too long text and only warns about the formatting', async () => {
    await create(promptFixture({ maxLength: 20 }));

    await type(area(), '  \n ');
    expect(button('Salvar').disabled).toBe(true);
    expect(text()).toContain('não pode ficar vazio');

    await type(area(), 'a'.repeat(21));
    expect(button('Salvar').disabled).toBe(true);
    expect(text()).toContain('21 / 20');

    await type(area(), '```\ncódigo');
    expect(button('Salvar').disabled).toBe(false);
    expect(text()).toContain('bloco de código sem fechamento');
  });

  it('does not call the API when nothing changed', async () => {
    await create();

    await click('Salvar');

    expect(text()).toContain('O texto não mudou');
    expect(dialog.open).not.toHaveBeenCalled();
    expect(service.save).not.toHaveBeenCalled();
  });

  it('drops the last message when the person types again', async () => {
    await create();
    await click('Salvar');
    expect(text()).toContain('O texto não mudou');

    await type(area(), 'outro texto');

    expect(text()).not.toContain('O texto não mudou');
  });

  it('saves after confirming the differences', async () => {
    service.save.mockReturnValue(
      of({ outcome: 'Created', prompt: promptFixture({ content: 'novo', revision: 3 }) }),
    );
    await create();
    await type(area(), 'novo');

    confirmed = false;
    await click('Salvar');
    expect(service.save).not.toHaveBeenCalled();

    confirmed = true;
    await click('Salvar');
    expect(dialog.open).toHaveBeenLastCalledWith(
      expect.anything(),
      expect.objectContaining({
        data: expect.objectContaining({ before: '# Papel\nVocê revisa.', after: 'novo' }),
      }),
    );
    expect(service.save).toHaveBeenCalledWith('review-question', {
      content: 'novo',
      description: 'Revisa uma questão.',
      expectedRevision: 2,
    });
    expect(text()).toContain('Nova versão em uso');
    expect(fixture.componentInstance.hasUnsavedChanges()).toBe(false);
  });

  it('keeps the original line breaks when only the description changes', async () => {
    service.save.mockReturnValue(
      of({ outcome: 'DescriptionUpdated', prompt: promptFixture({ content: 'a\r\nb' }) }),
    );
    await create(promptFixture({ content: 'a\r\nb' }));

    await type(element().querySelector<HTMLInputElement>('input.description')!, 'outra');
    await click('Salvar');

    expect(service.save).toHaveBeenCalledWith(
      'review-question',
      expect.objectContaining({ content: 'a\r\nb', description: 'outra' }),
    );
    expect(text()).toContain('Descrição atualizada');
  });

  it('registers the first version from revision 0', async () => {
    service.save.mockReturnValue(of({ outcome: 'Created', prompt: promptFixture() }));
    await create(
      promptFixture({ status: 'NotRegistered', content: null, description: null, revision: 0 }),
    );
    expect(area().value).toBe('');

    await type(area(), 'primeiro');
    await click('Salvar');

    expect(service.save).toHaveBeenCalledWith('review-question', {
      content: 'primeiro',
      description: null,
      expectedRevision: 0,
    });
  });

  it('keeps the typed text on a conflict and saves over the new version', async () => {
    service.save.mockReturnValueOnce(conflict());
    await create();
    await type(area(), 'meu texto');
    await click('Salvar');

    expect(text()).toContain('alterado por outra pessoa');
    expect(area().value).toBe('meu texto');

    service.get.mockReturnValue(
      of(promptFixture({ content: 'texto de outra pessoa', description: 'nova', revision: 3 })),
    );
    await click('Carregar versão nova');
    expect(area().value).toBe('meu texto');

    service.save.mockReturnValue(of({ outcome: 'Created', prompt: promptFixture() }));
    await click('Salvar');
    expect(service.save).toHaveBeenLastCalledWith('review-question', {
      content: 'meu texto',
      description: 'nova',
      expectedRevision: 3,
    });
  });

  it('keeps the typed text when the network fails', async () => {
    vi.spyOn(console, 'error').mockImplementation(() => undefined);
    service.save.mockReturnValue(throwError(() => new HttpErrorResponse({ status: 0 })));
    await create();
    const messages = snackbarMessages();
    await type(area(), 'meu texto');
    await click('Salvar');

    expect(messages()).toEqual([GENERIC_ERROR_MESSAGE]);
    expect(area().value).toBe('meu texto');
    expect(button('Salvar').disabled).toBe(false);
  });

  it('highlights the refused fields and clears them on the next try', async () => {
    service.save.mockReturnValueOnce(
      throwError(() =>
        validationError({
          content: ['Texto longo.'],
          description: ['Descrição longa.'],
          expectedRevision: ['Revisão inválida.'],
        }),
      ),
    );
    await create();
    const messages = snackbarMessages();
    await type(area(), 'meu texto');
    await click('Salvar');

    expect(text()).toContain('Texto longo.');
    expect(text()).toContain('Descrição longa.');
    expect(area().getAttribute('aria-invalid')).toBe('true');
    expect(messages()).toEqual(['Há campos inválidos. Revisão inválida.']);

    service.save.mockReturnValue(of({ outcome: 'Created', prompt: promptFixture() }));
    await click('Salvar');
    expect(text()).not.toContain('Texto longo.');
    expect(text()).not.toContain('Descrição longa.');
  });

  it('asks before leaving with unsaved changes', async () => {
    await create();
    const leave = () =>
      TestBed.runInInjectionContext(() =>
        unsavedChangesGuard(fixture.componentInstance, null!, null!, null!),
      );
    const unload = () => {
      const event = new Event('beforeunload', { cancelable: true });
      window.dispatchEvent(event);
      return event.defaultPrevented;
    };

    expect(leave()).toBe(true);
    expect(unload()).toBe(false);

    await type(area(), 'mudou');
    expect(unload()).toBe(true);
    confirmed = false;
    expect(await firstValueFrom(leave() as Observable<boolean>)).toBe(false);
    confirmed = true;
    expect(await firstValueFrom(leave() as Observable<boolean>)).toBe(true);
  });

  const titleField = () => element().querySelector<HTMLInputElement>('input.complement-title')!;

  describe('new complement (#49)', () => {
    it('creates without comparing and opens the complement', async () => {
      complements.create.mockReturnValue(of(complementFixture()));
      await create(promptFixture(), true, 'BarExam');
      const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

      expect(text()).toContain('Novo complemento de review-question');
      expect(area().value).toBe('');
      expect(button('Salvar').disabled).toBe(true);
      await type(titleField(), '  Áreas da OAB ');
      expect(button('Salvar').disabled).toBe(true);
      await type(area(), 'texto');
      expect(fixture.componentInstance.hasUnsavedChanges()).toBe(true);
      await click('Salvar');

      expect(complements.create).toHaveBeenCalledWith({
        prompt: 'review-question',
        category: ExamCategory.BarExam,
        title: 'Áreas da OAB',
        content: 'texto',
        isActive: true,
      });
      expect(dialog.open).not.toHaveBeenCalled();
      expect(navigate).toHaveBeenCalledWith(['/ai/prompts', 'review-question-0f3c']);
      expect(fixture.componentInstance.hasUnsavedChanges()).toBe(false);
    });

    it('can be created inactive', async () => {
      complements.create.mockReturnValue(of(complementFixture({ status: 'Inactive' })));
      await create(promptFixture(), true, 'BarExam');
      vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

      element().querySelector<HTMLInputElement>('mat-checkbox input')!.click();
      await type(titleField(), 'OAB');
      await type(area(), 'texto');
      await click('Salvar');

      expect(complements.create).toHaveBeenCalledWith(expect.objectContaining({ isActive: false }));
    });

    it.each([undefined, 'Other'])(
      'requires a category (from the address: %s)',
      async (category) => {
        await create(promptFixture(), true, category);
        await type(titleField(), 'OAB');
        await type(area(), 'texto');

        expect(button('Salvar').disabled).toBe(true);
        fixture.componentInstance.category.set(ExamCategory.NationalExam);
        await fixture.whenStable();
        expect(button('Salvar').disabled).toBe(false);
      },
    );

    it('keeps what was typed when the title is taken', async () => {
      complements.create.mockReturnValue(
        throwError(() => apiError('ai_prompt_complement.title_taken', 'Título já usado.')),
      );
      await create(promptFixture(), true, 'BarExam');
      const messages = snackbarMessages();
      await type(titleField(), 'OAB');
      await type(area(), 'texto');
      await click('Salvar');

      expect(messages()).toEqual(['Título já usado.']);
      expect(area().value).toBe('texto');
      expect(fixture.componentInstance.hasUnsavedChanges()).toBe(true);
    });
  });

  describe('complement (#49)', () => {
    it('edits the title, with the category only for reading', async () => {
      complements.save.mockReturnValue(
        of({ outcome: 'TitleUpdated', prompt: complementFixture({ revision: 5 }) }),
      );
      await create(complementFixture({ content: 'a\r\nb' }));

      expect(text()).toContain('Exame da Ordem');
      expect(element().querySelector('mat-select')).toBeNull();
      expect(element().querySelector('input.description')).toBeNull();
      expect(text()).toContain('12 / 100');

      await type(titleField(), 'OAB');
      await click('Salvar');

      expect(complements.save).toHaveBeenCalledWith('review-question-0f3c', {
        title: 'OAB',
        content: 'a\r\nb',
        expectedRevision: 4,
      });
      expect(service.save).not.toHaveBeenCalled();
      expect(text()).toContain('Título atualizado.');
    });

    it('blocks a blank or too long title', async () => {
      await create(complementFixture());

      await type(titleField(), '  ');
      expect(button('Salvar').disabled).toBe(true);
      await type(titleField(), 'a'.repeat(101));
      expect(button('Salvar').disabled).toBe(true);
      await type(titleField(), 'a'.repeat(100));
      expect(button('Salvar').disabled).toBe(false);
    });

    it('says that an inactive complement is still inactive', async () => {
      const inactive = complementFixture({ status: 'Inactive' });
      complements.save.mockReturnValue(of({ outcome: 'Created', prompt: inactive }));
      await create(inactive);

      await click('Salvar');
      expect(text()).toContain('O texto não mudou.');
      expect(text()).not.toContain('Reativar');

      await type(area(), 'novo');
      await click('Salvar');
      expect(text()).toContain('Nova versão salva. O complemento continua inativo.');
    });

    it('keeps the typed title on a conflict', async () => {
      complements.save.mockReturnValueOnce(conflict());
      await create(complementFixture());
      await type(titleField(), 'Meu título');
      await click('Salvar');

      service.get.mockReturnValue(
        of(complementFixture({ content: 'texto de outra pessoa', revision: 5 })),
      );
      await click('Carregar versão nova');

      expect(titleField().value).toBe('Meu título');
      expect(area().value).toBe('texto de outra pessoa');
    });
  });
});
