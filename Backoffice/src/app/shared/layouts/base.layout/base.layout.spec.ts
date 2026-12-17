import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { of } from 'rxjs';
import { AuthService } from '../../../modules/login/auth.service';
import { BaseLayout } from './base.layout';

describe('BaseLayout', () => {
  let component: BaseLayout;
  let fixture: ComponentFixture<BaseLayout>;
  let authService: { isAuthenticated: () => boolean; logout: ReturnType<typeof vi.fn> };

  beforeEach(async () => {
    authService = { isAuthenticated: () => true, logout: vi.fn().mockReturnValue(of(void 0)) };

    await TestBed.configureTestingModule({
      imports: [BaseLayout],
      providers: [provideRouter([]), { provide: AuthService, useValue: authService }],
    }).compileComponents();

    fixture = TestBed.createComponent(BaseLayout);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  // Issue #19 (A4): there was no way to end the session.
  it('has a logout button that ends the session and goes to the login page', () => {
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    fixture.detectChanges();

    const button = (fixture.nativeElement as HTMLElement).querySelector<HTMLButtonElement>(
      'button[aria-label="Sair"]',
    );
    expect(button).not.toBeNull();

    button!.click();

    expect(authService.logout).toHaveBeenCalled();
    expect(navigate).toHaveBeenCalledWith('/login');
  });
});
