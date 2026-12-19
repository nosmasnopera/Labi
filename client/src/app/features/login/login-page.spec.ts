import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap } from '@angular/router';
import { Router } from '@angular/router';
import { AuthService } from '../../services/auth.service';
import { LoginPage } from './login-page';

describe('LoginPage', () => {
  let fixture: ComponentFixture<LoginPage>;
  let page: HTMLElement;
  let http: HttpTestingController;
  let auth: AuthService;
  // Адреса, по которым уходила бы страница после входа.
  const navigations: string[] = [];

  // Открывает страницу входа. В returnUrl передаётся адрес, с которого пришёл посетитель.
  async function createPage(returnUrl?: string): Promise<void> {
    const queryParams = returnUrl ? { returnUrl } : {};
    TestBed.configureTestingModule({
      imports: [LoginPage],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { queryParamMap: convertToParamMap(queryParams) } },
        },
        // Вместо маршрутизатора — запись адресов: настоящая навигация в тесте не нужна.
        {
          provide: Router,
          useValue: {
            navigateByUrl: (url: string) => {
              navigations.push(url);
              return Promise.resolve(true);
            },
          },
        },
      ],
    });
    fixture = TestBed.createComponent(LoginPage);
    page = fixture.nativeElement;
    http = TestBed.inject(HttpTestingController);
    auth = TestBed.inject(AuthService);
    // Поля формы готовы к вводу только после полной подготовки страницы.
    await fixture.whenStable();
    fixture.detectChanges();
  }

  // Заполняет поля логина и пароля.
  function fill(login: string, password: string): void {
    const loginInput = page.querySelector<HTMLInputElement>('#login')!;
    loginInput.value = login;
    loginInput.dispatchEvent(new Event('input'));
    const passwordInput = page.querySelector<HTMLInputElement>('#password')!;
    passwordInput.value = password;
    passwordInput.dispatchEvent(new Event('input'));
    fixture.detectChanges();
  }

  beforeEach(() => {
    localStorage.clear();
    navigations.length = 0;
  });

  afterEach(() => {
    localStorage.clear();
    http.verify();
  });

  it('sends the login and password and opens the timer page', async () => {
    await createPage();
    fill('demo', 'demo123');
    page.querySelector<HTMLFormElement>('form')!.dispatchEvent(new Event('submit'));

    const request = http.expectOne({ method: 'POST', url: '/api/auth/login' });
    expect(request.request.body).toEqual({ login: 'demo', password: 'demo123' });
    request.flush({ token: 'токен', user: { id: 1, login: 'demo', role: 'user' } });
    fixture.detectChanges();

    expect(auth.isLoggedIn()).toBe(true);
    expect(navigations).toEqual(['/timer']);
  });

  it('returns to the page the visitor came from', async () => {
    await createPage('/library');
    fill('demo', 'demo123');
    page.querySelector<HTMLFormElement>('form')!.dispatchEvent(new Event('submit'));
    http
      .expectOne({ method: 'POST', url: '/api/auth/login' })
      .flush({ token: 'токен', user: { id: 1, login: 'demo', role: 'user' } });
    fixture.detectChanges();

    expect(navigations).toEqual(['/library']);
  });

  it('shows the error when the login or the password is wrong', async () => {
    await createPage();
    fill('demo', 'неверный');
    page.querySelector<HTMLFormElement>('form')!.dispatchEvent(new Event('submit'));
    http
      .expectOne({ method: 'POST', url: '/api/auth/login' })
      .flush(
        { title: 'Неверный логин или пароль', status: 401 },
        { status: 401, statusText: 'Unauthorized' },
      );
    fixture.detectChanges();

    expect(page.querySelector('.notice')?.textContent).toContain('Неверный логин или пароль');
    expect(auth.isLoggedIn()).toBe(false);
    expect(navigations).toEqual([]);
  });

  it('registers a new user and signs them in', async () => {
    await createPage();
    page.querySelectorAll<HTMLButtonElement>('.login__tab')[1].click();
    fixture.detectChanges();
    fill('oleg', 'parol-123');
    page.querySelector<HTMLFormElement>('form')!.dispatchEvent(new Event('submit'));

    const request = http.expectOne({ method: 'POST', url: '/api/auth/register' });
    expect(request.request.body).toEqual({ login: 'oleg', password: 'parol-123' });
    request.flush({ token: 'токен', user: { id: 2, login: 'oleg', role: 'user' } });
    fixture.detectChanges();

    expect(auth.user()?.login).toBe('oleg');
    expect(navigations).toEqual(['/timer']);
  });

  it('shows the field errors of registration under the fields', async () => {
    await createPage();
    page.querySelectorAll<HTMLButtonElement>('.login__tab')[1].click();
    fixture.detectChanges();
    fill('иван', '123');
    page.querySelector<HTMLFormElement>('form')!.dispatchEvent(new Event('submit'));
    http.expectOne({ method: 'POST', url: '/api/auth/register' }).flush(
      {
        title: 'Проверка данных не пройдена',
        status: 400,
        errors: {
          login: ['Логин: латинские буквы, цифры, знак «_» или «-»'],
          password: ['Пароль — не меньше 6 символов'],
        },
      },
      { status: 400, statusText: 'Bad Request' },
    );
    fixture.detectChanges();

    const errors = Array.from(page.querySelectorAll('.field__error')).map(
      (node) => node.textContent,
    );
    expect(errors).toEqual([
      'Логин: латинские буквы, цифры, знак «_» или «-»',
      'Пароль — не меньше 6 символов',
    ]);
  });
});
