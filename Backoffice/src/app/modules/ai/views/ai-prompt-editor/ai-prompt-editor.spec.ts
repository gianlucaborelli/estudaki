import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { firstValueFrom, Observable, of, throwError } from 'rxjs';
import { AiPromptDetail } from '../../models/ai-prompt';
import { promptFixture } from '../../../../shared/testing/ai-prompt.fixture';
import { AiPromptService } from '../../services/ai-prompt.service';
import { AiPromptEditor } from './ai-prompt-editor';
import { unsavedChangesGuard } from './unsaved-changes.guard';

describe('AiPromptEditor', () => {
  let fixture: ComponentFixture<AiPromptEditor>;
  let service: Record<'get' | 'save', ReturnType<typeof vi.fn>>;
  let confirmed: boolean;
  const dialog = { open: vi.fn(() => ({ afterClosed: () => of(confirmed) })) };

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
    throwError(() => new HttpErrorResponse({ status: 409, error: { code: 'ai_prompt.conflict' } }));

  async function create(prompt: AiPromptDetail = promptFixture()): Promise<void> {
    service.get.mockReturnValue(of(prompt));
    await TestBed.configureTestingModule({
      imports: [AiPromptEditor],
      providers: [
        provideRouter([]),
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { paramMap: convertToParamMap({ name: 'review-question' }) } },
        },
        { provide: AiPromptService, useValue: service },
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
    await type(area(), 'meu texto');
    await click('Salvar');

    expect(text()).toContain('Não foi possível concluir a operação');
    expect(area().value).toBe('meu texto');
    expect(button('Salvar').disabled).toBe(false);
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
});
