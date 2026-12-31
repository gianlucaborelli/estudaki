import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { AiPromptDetail as Prompt } from '../../models/ai-prompt';
import {
  HASH_ONE,
  historyFixture,
  promptFixture,
} from '../../../../shared/testing/ai-prompt.fixture';
import { AiPromptService } from '../../services/ai-prompt.service';
import { AiPromptDetail } from './ai-prompt-detail';

describe('AiPromptDetail', () => {
  let fixture: ComponentFixture<AiPromptDetail>;
  let service: Record<'get' | 'history' | 'version' | 'revert' | 'save', ReturnType<typeof vi.fn>>;
  let confirmed: boolean;
  const dialog = { open: vi.fn(() => ({ afterClosed: () => of(confirmed) })) };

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
    await TestBed.configureTestingModule({
      imports: [AiPromptDetail],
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
    fixture = TestBed.createComponent(AiPromptDetail);
    await fixture.whenStable();
  }

  beforeEach(() => {
    confirmed = true;
    dialog.open.mockClear();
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
      throwError(
        () => new HttpErrorResponse({ status: 409, error: { code: 'ai_prompt.conflict' } }),
      ),
    );
    await create(promptFixture({ status: 'Inactive' }));

    await click('Reativar');

    expect(text()).toContain('alterado por outra pessoa');
    expect(text()).not.toContain('editor');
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
});
