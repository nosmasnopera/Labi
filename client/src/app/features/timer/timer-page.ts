import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Observable } from 'rxjs';
import { StudySession } from '../../models';
import { StudySessionService } from '../../services/study-session.service';
import { messageOf } from '../../shared/api';
import { formatClock, formatDateTime, formatDuration } from '../../shared/time';

@Component({
  selector: 'app-timer-page',
  imports: [FormsModule],
  templateUrl: './timer-page.html',
  styleUrl: './timer-page.scss',
})
export class TimerPage implements OnInit {
  private readonly sessionService = inject(StudySessionService);

  // Текст поля «Что будете изучать?».
  protected readonly note = signal('');
  // Уходит ли запрос к серверу прямо сейчас. Пока он идёт, кнопки заблокированы.
  protected readonly pending = signal(false);
  // Сообщение об ошибке последнего запроса.
  protected readonly error = signal<string | null>(null);

  protected readonly loaded = this.sessionService.loaded;
  protected readonly activeSession = this.sessionService.activeSession;
  protected readonly sessions = this.sessionService.sessions;
  protected readonly hasMore = this.sessionService.hasMore;
  protected readonly elapsedSeconds = this.sessionService.elapsedSeconds;

  // Сколько времени пользователь занимался сегодня и за всё время.
  protected readonly todaySeconds = computed(() => this.sessionService.stats().periodSeconds);
  protected readonly totalSeconds = computed(() => this.sessionService.stats().totalSeconds);

  ngOnInit(): void {
    this.run(() => this.sessionService.load());
  }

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

  protected loadMore(): void {
    this.run(() => this.sessionService.loadMore());
  }

  // Название занятия: заметка, название книги или просто «Учёба».
  protected nameOf(session: StudySession): string {
    return session.note ?? session.bookTitle ?? 'Учёба';
  }

  // Выполняет запрос к серверу и на время запроса блокирует кнопки.
  private run(request: () => Observable<unknown>, onSuccess: () => void = () => {}): void {
    this.pending.set(true);
    this.error.set(null);
    request().subscribe({
      next: () => {
        this.pending.set(false);
        onSuccess();
      },
      error: (error: HttpErrorResponse) => {
        this.pending.set(false);
        this.error.set(messageOf(error));
      },
    });
  }

  protected readonly formatClock = formatClock;
  protected readonly formatDateTime = formatDateTime;
  protected readonly formatDuration = formatDuration;
}
