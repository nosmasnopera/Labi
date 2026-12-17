import { Routes } from '@angular/router';
import { LibraryPage } from './features/library/library-page';
import { TimerPage } from './features/timer/timer-page';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'timer' },
  { path: 'timer', component: TimerPage },
  { path: 'library', component: LibraryPage }
];
