import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { AuthService } from './auth.service';

describe('AuthService', () => {
  const result = {
    token: 'токен-входа',
    user: { id: 1, login: 'demo', role: 'user' },
  };

  let service: AuthService;
  let http: HttpTestingController;

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(AuthService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    http.verify();
    localStorage.clear();
  });

  it('sends the login and password to the server', () => {
    service.login('demo', 'demo123').subscribe();

    const request = http.expectOne({ method: 'POST', url: '/api/auth/login' });
    expect(request.request.body).toEqual({ login: 'demo', password: 'demo123' });
    request.flush(result);
  });

  it('stores the token and the user after login', () => {
    service.login('demo', 'demo123').subscribe();
    http.expectOne({ method: 'POST', url: '/api/auth/login' }).flush(result);

    expect(service.token()).toBe('токен-входа');
    expect(service.user()?.login).toBe('demo');
    expect(service.isLoggedIn()).toBe(true);
    expect(service.isAdmin()).toBe(false);
  });

  it('registers with a request to the server', () => {
    service.register('oleg', 'parol-123').subscribe();

    const request = http.expectOne({ method: 'POST', url: '/api/auth/register' });
    expect(request.request.body).toEqual({ login: 'oleg', password: 'parol-123' });
    request.flush(result);
  });

  it('restores the session saved in the browser', () => {
    localStorage.setItem('study-tracker.token', 'токен-входа');
    localStorage.setItem(
      'study-tracker.user',
      JSON.stringify({ id: 2, login: 'admin', role: 'admin' }),
    );

    // Служба создаётся заново — так же, как после перезагрузки страницы.
    const restored = TestBed.runInInjectionContext(() => new AuthService());

    expect(restored.isLoggedIn()).toBe(true);
    expect(restored.isAdmin()).toBe(true);
    expect(restored.token()).toBe('токен-входа');
  });

  it('does not restore the session without a token', () => {
    localStorage.setItem(
      'study-tracker.user',
      JSON.stringify({ id: 1, login: 'demo', role: 'user' }),
    );

    const restored = TestBed.runInInjectionContext(() => new AuthService());
    expect(restored.isLoggedIn()).toBe(false);
  });

  it('clears the saved session on logout', () => {
    service.login('demo', 'demo123').subscribe();
    http.expectOne({ method: 'POST', url: '/api/auth/login' }).flush(result);

    service.logout();

    expect(service.isLoggedIn()).toBe(false);
    expect(service.token()).toBeNull();
    expect(localStorage.length).toBe(0);
  });

  it('keeps the user signed out when the password is wrong', () => {
    service.login('demo', 'неверный').subscribe({ error: () => undefined });
    http
      .expectOne({ method: 'POST', url: '/api/auth/login' })
      .flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(service.isLoggedIn()).toBe(false);
    expect(localStorage.length).toBe(0);
  });
});
