import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from './auth.service';

// Пропускает на страницу только вошедшего пользователя. Остальных направляет на страницу входа
// и передаёт ей адрес страницы, чтобы после входа вернуться туда же.
export const authGuard: CanActivateFn = (_route, state) => {
  const auth = inject(AuthService);
  const router = inject(Router);
  return auth.isLoggedIn()
    ? true
    : router.createUrlTree(['/login'], { queryParams: { returnUrl: state.url } });
};

// Страница администратора доступна только с ролью admin. Остальных возвращает к таймеру.
export const adminGuard: CanActivateFn = () => {
  return inject(AuthService).isAdmin() ? true : inject(Router).createUrlTree(['/timer']);
};
