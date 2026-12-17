import { HttpClient } from '@angular/common/http';
import { Injectable, computed, effect, inject, signal } from '@angular/core';
import { Observable, forkJoin } from 'rxjs';
import { finalize, map, tap } from 'rxjs/operators';
import { PagedResult, SessionStats, StudySession } from '../models';
import { startOfToday } from '../shared/time';

// Сколько занятий загружается за один раз.
const PAGE_SIZE = 10;

@Injectable({ providedIn: 'root' })
export class StudySessionService {
  private readonly http = inject(HttpClient);
  private readonly url = '/api/sessions';

  // Загруженные страницы истории: новые наверху.
  private readonly state = signal<StudySession[]>([]);
  private readonly active = signal<StudySession | null>(null);
  // Текущее время в мс. Обновляется каждую секунду, пока идёт занятие.
  private readonly now = signal(Date.now());

  // Загруженные занятия — только для чтения.
  readonly sessions = this.state.asReadonly();
  // Незавершённое занятие. Одновременно может идти только одно.
  readonly activeSession = this.active.asReadonly();
  // Сколько секунд идёт текущее занятие.
  readonly elapsedSeconds = computed(() => {
    const active = this.active();
    return active ? Math.max(0, Math.floor((this.now() - Date.parse(active.startedAt)) / 1000)) : 0;
  });
  // Суммарное время завершённых занятий: с начала сегодняшнего дня и за всё время.
  readonly stats = signal<SessionStats>({ periodSeconds: 0, totalSeconds: 0, finishedCount: 0 });
  // Есть ли в истории занятия, которые ещё не загружены.
  readonly hasMore = signal(false);
  // Завершилась ли первая загрузка истории — успешная или с ошибкой.
  readonly loaded = signal(false);

  constructor() {
    // Пока занятие идёт, обновляем текущее время каждую секунду.
    effect((onCleanup) => {
      if (!this.activeSession()) return;
      this.now.set(Date.now());
      const timer = setInterval(() => this.now.set(Date.now()), 1000);
      onCleanup(() => clearInterval(timer));
    });
  }

  // Загружает первую страницу истории, текущее занятие и суммарное время.
  load(): Observable<void> {
    return forkJoin({
      page: this.http.get<PagedResult<StudySession>>(this.url, { params: { pageSize: PAGE_SIZE } }),
      active: this.http.get<StudySession | null>(`${this.url}/active`),
      stats: this.requestStats(),
    }).pipe(
      map(({ page, active, stats }) => {
        this.state.set(page.items);
        this.hasMore.set(page.items.length < page.totalCount);
        this.active.set(active);
        this.stats.set(stats);
      }),
      finalize(() => this.loaded.set(true)),
    );
  }

  // Подгружает следующую страницу истории.
  loadMore(): Observable<void> {
    const page = this.sessions().length / PAGE_SIZE + 1;
    return this.http
      .get<PagedResult<StudySession>>(this.url, { params: { page, pageSize: PAGE_SIZE } })
      .pipe(
        tap((result) => {
          this.state.update((sessions) => [...sessions, ...result.items]);
          this.hasMore.set(this.sessions().length < result.totalCount);
        }),
        map(() => undefined),
      );
  }

  // Начать новое занятие. Если оно идёт по книге, в bookId передаётся id книги.
  start(note: string | null, bookId: number | null = null): Observable<StudySession> {
    return this.http.post<StudySession>(this.url, { note, bookId }).pipe(
      tap((session) => {
        this.active.set(session);
        this.state.update((sessions) => [session, ...sessions]);
      }),
    );
  }

  // Завершить занятие.
  finish(id: number): Observable<StudySession> {
    return this.http.put<StudySession>(`${this.url}/${id}`, {}).pipe(
      tap((session) => {
        this.replace(session);
        this.active.set(null);
        this.refreshStats();
      }),
    );
  }

  // Удалить запись о занятии.
  remove(id: number): Observable<void> {
    return this.http.delete<void>(`${this.url}/${id}`).pipe(
      tap(() => {
        this.state.update((sessions) => sessions.filter((session) => session.id !== id));
        if (this.active()?.id === id) this.active.set(null);
        this.refreshStats();
      }),
    );
  }

  private replace(session: StudySession): void {
    this.state.update((sessions) =>
      sessions.map((candidate) => (candidate.id === session.id ? session : candidate)),
    );
  }

  // Суммарное время занятий меняется после завершения или удаления занятия. Запрос уходит
  // в фоновом режиме: показатели на странице обновятся, когда придёт ответ.
  private refreshStats(): void {
    this.requestStats().subscribe((stats) => this.stats.set(stats));
  }

  // Начало периода передаётся с часовым поясом: «сегодня» считается по местному времени пользователя.
  private requestStats(): Observable<SessionStats> {
    const params = { from: new Date(startOfToday()).toISOString() };
    return this.http.get<SessionStats>(`${this.url}/stats`, { params });
  }
}
