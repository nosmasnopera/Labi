import { HttpTestingController } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { AuthService } from '../services/auth.service';

// Выполняет вход в тестах — тем же запросом к серверу, что и страница входа.
// Для теста нужно подключить provideHttpClient() и provideHttpClientTesting()
// и вызвать вход до того, как создан проверяемый компонент.
export function signIn(role = 'user'): void {
  TestBed.inject(AuthService).login('demo', 'demo123').subscribe();
  TestBed.inject(HttpTestingController)
    .expectOne({ method: 'POST', url: '/api/auth/login' })
    .flush({ token: 'токен-входа', user: { id: 1, login: 'demo', role } });
}
