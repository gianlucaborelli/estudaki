import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { apiError, snackbarMessages } from '../../../../shared/testing/api-error.fixture';
import { ExamService } from '../../services/exam.service';
import { PublicNotice } from '../../models/publicNotice';
import { ExamList } from './exam-list';

function notice(overrides: Partial<PublicNotice>): PublicNotice {
  return {
    id: 'notice',
    number: '1',
    year: 2026,
    examinerOrganization: 'Banca',
    contractingOrganization: 'Órgão',
    examCategory: null,
    isReviewed: true,
    isPublished: false,
    fileUrl: null,
    exams: [],
    questionCount: 0,
    questionsWithoutIndexNow: 0,
    createdAt: '',
    ...overrides,
  };
}

describe('ExamList', () => {
  const examService = {
    getPubicNoticeList: vi.fn(),
  };
  let component: ExamList;
  let fixture: ComponentFixture<ExamList>;

  async function render(items: PublicNotice[]) {
    examService.getPubicNoticeList.mockReturnValue(of({ items, totalItems: items.length }));
    await TestBed.configureTestingModule({
      imports: [ExamList],
      providers: [provideRouter([]), { provide: ExamService, useValue: examService }],
    }).compileComponents();

    fixture = TestBed.createComponent(ExamList);
    component = fixture.componentInstance;
    await fixture.whenStable();
    fixture.detectChanges();
  }

  beforeEach(() => vi.clearAllMocks());

  it('loads the first page of public notices', async () => {
    await render([]);
    expect(component).toBeTruthy();
    expect(examService.getPubicNoticeList).toHaveBeenCalledWith(
      0,
      expect.any(Number),
      undefined,
      undefined,
    );
  });

  it('shows how many questions of a published notice were not sent to IndexNow', async () => {
    await render([
      notice({
        id: 'published',
        isPublished: true,
        questionCount: 120,
        questionsWithoutIndexNow: 3,
      }),
    ]);

    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('120 questões');
    expect(text).toContain('3 sem aviso ao IndexNow');
  });

  it('warns when the list cannot be loaded', async () => {
    await render([]);
    const messages = snackbarMessages();
    examService.getPubicNoticeList.mockReturnValue(throwError(() => apiError('a.b', 'Falhou.')));
    component.sort.sortChange.emit();
    expect(messages()).toEqual(['Falhou.']);
  });

  it('shows only the total for unpublished notices', async () => {
    await render([notice({ questionCount: 40, questionsWithoutIndexNow: 40 })]);

    const text = fixture.nativeElement.textContent as string;
    expect(text).toContain('40 questões');
    expect(text).not.toContain('sem aviso ao IndexNow');
  });
});
