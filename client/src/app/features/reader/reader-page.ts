import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnDestroy, OnInit, inject, signal } from '@angular/core';
import { DomSanitizer, SafeResourceUrl } from '@angular/platform-browser';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { Book } from '../../models';
import { BookService, isReadable } from '../../services/book.service';
import { StudySessionService } from '../../services/study-session.service';
import { messageOf } from '../../shared/api';
import { formatClock } from '../../shared/time';

@Component({
  selector: 'app-reader-page',
  imports: [RouterLink],
  templateUrl: './reader-page.html',
  styleUrl: './reader-page.scss',
})
export class ReaderPage implements OnInit, OnDestroy {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly sanitizer = inject(DomSanitizer);
  private readonly bookService = inject(BookService);
  private readonly sessionService = inject(StudySessionService);

  // Открытая книга.
  protected readonly book = signal<Book | null>(null);
  // Адрес файла для показа PDF.
  protected readonly pdfUrl = signal<SafeResourceUrl | null>(null);
  // Текст файла для чтения TXT.
  protected readonly text = signal<string | null>(null);
  // Загружается ли файл книги.
  protected readonly loading = signal(true);
  // Сообщение об ошибке последнего запроса.
  protected readonly error = signal<string | null>(null);
  // Адрес файла в исходном виде — чтобы освободить его при закрытии страницы.
  private fileUrl: string | null = null;

  protected readonly activeSession = this.sessionService.activeSession;
  protected readonly elapsedSeconds = this.sessionService.elapsedSeconds;

  ngOnInit(): void {
    const id = Number(this.route.snapshot.paramMap.get('id'));

    // Учёба по книге: если занятие ещё не начато, начинается новое занятие с этой книгой.
    // Список занятий нужно загрузить заранее — иначе неизвестно, идёт ли занятие.
    this.sessionService.load().subscribe(() => {
      if (!this.activeSession()) this.start();
    });

    // Если книги нет на сервере, возвращаемся в библиотеку.
    this.bookService.get(id).subscribe({
      next: (book) => {
        this.book.set(book);
        this.bookService
          .getFile(book)
          .subscribe({ next: (file) => this.show(book, file), error: (error) => this.fail(error) });
      },
      error: () => this.router.navigate(['/library']),
    });
  }

  ngOnDestroy(): void {
    if (this.fileUrl) URL.revokeObjectURL(this.fileUrl);
  }

  protected start(): void {
    this.sessionService
      .start(null, this.book()!.id)
      .subscribe({ error: (error) => this.fail(error) });
  }

  protected finish(): void {
    const active = this.activeSession();
    if (active)
      this.sessionService.finish(active.id).subscribe({ error: (error) => this.fail(error) });
  }

  protected download(): void {
    this.bookService.download(this.book()!).subscribe({ error: (error) => this.fail(error) });
  }

  // Показывает сообщение об ошибке вместо содержимого книги.
  private fail(error: HttpErrorResponse): void {
    this.loading.set(false);
    this.error.set(messageOf(error));
  }

  // Выбирает, как показать книгу: PDF — во встроенном просмотрщике, TXT — текстом.
  private show(book: Book, file: Blob): void {
    const extension = book.fileName.toLowerCase();
    if (extension.endsWith('.pdf')) {
      this.fileUrl = URL.createObjectURL(new Blob([file], { type: 'application/pdf' }));
      this.pdfUrl.set(this.sanitizer.bypassSecurityTrustResourceUrl(this.fileUrl));
    } else if (extension.endsWith('.txt')) {
      file.text().then((value) => this.text.set(value));
    }
    this.loading.set(false);
  }

  protected readonly formatClock = formatClock;
}
