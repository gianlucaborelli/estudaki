import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { MAT_DIALOG_DATA } from '@angular/material/dialog';
import { Observable, of, throwError } from 'rxjs';
import { ExamCategory } from '../../../../exams/models/exam-category';
import { AiPromptPreview } from '../../../models/ai-prompt-complement';
import { AiPromptComplementService } from '../../../services/ai-prompt-complement.service';
import { FinalTextDialog } from './final-text-dialog';

describe('FinalTextDialog', () => {
  async function create(response: Observable<AiPromptPreview>): Promise<HTMLElement> {
    const service = { preview: vi.fn(() => response) };
    await TestBed.configureTestingModule({
      imports: [FinalTextDialog],
      providers: [
        { provide: AiPromptComplementService, useValue: service },
        {
          provide: MAT_DIALOG_DATA,
          useValue: { prompt: 'review-question', category: ExamCategory.BarExam },
        },
      ],
    }).compileComponents();
    const fixture = TestBed.createComponent(FinalTextDialog);
    await fixture.whenStable();
    expect(service.preview).toHaveBeenCalledWith('review-question', ExamCategory.BarExam);
    return fixture.nativeElement as HTMLElement;
  }

  it('shows the text sent and the complements in it, without editing', async () => {
    const element = await create(
      of({
        available: true,
        instructions: '# Papel',
        complements: [
          { name: 'c1', title: 'Áreas da OAB', hash: '1'.repeat(64) },
          { name: 'c2', title: 'Formato da FGV', hash: '2'.repeat(64) },
        ],
      }),
    );

    expect(element.textContent).toContain('Exame da Ordem');
    expect(element.querySelector('app-prompt-markdown-view h1')?.textContent).toContain('Papel');
    expect(
      Array.from(element.querySelectorAll('ol li')).map((item) => item.textContent?.trim()),
    ).toEqual(['Áreas da OAB (111111111111)', 'Formato da FGV (222222222222)']);
    expect(element.querySelector('textarea, input')).toBeNull();
  });

  it('explains when only the default prompt is sent', async () => {
    const element = await create(of({ available: true, instructions: 'a', complements: [] }));

    expect(element.textContent).toContain('Nenhum complemento ativo');
  });

  it('explains when the default prompt is not in use', async () => {
    const element = await create(of({ available: false, instructions: null, complements: [] }));

    expect(element.textContent).toContain(
      'O prompt padrão não está em uso. As revisões falham até ele ser cadastrado ou reativado.',
    );
    expect(element.querySelector('app-prompt-markdown-view')).toBeNull();
  });

  it('shows why it could not load', async () => {
    const element = await create(
      throwError(
        () => new HttpErrorResponse({ status: 404, error: { code: 'ai_prompt.not_found' } }),
      ),
    );

    expect(element.querySelector('[role=alert]')?.textContent).toContain('Prompt não encontrado');
  });
});
