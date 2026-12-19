import { Routes } from '@angular/router';
import { LibraryPage } from './features/library/library-page';
import { AdminPage } from './features/admin/admin-page';
import { LoginPage } from './features/login/login-page';
import { PlanPage } from './features/plan/plan-page';
import { ReaderPage } from './features/reader/reader-page';
import { TimerPage } from './features/timer/timer-page';
import { adminGuard, authGuard } from './services/auth.guards';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'timer' },
  // Страница входа открыта всем. Остальные страницы — только вошедшим пользователям.
  { path: 'login', component: LoginPage },
  { path: 'timer', component: TimerPage, canActivate: [authGuard] },
  { path: 'library', component: LibraryPage, canActivate: [authGuard] },
  // Читалка открывается поверх остального приложения.
  { path: 'library/:id/read', component: ReaderPage, canActivate: [authGuard] },
  { path: 'plan', component: PlanPage, canActivate: [authGuard] },
  { path: 'admin', component: AdminPage, canActivate: [authGuard, adminGuard] },
];
