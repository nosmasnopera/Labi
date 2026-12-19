import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import {
  HttpTestingController,
  TestRequest,
  provideHttpClientTesting,
} from '@angular/common/http/testing';
import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import {
  ActivatedRouteSnapshot,
  CanActivateFn,
  Router,
  RouterStateSnapshot,
} from '@angular/router';
import { provideRouter } from '@angular/router';
import { signIn } from '../testing/sign-in';
import { AuthService } from './auth.service';
import { authInterceptor } from './auth.interceptor';
import { adminGuard, authGuard } from './auth.guards';

// Пустая страница: для проверок нужен только адрес, который открыт в приложении.
@Component({ selector: 'app-blank', template: '' })
class BlankPage {}

describe('authInterceptor', () => {
  let http: HttpClient;
  let testing: HttpTestingController;
  let auth: AuthService;
  let router: Router;

  // Вход сохраняется в браузере — хранилище очищается, чтобы тесты не влияли друг на друга.
  beforeEach(async () => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
        provideRouter([
          { path: 'login', component: BlankPage },
          { path: 'library', component: BlankPage },
        ]),
      ],
    });
    http = TestBed.inject(HttpClient);
    testing = TestBed.inject(HttpTestingController);
    auth = TestBed.inject(AuthService);
    router = TestBed.inject(Router);
    // Открыта страница библиотеки — с неё и отправляются запросы.
    await router.navigateByUrl('/library');
  });

  afterEach(() => {
    localStorage.clear();
    testing.verify();
  });

  it('adds the token to requests when the user is signed in', () => {
    signIn();

    http.get('/api/books').subscribe();
    const request = testing.expectOne({ method: 'GET', url: '/api/books' });
    expect(request.request.headers.get('Authorization')).toBe('Bearer токен-входа');
    request.flush([]);
  });

  it('does not add a token when the user is signed out', () => {
    http.get('/api/books').subscribe();
    const request = testing.expectOne({ method: 'GET', url: '/api/books' });
    expect(request.request.headers.has('Authorization')).toBe(false);
    request.flush([]);
  });

  it('ends the session and opens the login page when the token is rejected', async () => {
    signIn();
    http.get('/api/books').subscribe({ error: () => undefined });
    reject(testing.expectOne({ method: 'GET', url: '/api/books' }));

    expect(auth.isLoggedIn()).toBe(false);
    // Переход на другую страницу выполняется асинхронно — даём ему завершиться.
    await new Promise((resolve) => setTimeout(resolve));
    expect(router.url).toBe('/login');
  });

  it('keeps the session when the server rejects a repeated login', () => {
    signIn();
    http
      .post('/api/auth/login', { login: 'demo', password: 'неверный' })
      .subscribe({ error: () => undefined });
    reject(testing.expectOne({ method: 'POST', url: '/api/auth/login' }));

    expect(auth.isLoggedIn()).toBe(true);
    expect(router.url).toBe('/library');
  });
});

// Сервер отвечает, что вход недействителен.
function reject(request: TestRequest): void {
  request.flush(null, { status: 401, statusText: 'Unauthorized' });
}

describe('authGuard', () => {
  // Запускает проверку так же, как маршрутизатор перед открытием страницы по адресу url.
  function run(guard: CanActivateFn, url = '/library') {
    return TestBed.runInInjectionContext(() =>
      guard({} as ActivatedRouteSnapshot, { url } as RouterStateSnapshot),
    );
  }

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
  });

  afterEach(() => {
    localStorage.clear();
    TestBed.inject(HttpTestingController).verify();
  });

  it('sends a signed-out visitor to the login page', () => {
    // В адресе страницы входа запомнен адрес, куда шёл посетитель.
    expect(run(authGuard).toString()).toBe('/login?returnUrl=%2Flibrary');
  });

  it('lets a signed-in user through', () => {
    signIn();

    expect(run(authGuard)).toBe(true);
  });

  it('lets only an administrator to the admin page', () => {
    signIn('user');
    expect(run(adminGuard).toString()).toBe('/timer');

    // Входит администратор.
    TestBed.inject(AuthService).login('admin', 'admin123').subscribe();
    TestBed.inject(HttpTestingController)
      .expectOne({ method: 'POST', url: '/api/auth/login' })
      .flush({ token: 'токен', user: { id: 2, login: 'admin', role: 'admin' } });
    expect(run(adminGuard)).toBe(true);
  });
});
