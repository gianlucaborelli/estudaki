import { TestBed } from '@angular/core/testing';
import { MAT_DIALOG_DATA } from '@angular/material/dialog';
import { UnifyConfirmationData, UnifyConfirmationDialog } from './unify-confirmation-dialog';

describe('UnifyConfirmationDialog', () => {
  function render(published: string[]): string {
    TestBed.configureTestingModule({
      imports: [UnifyConfirmationDialog],
      providers: [
        {
          provide: MAT_DIALOG_DATA,
          useValue: {
            kept: ['Contador, nº 5'],
            received: ['Analista, nº 8', 'Técnico, nº 12'],
            removedCount: 2,
            published,
          } satisfies UnifyConfirmationData,
        },
      ],
    });
    const fixture = TestBed.createComponent(UnifyConfirmationDialog);
    fixture.detectChanges();
    return (fixture.nativeElement as HTMLElement).textContent!.replace(/\s+/g, ' ');
  }

  it('describes what is kept, received and removed', () => {
    const text = render([]);
    expect(text).toContain('Versão mantida: Contador, nº 5');
    expect(text).toContain('Técnico, nº 12');
    expect(text).toContain('2 questões serão excluídas');
    expect(text).toContain('não pode ser desfeita');
    expect(text).not.toContain('URL');
  });

  it('lists the published questions and warns about their URL', () => {
    const text = render(['Analista, nº 8']);
    expect(text).toContain('URL delas deixará de existir: Analista, nº 8');
    expect(text).toContain('Unificar e excluir publicadas');
  });
});
