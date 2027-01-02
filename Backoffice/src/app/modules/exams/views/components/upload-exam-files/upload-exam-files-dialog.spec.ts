import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { of, throwError } from 'rxjs';
import {
  apiError,
  snackbarMessages,
  validationError,
} from '../../../../../shared/testing/api-error.fixture';
import { ExamService } from '../../../services/exam.service';
import { UploadExamFilesDialog } from './upload-exam-files-dialog';

describe('UploadExamFilesDialog', () => {
  const dialogRef = { close: vi.fn() };
  const service = { uploadExamFiles: vi.fn() };
  let fixture: ComponentFixture<UploadExamFilesDialog>;
  let component: UploadExamFilesDialog;
  let messages: () => string[];

  const rows = () =>
    Array.from((fixture.nativeElement as HTMLElement).querySelectorAll('.file-row')).map(
      (row) => row.textContent ?? '',
    );
  const send = async () => {
    component.save();
    await fixture.whenStable();
  };

  beforeEach(async () => {
    vi.resetAllMocks();
    TestBed.configureTestingModule({
      imports: [UploadExamFilesDialog],
      providers: [
        { provide: MatDialogRef, useValue: dialogRef },
        { provide: MAT_DIALOG_DATA, useValue: { publicNoticeId: 'notice-1', examId: 'exam-1' } },
        { provide: ExamService, useValue: service },
      ],
    });
    messages = snackbarMessages();
    fixture = TestBed.createComponent(UploadExamFilesDialog);
    component = fixture.componentInstance;
    component.examFile.set(new File(['a'], 'prova.pdf'));
    component.answerKeyFile.set(new File(['b'], 'gabarito.pdf'));
    await fixture.whenStable();
  });

  afterEach(() => vi.restoreAllMocks());

  it('closes when the files were sent', async () => {
    service.uploadExamFiles.mockReturnValue(of({}));
    await send();
    expect(dialogRef.close).toHaveBeenCalledWith(true);
  });

  it('warns with the API message and keeps the files', async () => {
    service.uploadExamFiles.mockReturnValue(
      throwError(() =>
        apiError('storage.upload_failed', 'O arquivo não foi salvo.', { status: 502 }),
      ),
    );
    await send();
    expect(messages()).toEqual(['O arquivo não foi salvo.']);
    expect(dialogRef.close).not.toHaveBeenCalled();
    expect(component.canSave).toBe(true);
  });

  it('shows each message next to its file and clears it on the next try', async () => {
    service.uploadExamFiles.mockReturnValue(
      throwError(() => validationError({ answerKeyFile: ['Envie um PDF.'] })),
    );
    await send();
    expect(rows()[0]).not.toContain('Envie um PDF.');
    expect(rows()[1]).toContain('Envie um PDF.');
    expect(messages()).toEqual(['Há campos inválidos.']);

    service.uploadExamFiles.mockReturnValue(of({}));
    await send();
    expect(rows()[1]).not.toContain('Envie um PDF.');
  });
});
