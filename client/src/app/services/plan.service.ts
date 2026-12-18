import { Injectable, signal } from '@angular/core';
import { Observable, of } from 'rxjs';
import { delay } from 'rxjs/operators';
import { PlanEntry } from '../models';

@Injectable({ providedIn: 'root' })
export class PlanService {
  private readonly storageKey = 'study-tracker.plan';

  // Записи месяца, который показан в календаре.
  private readonly state = signal<PlanEntry[]>([]);
  private nextId = restore(this.storageKey).reduce((max, entry) => Math.max(max, entry.id), 0) + 1;

  // Записи показанного месяца — только для чтения.
  readonly entries = this.state.asReadonly();

  // Загружает записи одного месяца (month — от 0 до 11).
  load(year: number, month: number): Observable<void> {
    const prefix = `${year}-${String(month + 1).padStart(2, '0')}-`;
    this.state.set(restore(this.storageKey).filter((entry) => entry.date.startsWith(prefix)));
    return respond(undefined);
  }

  // Добавить запись на день.
  add(date: string, text: string): Observable<PlanEntry> {
    const entry: PlanEntry = { id: this.nextId++, date, text };
    this.state.update((entries) => [...entries, entry]);
    this.save();
    return respond(entry);
  }

  // Удалить запись.
  remove(id: number): Observable<void> {
    this.state.update((entries) => entries.filter((entry) => entry.id !== id));
    this.save();
    return respond(undefined);
  }

  private save(): void {
    const others = restore(this.storageKey).filter(
      (entry) => !this.state().some((shown) => shown.id === entry.id),
    );
    localStorage.setItem(this.storageKey, JSON.stringify([...others, ...this.state()]));
  }
}

// Имитирует задержку сети — как у настоящего запроса к серверу.
function respond<T>(value: T): Observable<T> {
  return of(value).pipe(delay(300));
}

// Читает сохранённые записи плана из localStorage.
function restore(storageKey: string): PlanEntry[] {
  const raw = localStorage.getItem(storageKey);
  if (!raw) return [];
  try {
    return JSON.parse(raw) as PlanEntry[];
  } catch {
    return [];
  }
}
