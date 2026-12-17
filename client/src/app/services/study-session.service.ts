import { Injectable, computed, signal } from '@angular/core';
import { Observable, of } from 'rxjs';
import { delay } from 'rxjs/operators';
import { StudySession } from '../models';
import { durationSeconds } from '../shared/time';

@Injectable({ providedIn: 'root' })
export class StudySessionService {
  private readonly storageKey = 'study-tracker.sessions';

  // Все занятия: новые наверху списка.
  private readonly state = signal<StudySession[]>(restore(this.storageKey));
  private nextId = this.state().reduce((max, session) => Math.max(max, session.id), 0) + 1;

  // Все занятия — только для чтения.
  readonly sessions = this.state.asReadonly();
  // Незавершённое занятие. Одновременно может идти только одно.
  readonly activeSession = computed(() => this.state().find((session) => session.endedAt === null) ?? null);

  // Начать новое занятие.
  start(note: string | null): Observable<StudySession> {
    const session: StudySession = {
      id: this.nextId++,
      note,
      startedAt: new Date().toISOString(),
      endedAt: null
    };
    this.state.update((sessions) => [session, ...sessions]);
    this.save();
    return respond(session);
  }

  // Завершить занятие.
  finish(id: number): Observable<StudySession> {
    const now = new Date().toISOString();
    this.state.update((sessions) =>
      sessions.map((session) => (session.id === id ? { ...session, endedAt: now } : session))
    );
    this.save();
    return respond(this.state().find((session) => session.id === id)!);
  }

  // Удалить запись о занятии.
  remove(id: number): Observable<void> {
    this.state.update((sessions) => sessions.filter((session) => session.id !== id));
    this.save();
    return respond(undefined);
  }

  // Суммарная длительность завершённых занятий, начавшихся не раньше момента from (в мс).
  totalSeconds(from: number): number {
    return this.state()
      .filter((session) => session.endedAt !== null && Date.parse(session.startedAt) >= from)
      .reduce((sum, session) => sum + durationSeconds(session), 0);
  }

  private save(): void {
    localStorage.setItem(this.storageKey, JSON.stringify(this.state()));
  }
}

// Имитирует задержку сети — как у настоящего запроса к серверу.
function respond<T>(value: T): Observable<T> {
  return of(value).pipe(delay(300));
}

// Читает сохранённые занятия из localStorage.
function restore(storageKey: string): StudySession[] {
  const raw = localStorage.getItem(storageKey);
  if (!raw) return [];
  try {
    return JSON.parse(raw) as StudySession[];
  } catch {
    return [];
  }
}
