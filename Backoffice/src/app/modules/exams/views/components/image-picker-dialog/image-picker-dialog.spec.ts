import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { HttpErrorResponse } from '@angular/common/http';
import { of, throwError } from 'rxjs';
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

  it('shows a message in Portuguese when the upload fails', async () => {
    examService.uploadImage.mockReturnValue(throwError(() => new Error('upload failed')));
    await createComponent();

    upload(new File(['image'], 'a.png', { type: 'image/png' }));
    fixture.detectChanges();

    expect(component.errorMessage()).toBe('Não foi possível enviar a imagem. Tente novamente.');
    expect(fixture.nativeElement.textContent).toContain('Não foi possível enviar a imagem');
  });
  it('does not send SVG or other unsupported files and explains the accepted formats', async () => {
    await createComponent();

    upload(new File(['<svg/>'], 'a.svg', { type: 'image/svg+xml' }));

    expect(examService.uploadImage).not.toHaveBeenCalled();
    expect(component.errorMessage()).toBe(UNSUPPORTED_IMAGE_MESSAGE);
  });

  it('explains the accepted formats when the API rejects the file', async () => {
    examService.uploadImage.mockReturnValue(
      throwError(() => new HttpErrorResponse({ status: 400, error: ['Unsupported image type.'] })),
    );
    await createComponent();

    upload(new File(['image'], 'a.png', { type: 'image/png' }));

    expect(component.errorMessage()).toBe(UNSUPPORTED_IMAGE_MESSAGE);
  });
});
