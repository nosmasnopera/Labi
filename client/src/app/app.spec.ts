import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideHttpClient } from '@angular/common/http';
import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { AuthService } from './services/auth.service';
import { signIn } from './testing/sign-in';
import { App } from './app';

// Страница входа: после выхода кнопка «Выйти» открывает её.
@Component({ selector: 'app-login', template: '' })
class LoginStub {}

describe('App', () => {
  let element: HTMLElement;
  let http: HttpTestingController;

  // Создаёт приложение. Если передана роль, пользователь считается вошедшим.
  async function createApp(role?: string): Promise<void> {
    TestBed.configureTestingModule({
      imports: [App],
      providers: [
        provideRouter([{ path: 'login', component: LoginStub }]),
        provideHttpClient(),
        provideHttpClientTesting(),
      ],
    });
    // Вход выполняется до создания приложения: тогда пользователь сразу есть в шапке.
    if (role) signIn(role);
    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();
    element = fixture.nativeElement;
    http = TestBed.inject(HttpTestingController);
  }

  beforeEach(() => localStorage.clear());

  afterEach(() => {
    localStorage.clear();
    http.verify();
  });

  it('shows the app name in the header', async () => {
    await createApp();

    expect(element.querySelector('.header__logo')?.textContent).toContain('Дневник учёбы');
  });

  it('hides the sections from a signed-out visitor', async () => {
    await createApp();

    expect(element.querySelector('.nav')).toBeNull();
    expect(element.textContent).not.toContain('Выйти');
  });

  it('shows the sections and the login of a signed-in user', async () => {
    await createApp('user');

    expect(element.querySelector('a[href="/library"]')).toBeTruthy();
    expect(element.querySelector('.account__login')?.textContent).toBe('demo');
    // Список пользователей видит только администратор.
    expect(element.querySelector('a[href="/admin"]')).toBeNull();
  });

  it('shows the user list link to an administrator', async () => {
    await createApp('admin');

    expect(element.querySelector('a[href="/admin"]')).toBeTruthy();
  });

  it('ends the session when the user clicks the logout button', async () => {
    await createApp('user');

    element.querySelector<HTMLButtonElement>('.account .button')!.click();

    expect(TestBed.inject(AuthService).isLoggedIn()).toBe(false);
  });
});
