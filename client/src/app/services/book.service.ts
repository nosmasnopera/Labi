import { HttpClient } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { Observable } from 'rxjs';
import { map, switchMap, tap } from 'rxjs/operators';
import { Book, BookUpload, PagedResult } from '../models';
import { FieldErrors, MAX_PAGE_SIZE } from '../shared/api';
import { saveFile } from '../shared/download';
import { StudySessionService } from './study-session.service';

// Какие файлы книг можно загружать.
export const BOOK_EXTENSIONS = ['.pdf', '.epub', '.fb2', '.djvu', '.txt'];

// Какие форматы открываются для чтения прямо в приложении.
export const READABLE_EXTENSIONS = ['.pdf', '.txt'];

// Максимальный размер файла — 20 МБ.
export const MAX_BOOK_SIZE = 20 * 1024 * 1024;

@Injectable({ providedIn: 'root' })
export class BookService {
  private readonly http = inject(HttpClient);
  private readonly sessionService = inject(StudySessionService);
  private readonly url = '/api/books';

  private readonly state = signal<Book[]>([]);

  // Все книги — только для чтения.
  readonly books = this.state.asReadonly();

  // Загружает список книг с сервера.
  load(): Observable<void> {
    return this.http.get<PagedResult<Book>>(this.url, { params: { pageSize: MAX_PAGE_SIZE } }).pipe(
      tap((page) => this.state.set(page.items)),
      map(() => undefined),
    );
  }

  // Сведения о книге по идентификатору.
  get(id: number): Observable<Book> {
    return this.http.get<Book>(`${this.url}/${id}`);
  }

  // Загрузить книгу: передаёт файл и сведения о нём на сервер.
  upload({ title, author, file }: BookUpload): Observable<Book> {
    const form = new FormData();
    form.set('title', title);
    form.set('author', author);
    form.set('file', file);
    return this.http
      .post<Book>(this.url, form)
      .pipe(tap((book) => this.state.update((books) => [book, ...books])));
  }

  // Содержимое файла книги — чтобы открыть книгу в приложении.
  getFile(book: Book): Observable<Blob> {
    return this.http.get(`${this.url}/${book.id}/file`, { responseType: 'blob' });
  }

  // Скачать файл книги.
  download(book: Book): Observable<void> {
    return this.getFile(book).pipe(
      tap((file) => saveFile(file, book.fileName)),
      map(() => undefined),
    );
  }

  // Удалить книгу.
  remove(id: number): Observable<void> {
    return this.http.delete<void>(`${this.url}/${id}`).pipe(
      tap(() => this.state.update((books) => books.filter((book) => book.id !== id))),
      // Занятия по удалённой книге остаются в истории, но уже без её названия.
      switchMap(() => this.sessionService.load()),
    );
  }
}

// Проверяет данные формы перед загрузкой. Возвращает ошибки по полям: пустой объект, если всё верно.
export function validateBook({
  title,
  author,
  file,
}: {
  title: string;
  author: string;
  file: File | null;
}): FieldErrors {
  const errors: FieldErrors = {};
  const titleValue = title.trim();
  const authorValue = author.trim();

  if (!titleValue) errors['title'] = 'Введите название книги';
  else if (titleValue.length > 200) errors['title'] = 'Название — не длиннее 200 символов';

  if (!authorValue) errors['author'] = 'Введите автора';
  else if (authorValue.length > 200) errors['author'] = 'Автор — не длиннее 200 символов';

  if (!file) errors['file'] = 'Выберите файл книги';
  else if (!BOOK_EXTENSIONS.some((extension) => file.name.toLowerCase().endsWith(extension)))
    errors['file'] = `Поддерживаются файлы: ${BOOK_EXTENSIONS.join(', ')}`;
  else if (file.size > MAX_BOOK_SIZE) errors['file'] = 'Файл больше 20 МБ';

  return errors;
}

// Открывается ли книга для чтения прямо в приложении.
export function isReadable(book: Book): boolean {
  const name = book.fileName.toLowerCase();
  return READABLE_EXTENSIONS.some((extension) => name.endsWith(extension));
}
