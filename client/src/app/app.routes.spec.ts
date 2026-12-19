import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ApplicationRef } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { App } from './app';
import { routes } from './app.routes';
import { authInterceptor } from './services/auth.interceptor';
import { signIn } from './testing/sign-in';

// Приложение целиком: маршрутизатор с проверкой входа, перехватчик запросов и настоящие страницы.
describe('routes', () => {
  let http: HttpTestingController;
  let router: Router;

  // Открывает приложение: с вошедшим пользователем, если передана роль, или без входа.
  async function openApp(role?: string): Promise<void> {
    TestBed.configureTestingModule({
      imports: [App],
      providers: [
        provideRouter(routes),
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    if (role) signIn(role);
    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();
    http = TestBed.inject(HttpTestingController);
    router = TestBed.inject(Router);
  }

  // Открывает страницу по адресу. Запросы страницы к серверу получают ответ с ошибкой:
  // для проверки маршрутов содержимое ответа не важно.
  async function open(url: string): Promise<void> {
    await router.navigateByUrl(url);
    await TestBed.inject(ApplicationRef).whenStable();
    for (const request of http.match(() => true)) {
      // После ошибки в одном из запросов страницы остальные запросы отменяются — их не отвечаем.
      if (!request.cancelled) {
        request.flush(null, { status: 500, statusText: 'Internal Server Error' });
      }
    }
    await TestBed.inject(ApplicationRef).whenStable();
  }

  beforeEach(() => localStorage.clear());

  afterEach(() => {
    localStorage.clear();
    http.verify();
  });

  it('sends a signed-out visitor to the login page', async () => {
    await openApp();

    await open('/plan');

    // Адрес, куда шёл посетитель, сохранён — после входа он вернётся на ту же страницу.
    expect(router.url).toBe('/login?returnUrl=%2Fplan');
  });

  it('opens the pages for a signed-in user', async () => {
    await openApp('user');

    await open('/plan');

    expect(router.url).toBe('/plan');
  });

  it('returns an ordinary user from the admin page to the timer', async () => {
    await openApp('user');

    await open('/admin');

    expect(router.url).toBe('/timer');
  });

  it('opens the admin page for an administrator', async () => {
    await openApp('admin');

    await open('/admin');

    expect(router.url).toBe('/admin');
  });
});
