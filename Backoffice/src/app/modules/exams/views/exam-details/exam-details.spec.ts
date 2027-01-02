import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap } from '@angular/router';
import { Observable, of, Subject, throwError } from 'rxjs';
import { apiError, snackbarMessages } from '../../../../shared/testing/api-error.fixture';
import { PublicNotice } from '../../models/publicNotice';
import { ExamService } from '../../services/exam.service';
import { ExamDetails } from './exam-details';

describe('ExamDetails', () => {
  const examService = {
    getPubicNoticeById: vi.fn((): Observable<PublicNotice | null> => of(null)),
    getImagesByPublicNoticeId: vi.fn(() => of([])),
    getQuestionSupportByPublicNoticeIdPaged: vi.fn(() => of({ items: [], totalItems: 0 })),
  };
  let component: ExamDetails;
  let fixture: ComponentFixture<ExamDetails>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ExamDetails],
      providers: [
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { paramMap: convertToParamMap({ id: 'notice-1' }) } },
        },
        { provide: ExamService, useValue: examService },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(ExamDetails);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('reads the public notice id from the route', () => {
    fixture.detectChanges();
    expect(component.publicNoticeId).toBe('notice-1');
  });

  it('warns when the public notice cannot be loaded', () => {
    const messages = snackbarMessages();
    examService.getPubicNoticeById.mockReturnValueOnce(
      throwError(() => apiError('public_notice.not_found', 'Edital não encontrado.')),
    );
    TestBed.createComponent(ExamDetails).detectChanges();
    expect(messages()).toEqual(['Edital não encontrado.']);
  });

  it('shows the public notice when the answer arrives later', async () => {
    const answer = new Subject<PublicNotice>();
    examService.getPubicNoticeById.mockReturnValueOnce(answer);
    const late = TestBed.createComponent(ExamDetails);
    await late.whenStable();
    const button = () =>
      (late.nativeElement as HTMLElement).querySelector<HTMLButtonElement>(
        '[aria-label="Unificar Questões"]',
      )!;
    expect(button().disabled).toBe(true);

    answer.next({ id: 'notice-1', exams: [] } as unknown as PublicNotice);
    await late.whenStable();

    expect(button().disabled).toBe(false);
  });
});
