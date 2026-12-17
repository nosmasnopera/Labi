import { HttpClient } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { Observable } from 'rxjs';
import { map, tap } from 'rxjs/operators';
import { PagedResult, PlanEntry } from '../models';
import { MAX_PAGE_SIZE } from '../shared/api';
import { toDateKey } from '../shared/calendar';

@Injectable({ providedIn: 'root' })
export class PlanService {
  private readonly http = inject(HttpClient);

  // Записи месяца, который показан в календаре.
  private readonly state = signal<PlanEntry[]>([]);

  // Записи показанного месяца — только для чтения.
  readonly entries = this.state.asReadonly();

  // Загружает записи одного месяца (month — от 0 до 11).
  load(year: number, month: number): Observable<void> {
    return this.http
      .get<PagedResult<PlanEntry>>('/api/plan', {
        params: {
          from: toDateKey(new Date(year, month, 1)),
          to: toDateKey(new Date(year, month + 1, 0)),
          pageSize: MAX_PAGE_SIZE,
        },
      })
      .pipe(
        tap((page) => this.state.set(page.items)),
        map(() => undefined),
      );
  }

  // Добавить запись на день.
  add(date: string, text: string): Observable<PlanEntry> {
    return this.http
      .post<PlanEntry>('/api/plan', { date, text })
      .pipe(tap((entry) => this.state.update((entries) => [...entries, entry])));
  }

  // Удалить запись.
  remove(id: number): Observable<void> {
    return this.http
      .delete<void>(`/api/plan/${id}`)
      .pipe(tap(() => this.state.update((entries) => entries.filter((entry) => entry.id !== id))));
  }
}
