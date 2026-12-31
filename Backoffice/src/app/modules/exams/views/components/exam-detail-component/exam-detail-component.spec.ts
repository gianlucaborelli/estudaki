import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ExamDetailComponent } from './exam-detail-component';

describe('ExamDetailComponent', () => {
  let component: ExamDetailComponent;
  let fixture: ComponentFixture<ExamDetailComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ExamDetailComponent],
    }).compileComponents();

    fixture = TestBed.createComponent(ExamDetailComponent);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('does not offer the unification, which belongs to the public notice', () => {
    expect((fixture.nativeElement as HTMLElement).innerHTML).not.toContain('merge_type');
  });
});
