import { Routes } from '@angular/router';
import { LibraryPage } from './features/library/library-page';
import { PlanPage } from './features/plan/plan-page';
import { ReaderPage } from './features/reader/reader-page';
import { TimerPage } from './features/timer/timer-page';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'timer' },
  { path: 'timer', component: TimerPage },
  { path: 'library', component: LibraryPage },
  // Читалка открывается поверх остального приложения.
  { path: 'library/:id/read', component: ReaderPage },
  { path: 'plan', component: PlanPage },
];
