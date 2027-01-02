import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { of, throwError } from 'rxjs';
import { apiError, snackbarMessages } from '../../../../../shared/testing/api-error.fixture';
import { ExamService } from '../../../services/exam.service';
import { PublicNotice } from '../../../models/publicNotice';
import { PublicNoticeComponent } from './public-notice.component';

describe('PublicNoticeComponent', () => {
  let component: PublicNoticeComponent;
  let fixture: ComponentFixture<PublicNoticeComponent>;
  const dialog = { open: vi.fn() };
  const examService = { publishPublicNotice: vi.fn() };

  beforeEach(async () => {
    vi.clearAllMocks();
    await TestBed.configureTestingModule({
      imports: [PublicNoticeComponent],
      providers: [
        { provide: MatDialog, useValue: dialog },
        { provide: ExamService, useValue: examService },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(PublicNoticeComponent);
    component = fixture.componentInstance;
    component.publicNotice = {
      id: 'notice-1',
      number: null,
      year: 2026,
      examinerOrganization: null,
      contractingOrganization: null,
      examCategory: null,
      isReviewed: false,
      isPublished: false,
      fileUrl: null,
      exams: [],
      questionCount: 0,
      questionsWithoutIndexNow: 0,
      createdAt: '',
    } satisfies PublicNotice;
    await fixture.whenStable();
  });

  it('does not publish when confirmation is cancelled', () => {
    dialog.open.mockReturnValue({ afterClosed: () => of(false) });
    component.publishPublicNotice();
    expect(examService.publishPublicNotice).not.toHaveBeenCalled();
  });

  it('requests publication after confirmation', () => {
    dialog.open.mockReturnValue({ afterClosed: () => of(true) });
    examService.publishPublicNotice.mockReturnValue(of({ questionCount: 2, indexNowQueued: true }));
    const emitted = vi.fn();
    component.questionsChanged.subscribe(emitted);
    component.publishPublicNotice();
    expect(emitted).toHaveBeenCalledTimes(1);
    expect(examService.publishPublicNotice).toHaveBeenCalledWith('notice-1');
    expect(component.publicNotice?.isPublished).toBe(true);
    expect(component.publicationMessage()).toContain('2 questões publicadas');
    expect(component.publicationMessage()).toContain('em andamento');
  });

  it('warns when the IndexNow queue was unavailable', () => {
    dialog.open.mockReturnValue({ afterClosed: () => of(true) });
    examService.publishPublicNotice.mockReturnValue(
      of({ questionCount: 2, indexNowQueued: false }),
    );
    component.publishPublicNotice();
    expect(component.publicNotice?.isPublished).toBe(true);
    expect(component.publicationMessage()).toContain('não foi enfileirado');
  });

  it('reports an error without marking the notice as published', () => {
    dialog.open.mockReturnValue({ afterClosed: () => of(true) });
    examService.publishPublicNotice.mockReturnValue(
      throwError(() => apiError('public_notice.not_found', 'Edital não encontrado.')),
    );
    const messages = snackbarMessages();
    component.publishPublicNotice();
    expect(component.publicNotice?.isPublished).toBe(false);
    expect(messages()).toEqual(['Edital não encontrado.']);
    expect(component.publicationMessage()).toBeNull();
    expect(component.isPublishing()).toBe(false);
  });

  it.each([true, false])(
    'reports changed questions after the unify dialog: %s',
    async (changed) => {
      const emitted = vi.fn();
      component.questionsChanged.subscribe(emitted);
      dialog.open.mockReturnValue({
        componentInstance: { changed: () => changed },
        afterClosed: () => of(undefined),
      });
      const button = (fixture.nativeElement as HTMLElement).querySelector(
        '[aria-label="Unificar Questões"]',
      );
      expect(button).not.toBeNull();
      await component.openQuestionUnifyDialog();
      expect(dialog.open.mock.calls[0][1].data).toEqual({ publicNoticeId: 'notice-1', exams: [] });
      expect(emitted).toHaveBeenCalledTimes(changed ? 1 : 0);
    },
  );
});
