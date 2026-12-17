import { Component, OnDestroy, OnInit, inject, signal } from '@angular/core';
import { DomSanitizer, SafeResourceUrl } from '@angular/platform-browser';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { Book } from '../../models';
import { BookService, isReadable } from '../../services/book.service';
import { StudySessionService } from '../../services/study-session.service';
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
  // Адрес файла в исходном виде — чтобы освободить его при закрытии страницы.
  private fileUrl: string | null = null;

  protected readonly activeSession = this.sessionService.activeSession;
  protected readonly elapsedSeconds = this.sessionService.elapsedSeconds;

  ngOnInit(): void {
    const id = Number(this.route.snapshot.paramMap.get('id'));
    const book = this.bookService.books().find((candidate) => candidate.id === id);
    if (!book) {
      this.router.navigate(['/library']);
      return;
    }
    this.book.set(book);

    // Учёба по книге: если занятие ещё не начато, начинается новое занятие с этой книгой.
    if (!this.activeSession()) this.start();

    this.bookService.getFile(book).subscribe((file) => this.show(book, file));
  }

  ngOnDestroy(): void {
    if (this.fileUrl) URL.revokeObjectURL(this.fileUrl);
  }

  protected start(): void {
    this.sessionService.start(null, this.book()!.id).subscribe();
  }

  protected finish(): void {
    const active = this.activeSession();
    if (active) this.sessionService.finish(active.id).subscribe();
  }

  protected download(): void {
    this.bookService.download(this.book()!);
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
