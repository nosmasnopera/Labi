import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Observable, tap } from 'rxjs';
import { AuthResult, User } from '../models';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);

  private readonly currentUser = signal<User | null>(restoreUser());

  // Пользователь, который вошёл в приложение, — только для чтения.
  readonly user = this.currentUser.asReadonly();
  // Выполнен ли вход.
  readonly isLoggedIn = computed(() => this.currentUser() !== null);
  // Администратор видит список пользователей.
  readonly isAdmin = computed(() => this.currentUser()?.role === 'admin');
  // Токен входа. Его добавляет к запросам перехватчик (auth.interceptor.ts).
  readonly token = signal<string | null>(localStorage.getItem(TOKEN_KEY));

  // Войти: сервер проверяет логин и пароль и возвращает токен.
  login(login: string, password: string): Observable<AuthResult> {
    return this.http
      .post<AuthResult>('/api/auth/login', { login, password })
      .pipe(tap((result) => this.remember(result)));
  }

  // Зарегистрироваться: сервер создаёт пользователя и сразу выполняет вход.
  register(login: string, password: string): Observable<AuthResult> {
    return this.http
      .post<AuthResult>('/api/auth/register', { login, password })
      .pipe(tap((result) => this.remember(result)));
  }

  // Закончить работу: токен и сведения о пользователе удаляются из браузера.
  logout(): void {
    localStorage.removeItem(TOKEN_KEY);
    localStorage.removeItem(USER_KEY);
    this.token.set(null);
    this.currentUser.set(null);
  }

  // Токен сохраняется в браузере, чтобы вход сохранялся после перезагрузки страницы.
  private remember(result: AuthResult): void {
    localStorage.setItem(TOKEN_KEY, result.token);
    localStorage.setItem(USER_KEY, JSON.stringify(result.user));
    this.token.set(result.token);
    this.currentUser.set(result.user);
  }
}

// Ключи, под которыми токен и пользователь хранятся в браузере.
const TOKEN_KEY = 'study-tracker.token';
const USER_KEY = 'study-tracker.user';

// Пользователь, который вошёл раньше, — по сведениям, сохранённым в браузере.
function restoreUser(): User | null {
  const stored = localStorage.getItem(USER_KEY);
  if (!stored || !localStorage.getItem(TOKEN_KEY)) return null;
  try {
    return JSON.parse(stored) as User;
  } catch {
    return null;
  }
}
