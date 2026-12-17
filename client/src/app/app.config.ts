import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideHttpClient, withFetch } from '@angular/common/http';
import { provideRouter } from '@angular/router';

import { routes } from './app.routes';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(routes),
    // Запросы к API отправляются через fetch. Адреса начинаются с /api —
    // при разработке их перенаправляет на бэкенд прокси из proxy.conf.json.
    provideHttpClient(withFetch()),
  ],
};
