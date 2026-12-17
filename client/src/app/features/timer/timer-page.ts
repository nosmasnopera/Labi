import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Observable } from 'rxjs';
import { StudySession } from '../../models';
import { BookService } from '../../services/book.service';
import { StudySessionService } from '../../services/study-session.service';
import {
  durationSeconds,
  formatClock,
  formatDateTime,
  formatDuration,
  startOfToday,
} from '../../shared/time';

@Component({
  selector: 'app-timer-page',
  imports: [FormsModule],
  templateUrl: './timer-page.html',
  styleUrl: './timer-page.scss',
})
export class TimerPage {
  private readonly sessionService = inject(StudySessionService);
  private readonly bookService = inject(BookService);

  // Текст поля «Что будете изучать?».
  protected readonly note = signal('');
  // Уходит ли запрос к хранилищу прямо сейчас. Пока он идёт, кнопки заблокированы.
  protected readonly pending = signal(false);

  protected readonly activeSession = this.sessionService.activeSession;
  protected readonly sessions = this.sessionService.sessions;
  protected readonly elapsedSeconds = this.sessionService.elapsedSeconds;

  // Сколько времени пользователь занимался сегодня и за всё время.
  protected readonly todaySeconds = computed(() =>
    this.sessionService.totalSeconds(startOfToday()),
  );
  protected readonly totalSeconds = computed(() => this.sessionService.totalSeconds(0));

  protected start(): void {
    const note = this.note().trim();
    this.run(
      () => this.sessionService.start(note || null),
      () => this.note.set(''),
    );
  }

  protected finish(): void {
    const active = this.activeSession();
    if (active) this.run(() => this.sessionService.finish(active.id));
  }

  protected remove(session: StudySession): void {
    if (confirm('Удалить запись об этом занятии?')) {
      this.run(() => this.sessionService.remove(session.id));
    }
  }

  // Название занятия: заметка, название книги или просто «Учёба».
  protected nameOf(session: StudySession): string {
    const book = this.bookService.books().find((candidate) => candidate.id === session.bookId);
    return session.note ?? book?.title ?? 'Учёба';
  }

  // Выполняет запрос к хранилищу и на время запроса блокирует кнопки.
  private run(request: () => Observable<unknown>, onSuccess: () => void = () => {}): void {
    this.pending.set(true);
    request().subscribe({
      next: () => {
        this.pending.set(false);
        onSuccess();
      },
      error: () => this.pending.set(false),
    });
  }

  protected readonly durationSeconds = durationSeconds;
  protected readonly formatClock = formatClock;
  protected readonly formatDateTime = formatDateTime;
  protected readonly formatDuration = formatDuration;
}
