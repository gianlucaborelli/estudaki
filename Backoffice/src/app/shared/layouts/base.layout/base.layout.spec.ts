import { BreakpointObserver } from '@angular/cdk/layout';
import { Component } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { BehaviorSubject, of } from 'rxjs';
import { AuthService } from '../../../modules/login/auth.service';
import { BaseLayout } from './base.layout';

@Component({ template: '' })
class Page {}

describe('BaseLayout', () => {
  let component: BaseLayout;
  let fixture: ComponentFixture<BaseLayout>;
  let authService: { isAuthenticated: () => boolean; logout: ReturnType<typeof vi.fn> };

  let small: BehaviorSubject<{ matches: boolean }>;

  beforeEach(async () => {
    const stored = new Map<string, string>();
    vi.stubGlobal('localStorage', {
      getItem: (key: string) => stored.get(key) ?? null,
      setItem: (key: string, value: string) => stored.set(key, value),
    });
    small = new BehaviorSubject<{ matches: boolean }>({ matches: false });
    authService = { isAuthenticated: () => true, logout: vi.fn().mockReturnValue(of(void 0)) };

    await TestBed.configureTestingModule({
      imports: [BaseLayout],
      providers: [
        provideRouter([{ path: '**', component: Page }]),
        { provide: AuthService, useValue: authService },
        { provide: BreakpointObserver, useValue: { observe: () => small } },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(BaseLayout);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  afterEach(() => vi.unstubAllGlobals());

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

  const element = () => fixture.nativeElement as HTMLElement;
  const links = () => Array.from(element().querySelectorAll<HTMLAnchorElement>('nav a'));
  const menuButton = () => element().querySelector<HTMLButtonElement>('button.menu-toggle')!;
  const isOpen = () =>
    element().querySelector('mat-sidenav')!.classList.contains('mat-drawer-opened');

  it('lists the pages as links, without a section title', () => {
    expect(
      links().map((link) => [
        link.querySelector('.label')?.textContent?.trim(),
        link.getAttribute('href'),
      ]),
    ).toEqual([
      ['Analytics', '/'],
      ['Provas', '/exams'],
      ['IA', '/ai'],
    ]);
    expect(element().querySelector('.menu-section')).toBeNull();
    expect(element().querySelector('mat-sidenav img')).toBeNull();
  });

  it.each([
    ['/', 'Analytics'],
    ['/exams/42', 'Provas'],
    ['/ai/usage', 'IA'],
    ['/ai/prompts/review-question/edit', 'IA'],
  ])('marks the current page on %s', async (url, label) => {
    await TestBed.inject(Router).navigateByUrl(url);
    await fixture.whenStable();

    const current = links().filter((link) => link.getAttribute('aria-current') === 'page');
    expect(current.map((link) => link.querySelector('.label')?.textContent?.trim())).toEqual([
      label,
    ]);
  });

  it('stays open on a large screen and shrinks to the icons, remembering the choice', async () => {
    expect(isOpen()).toBe(true);
    expect(menuButton().getAttribute('aria-expanded')).toBe('true');

    menuButton().click();
    await fixture.whenStable();

    expect(isOpen()).toBe(true);
    expect(element().querySelector('mat-sidenav')!.classList).toContain('collapsed');
    expect(menuButton().getAttribute('aria-expanded')).toBe('false');

    const other = TestBed.createComponent(BaseLayout);
    await other.whenStable();
    expect((other.nativeElement as HTMLElement).querySelector('mat-sidenav')!.classList).toContain(
      'collapsed',
    );
  });

  it('is a drawer on a small screen and closes after choosing a page', async () => {
    small.next({ matches: true });
    await fixture.whenStable();
    expect(isOpen()).toBe(false);

    menuButton().click();
    await fixture.whenStable();
    expect(isOpen()).toBe(true);
    expect(element().querySelector('mat-sidenav')!.classList).not.toContain('collapsed');

    links()[1].click();
    await fixture.whenStable();
    expect(isOpen()).toBe(false);
  });

  it.each([
    ['the backdrop', () => element().querySelector<HTMLElement>('.mat-drawer-backdrop')!.click()],
    [
      'Escape',
      () =>
        element()
          .querySelector('mat-sidenav')!
          .dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' })),
    ],
  ])('closes the drawer with %s', async (_, close) => {
    small.next({ matches: true });
    await fixture.whenStable();
    menuButton().click();
    await fixture.whenStable();
    expect(isOpen()).toBe(true);

    close();
    await fixture.whenStable();

    expect(isOpen()).toBe(false);
  });
});
