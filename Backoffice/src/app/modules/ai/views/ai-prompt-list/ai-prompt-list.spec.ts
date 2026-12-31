import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { promptFixture } from '../../../../shared/testing/ai-prompt.fixture';
import { AiPromptService } from '../../services/ai-prompt.service';
import { AiPromptList } from './ai-prompt-list';

describe('AiPromptList', () => {
  let fixture: ComponentFixture<AiPromptList>;
  const prompts = { list: vi.fn() };

  async function create(): Promise<string> {
    await TestBed.configureTestingModule({
      imports: [AiPromptList],
      providers: [provideRouter([]), { provide: AiPromptService, useValue: prompts }],
    }).compileComponents();
    fixture = TestBed.createComponent(AiPromptList);
    await fixture.whenStable();
    return (fixture.nativeElement as HTMLElement).textContent ?? '';
  }

  it('shows the prompt, its version and its status in Portuguese', async () => {
    prompts.list.mockReturnValue(of([promptFixture()]));

    const text = await create();

    expect(text).toContain('review-question');
    expect(text).toContain('Revisão de questões por IA');
    expect(text).toContain('Em uso');
    expect(text).toContain('222222222222');
    expect(text).not.toContain('2222222222222');
    expect(text).toContain('ana@example.com');
    expect(text).not.toContain('falham');
    const link = (fixture.nativeElement as HTMLElement).querySelector('td a');
    expect(link?.getAttribute('href')).toBe('/ai/prompts/review-question');
  });

  it('warns that the consultations fail without the prompt', async () => {
    prompts.list.mockReturnValue(
      of([
        promptFixture({
          status: 'NotRegistered',
          currentHash: null,
          inUseSince: null,
          inUseBy: null,
        }),
        promptFixture({ name: 'other', status: 'Inactive', inUseBy: null }),
        promptFixture({ name: 'old', status: 'NotUsed', consultationType: null }),
      ]),
    );

    const text = await create();

    expect(text).toContain('Não cadastrado');
    expect(text).toContain('falham até ele ser cadastrado');
    expect(text).toContain('Inativo');
    expect(text).toContain('falham até ele ser reativado');
    expect(text).toContain('Não usado pelo sistema');
    expect(text).toContain('anterior ao histórico');
  });

  it('translates the API error', async () => {
    vi.spyOn(console, 'error').mockImplementation(() => undefined);
    prompts.list.mockReturnValue(throwError(() => new HttpErrorResponse({ status: 500 })));

    expect(await create()).toContain('Não foi possível concluir a operação');
  });
});
