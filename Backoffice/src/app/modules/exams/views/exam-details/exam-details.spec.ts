import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap } from '@angular/router';
import { of } from 'rxjs';
import { ExamService } from '../../services/exam.service';
import { ExamDetails } from './exam-details';

describe('ExamDetails', () => {
  const examService = { getPubicNoticeById: vi.fn(() => of(null)) };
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
});
