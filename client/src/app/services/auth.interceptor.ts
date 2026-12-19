import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { AuthService } from './auth.service';

// Добавляет токен входа к каждому запросу к API.
// Если сервер ответил, что токен недействителен (401), вход прекращается и открывается страница входа.
export const authInterceptor: HttpInterceptorFn = (request, next) => {
  // Службы берутся здесь, а не в обработчике ошибки: он срабатывает позже, вне контекста внедрения.
  const auth = inject(AuthService);
  const router = inject(Router);
  const token = auth.token();
  const authorized = token
    ? request.clone({ setHeaders: { Authorization: `Bearer ${token}` } })
    : request;

  return next(authorized).pipe(
    catchError((error: unknown) => {
      // Запросы входа и регистрации сами отвечают 401 на неверные данные — это не потеря входа.
      const loginRequest = request.url.startsWith('/api/auth/');
      if (
        error instanceof HttpErrorResponse &&
        error.status === 401 &&
        auth.isLoggedIn() &&
        !loginRequest
      ) {
        auth.logout();
        void router.navigate(['/login']);
      }
      return throwError(() => error);
    }),
  );
};
