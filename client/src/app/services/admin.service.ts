import { HttpClient } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { Observable, map, tap } from 'rxjs';
import { UserSummary } from '../models';

@Injectable({ providedIn: 'root' })
export class AdminService {
  private readonly http = inject(HttpClient);

  private readonly state = signal<UserSummary[]>([]);

  // Все пользователи со статистикой занятий — только для чтения.
  readonly users = this.state.asReadonly();

  // Загружает список пользователей с сервера. Он доступен только администратору.
  load(): Observable<void> {
    return this.http.get<UserSummary[]>('/api/admin/users').pipe(
      tap((users) => this.state.set(users)),
      map(() => undefined),
    );
  }
}
