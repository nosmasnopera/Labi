import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideHttpClient, withFetch, withInterceptors } from '@angular/common/http';
import { provideRouter } from '@angular/router';

import { routes } from './app.routes';
import { authInterceptor } from './services/auth.interceptor';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(routes),
    // Запросы к API отправляются через fetch. Адреса начинаются с /api —
    // при разработке их перенаправляет на бэкенд прокси из proxy.conf.json.
    // Перехватчик добавляет к каждому запросу токен входа.
    provideHttpClient(withFetch(), withInterceptors([authInterceptor])),
  ],
};
