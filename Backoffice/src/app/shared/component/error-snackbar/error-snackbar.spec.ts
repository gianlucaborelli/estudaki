import { Clipboard } from '@angular/cdk/clipboard';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { MAT_SNACK_BAR_DATA, MatSnackBarRef } from '@angular/material/snack-bar';
import { Subject } from 'rxjs';
import { ErrorSnackbar } from './error-snackbar';

describe('ErrorSnackbar', () => {
  const clipboard = { copy: vi.fn() };
  const ref = { dismiss: vi.fn() };
  const afterOpened = new Subject<void>();
  let fixture: ComponentFixture<ErrorSnackbar>;

  const text = () => (fixture.nativeElement as HTMLElement).textContent ?? '';
  const click = async (index: number) => {
    (fixture.nativeElement as HTMLElement).querySelectorAll('button')[index].click();
    await fixture.whenStable();
  };

  beforeEach(async () => {
    vi.resetAllMocks();
    TestBed.configureTestingModule({
      imports: [ErrorSnackbar],
      providers: [
        { provide: Clipboard, useValue: clipboard },
        { provide: MatDialog, useValue: { afterOpened } },
        { provide: MatSnackBarRef, useValue: ref },
        { provide: MAT_SNACK_BAR_DATA, useValue: { message: 'Erro interno.', traceId: 'trace-1' } },
      ],
    });
    fixture = TestBed.createComponent(ErrorSnackbar);
    await fixture.whenStable();
  });

  it('shows the message and the code', () => {
    expect(text()).toContain('Erro interno.');
    expect(text()).toContain('Código para o suporte: trace-1');
  });

  it('copies only the code and stays open', async () => {
    clipboard.copy.mockReturnValue(true);
    await click(0);
    expect(clipboard.copy).toHaveBeenCalledWith('trace-1');
    expect(text()).toContain('Código copiado');
    expect(ref.dismiss).not.toHaveBeenCalled();
  });

  it('does not say it copied when the browser refuses', async () => {
    clipboard.copy.mockReturnValue(false);
    await click(0);
    expect(text()).toContain('Copiar código');
  });

  it('goes back above a dialog opened later', () => {
    const calls: string[] = [];
    const layer = document.createElement('div');
    layer.setAttribute('popover', 'manual');
    layer.hidePopover = () => calls.push('hide');
    layer.showPopover = () => calls.push('show');
    layer.append(fixture.nativeElement);

    afterOpened.next();

    expect(calls).toEqual(['hide', 'show']);
  });

  it('closes by the button', async () => {
    await click(1);
    expect(ref.dismiss).toHaveBeenCalledTimes(1);
  });
});
