import { HttpErrorResponse } from '@angular/common/http';
import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { Book, BookUpload } from '../../models';
import {
  BOOK_EXTENSIONS,
  BookService,
  isReadable,
  validateBook,
} from '../../services/book.service';
import { FieldErrors, fieldErrorsOf } from '../../shared/api';
import { formatDateTime, formatFileSize } from '../../shared/time';

@Component({
  selector: 'app-library-page',
  imports: [FormsModule],
  templateUrl: './library-page.html',
  styleUrl: './library-page.scss',
})
export class LibraryPage implements OnInit {
  private readonly bookService = inject(BookService);
  private readonly router = inject(Router);

  protected readonly books = this.bookService.books;
  // Поддерживаемые типы файлов для окна выбора файла.
  protected readonly acceptedTypes = BOOK_EXTENSIONS.join(',');
  // Те же типы для текста подсказки.
  protected readonly supportedTypes = BOOK_EXTENSIONS.join(', ');

  // Поля формы загрузки.
  protected readonly title = signal('');
  protected readonly author = signal('');
  protected readonly file = signal<File | null>(null);
  protected readonly fileName = computed(() => this.file()?.name ?? 'Файл не выбран');
  // Ошибки формы: имя поля → текст ошибки. Для общей ошибки используется ключ form.
  protected readonly errors = signal<FieldErrors>({});
  // Уходит ли запрос к серверу прямо сейчас. Пока он идёт, кнопки заблокированы.
  protected readonly pending = signal(false);

  ngOnInit(): void {
    this.bookService.load().subscribe({ error: (error) => this.fail(error) });
  }

  protected onFileSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    this.file.set(input.files?.[0] ?? null);
    // Поле очищается, чтобы тот же файл можно было выбрать заново.
    input.value = '';
  }

  protected upload(): void {
    const input = { title: this.title(), author: this.author(), file: this.file() };
    const errors = validateBook(input);
    this.errors.set(errors);
    if (Object.keys(errors).length > 0) return;

    this.pending.set(true);
    const book: BookUpload = {
      title: input.title.trim(),
      author: input.author.trim(),
      file: input.file!,
    };
    this.bookService.upload(book).subscribe({
      next: () => {
        this.pending.set(false);
        this.title.set('');
        this.author.set('');
        this.file.set(null);
      },
      error: (error) => this.fail(error),
    });
  }

  // Открыть книгу в читалке — там идёт таймер.
  protected read(book: Book): void {
    this.router.navigate(['/library', book.id, 'read']);
  }

  protected download(book: Book): void {
    this.bookService.download(book).subscribe({ error: (error) => this.fail(error) });
  }

  protected remove(book: Book): void {
    if (confirm(`Удалить книгу «${book.title}»?`)) {
      this.pending.set(true);
      this.bookService.remove(book.id).subscribe({
        next: () => this.pending.set(false),
        error: (error) => this.fail(error),
      });
    }
  }

  // Показывает ошибки с сервера: ошибки полей — у своего поля, остальные — под формой.
  private fail(error: HttpErrorResponse): void {
    this.pending.set(false);
    this.errors.set(fieldErrorsOf(error));
  }

  protected readonly isReadable = isReadable;
  protected readonly formatDateTime = formatDateTime;
  protected readonly formatFileSize = formatFileSize;
}
