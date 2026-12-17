import { Injectable, computed, effect, signal } from '@angular/core';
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
  // Текущее время в мс. Обновляется каждую секунду, пока идёт занятие.
  private readonly now = signal(Date.now());

  // Все занятия — только для чтения.
  readonly sessions = this.state.asReadonly();
  // Незавершённое занятие. Одновременно может идти только одно.
  readonly activeSession = computed(
    () => this.state().find((session) => session.endedAt === null) ?? null,
  );
  // Сколько секунд идёт текущее занятие.
  readonly elapsedSeconds = computed(() => {
    const active = this.activeSession();
    return active ? Math.max(0, Math.floor((this.now() - Date.parse(active.startedAt)) / 1000)) : 0;
  });

  constructor() {
    // Пока занятие идёт, обновляем текущее время каждую секунду.
    effect((onCleanup) => {
      if (!this.activeSession()) return;
      this.now.set(Date.now());
      const timer = setInterval(() => this.now.set(Date.now()), 1000);
      onCleanup(() => clearInterval(timer));
    });
  }

  // Начать новое занятие. Если оно идёт по книге, в bookId передаётся id книги.
  start(note: string | null, bookId: number | null = null): Observable<StudySession> {
    const session: StudySession = {
      id: this.nextId++,
      note,
      bookId,
      startedAt: new Date().toISOString(),
      endedAt: null,
    };
    this.state.update((sessions) => [session, ...sessions]);
    this.save();
    return respond(session);
  }

  // Завершить занятие.
  finish(id: number): Observable<StudySession> {
    const now = new Date().toISOString();
    this.state.update((sessions) =>
      sessions.map((session) => (session.id === id ? { ...session, endedAt: now } : session)),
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

  // Убирает из истории ссылку на удалённую книгу.
  forgetBook(bookId: number): void {
    this.state.update((sessions) =>
      sessions.map((session) =>
        session.bookId === bookId ? { ...session, bookId: null } : session,
      ),
    );
    this.save();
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
