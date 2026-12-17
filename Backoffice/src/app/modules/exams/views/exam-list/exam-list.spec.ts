import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { ExamService } from '../../services/exam.service';
import { ExamList } from './exam-list';

describe('ExamList', () => {
  const examService = {
    getPubicNoticeList: vi.fn(() => of({ items: [], totalItems: 0 })),
  };
  let component: ExamList;
  let fixture: ComponentFixture<ExamList>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ExamList],
      providers: [provideRouter([]), { provide: ExamService, useValue: examService }],
    }).compileComponents();

    fixture = TestBed.createComponent(ExamList);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('loads the first page of public notices', () => {
    expect(examService.getPubicNoticeList).toHaveBeenCalledWith(
      0,
      expect.any(Number),
      undefined,
      undefined,
    );
  });
});
