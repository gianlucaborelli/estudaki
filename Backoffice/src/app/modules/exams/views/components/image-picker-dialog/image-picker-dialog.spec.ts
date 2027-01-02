import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { of, throwError } from 'rxjs';
import {
  apiError,
  snackbarMessages,
  validationError,
} from '../../../../../shared/testing/api-error.fixture';
import { ExamService } from '../../../services/exam.service';
import { ImagePickerDialog, UNSUPPORTED_IMAGE_MESSAGE } from './image-picker-dialog';
import { ImagePickerDialogData } from './image-picker-dialog-data';

describe('ImagePickerDialog', () => {
  let fixture: ComponentFixture<ImagePickerDialog>;
  let component: ImagePickerDialog;
  let examService: {
    getImagesByPublicNoticeId: ReturnType<typeof vi.fn>;
    uploadImage: ReturnType<typeof vi.fn>;
  };

  async function createComponent(): Promise<void> {
    await TestBed.configureTestingModule({
      imports: [ImagePickerDialog],
      providers: [
        { provide: MatDialogRef, useValue: { close: vi.fn() } },
        {
          provide: MAT_DIALOG_DATA,
          useValue: { publicNoticeId: 'notice-1' } satisfies ImagePickerDialogData,
        },
        { provide: ExamService, useValue: examService },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(ImagePickerDialog);
    component = fixture.componentInstance;
    fixture.detectChanges();
    await fixture.whenStable();
  }

  function upload(file: File): void {
    const input = document.createElement('input');
    Object.defineProperty(input, 'files', { value: [file] });
    component.onFileSelected({ target: input } as unknown as Event);
  }

  beforeEach(() => {
    examService = {
      getImagesByPublicNoticeId: vi.fn().mockReturnValue(of([])),
      uploadImage: vi.fn(),
    };
  });

  it('lists the images of the public notice it received', async () => {
    await createComponent();

    expect(examService.getImagesByPublicNoticeId).toHaveBeenCalledWith('notice-1');
  });

  it('uploads the image to the public notice it received', async () => {
    examService.uploadImage.mockReturnValue(of({ fileUrl: 'https://cdn.test/notice-1/a.png' }));
    await createComponent();

    const file = new File(['image'], 'a.png', { type: 'image/png' });
    upload(file);

    expect(examService.uploadImage).toHaveBeenCalledWith('notice-1', file);
  });

  it('warns with the API message when the upload fails', async () => {
    examService.uploadImage.mockReturnValue(
      throwError(() =>
        apiError('storage.upload_failed', 'A imagem não foi salva.', { status: 502 }),
      ),
    );
    await createComponent();
    const messages = snackbarMessages();

    upload(new File(['image'], 'a.png', { type: 'image/png' }));

    expect(messages()).toEqual(['A imagem não foi salva.']);
    expect(component.errorMessage()).toBeNull();
    expect(component.isUploading()).toBe(false);
  });

  it('shows why the images could not be loaded', async () => {
    examService.getImagesByPublicNoticeId.mockReturnValue(
      throwError(() => apiError('public_notice.not_found', 'Edital não encontrado.')),
    );
    await createComponent();

    expect(fixture.nativeElement.textContent).toContain('Edital não encontrado.');
  });

  it('does not send SVG or other unsupported files and explains the accepted formats', async () => {
    await createComponent();

    upload(new File(['<svg/>'], 'a.svg', { type: 'image/svg+xml' }));

    expect(examService.uploadImage).not.toHaveBeenCalled();
    expect(component.errorMessage()).toBe(UNSUPPORTED_IMAGE_MESSAGE);
  });

  it('shows the reason next to the field when the API rejects the file content', async () => {
    examService.uploadImage.mockReturnValue(
      throwError(() => validationError({ file: ['Envie PNG, JPG ou WebP.'] })),
    );
    await createComponent();
    const messages = snackbarMessages();

    upload(new File(['fake'], 'a.png', { type: 'image/png' }));
    await fixture.whenStable();

    expect(messages()).toEqual(['Há campos inválidos.']);
    expect(fixture.nativeElement.textContent).toContain('Envie PNG, JPG ou WebP.');
  });
});
