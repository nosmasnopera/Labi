import { Injectable, inject, signal } from '@angular/core';
import { Observable, of } from 'rxjs';
import { delay } from 'rxjs/operators';
import { Book, BookUpload } from '../models';
import { saveFile } from '../shared/download';
import { StudySessionService } from './study-session.service';

// Какие файлы книг можно загружать.
export const BOOK_EXTENSIONS = ['.pdf', '.epub', '.fb2', '.djvu', '.txt'];

// Какие форматы открываются для чтения прямо в приложении.
export const READABLE_EXTENSIONS = ['.pdf', '.txt'];

// Максимальный размер файла — 20 МБ.
export const MAX_BOOK_SIZE = 20 * 1024 * 1024;

// Ошибки формы: имя поля → текст ошибки.
export type FieldErrors = Record<string, string>;

@Injectable({ providedIn: 'root' })
export class BookService {
  private readonly sessionService = inject(StudySessionService);

  // Содержимое файлов книг: id книги → файл. Хранится только в памяти открытой вкладки.
  private readonly files = new Map<number, Blob>();
  private readonly state = signal<Book[]>([]);
  private nextId = 1;

  // Все книги — только для чтения.
  readonly books = this.state.asReadonly();

  constructor() {
    this.addDemoBook(
      'Мастер и Маргарита',
      'М. А. Булгаков',
      'master-i-margarita.txt',
      'text/plain',
    );
    this.addDemoBook(
      'Конституционное право',
      'Е. И. Козлова',
      'konstitutsionnoe-pravo.pdf',
      'application/pdf',
    );
    this.addDemoBook(
      'Основы экономики',
      'П. Самуэльсон',
      'osnovy-ekonomiki.epub',
      'application/epub+zip',
    );
  }

  // Загрузить книгу: сохранить файл и сведения о нём.
  upload({ title, author, file }: BookUpload): Observable<Book> {
    const book: Book = {
      id: this.nextId++,
      title,
      author,
      fileName: file.name,
      contentType: file.type || 'application/octet-stream',
      size: file.size,
      uploadedAt: new Date().toISOString(),
    };
    this.files.set(book.id, file);
    this.state.update((books) => [book, ...books]);
    return respond(book);
  }

  // Содержимое файла книги — чтобы открыть книгу в приложении.
  getFile(book: Book): Observable<Blob> {
    const file = this.files.get(book.id) ?? new Blob([], { type: book.contentType });
    return respond(file);
  }

  // Скачать файл книги.
  download(book: Book): void {
    const file = this.files.get(book.id);
    if (file) saveFile(file, book.fileName);
  }

  // Удалить книгу.
  remove(id: number): Observable<void> {
    this.files.delete(id);
    this.state.update((books) => books.filter((book) => book.id !== id));
    this.sessionService.forgetBook(id);
    return respond(undefined);
  }

  private addDemoBook(title: string, author: string, fileName: string, contentType: string): void {
    const book: Book = {
      id: this.nextId++,
      title,
      author,
      fileName,
      contentType,
      size: 1024,
      uploadedAt: new Date().toISOString(),
    };
    this.files.set(book.id, new Blob([`Содержимое книги «${title}»`], { type: contentType }));
    this.state.update((books) => [...books, book]);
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

// Имитирует задержку сети — как у настоящего запроса к серверу.
function respond<T>(value: T): Observable<T> {
  return of(value).pipe(delay(300));
}

// Открывается ли книга для чтения прямо в приложении.
export function isReadable(book: Book): boolean {
  const name = book.fileName.toLowerCase();
  return READABLE_EXTENSIONS.some((extension) => name.endsWith(extension));
}
