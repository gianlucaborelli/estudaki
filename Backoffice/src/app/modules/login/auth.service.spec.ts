import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { AuthService } from './auth.service';

describe('AuthService', () => {
  let service: AuthService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(AuthService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  // Issue #19 (A4): logout only cleared local state; the session cookie stayed valid.
  it('ends the session on the server and clears the current user on logout', () => {
    service.checkAuth().subscribe();
    http.expectOne('/api/identity/me').flush({ isAuthenticated: true, userId: 'user-1' });
    expect(service.isAuthenticated()).toBe(true);

    let completed = false;
    service.logout().subscribe(() => (completed = true));

    const request = http.expectOne('/api/identity/logout');
    expect(request.request.method).toBe('POST');
    expect(request.request.withCredentials).toBe(true);
    request.flush(null, { status: 204, statusText: 'No Content' });

    expect(completed).toBe(true);
    expect(service.isAuthenticated()).toBe(false);
  });

  it('clears the current user even if the logout request fails', () => {
    service.checkAuth().subscribe();
    http.expectOne('/api/identity/me').flush({ isAuthenticated: true, userId: 'user-1' });

    service.logout().subscribe();
    http.expectOne('/api/identity/logout').flush(null, { status: 500, statusText: 'Error' });

    expect(service.isAuthenticated()).toBe(false);
  });
});
