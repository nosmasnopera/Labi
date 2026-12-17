import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Book } from '../models';
import { BookService, MAX_BOOK_SIZE, validateBook } from './book.service';

describe('BookService', () => {
  const book: Book = {
    id: 1,
    title: 'Учебник',
    author: 'Иванов',
    fileName: 'book.pdf',
    contentType: 'application/pdf',
    size: 10,
    uploadedAt: new Date().toISOString(),
  };

  let service: BookService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(BookService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  function pdfFile(name = 'book.pdf', size = 10): File {
    return new File([new Uint8Array(size)], name, { type: 'application/pdf' });
  }

  it('sends the file and the book details to the server', () => {
    service.upload({ title: 'Учебник', author: 'Иванов', file: pdfFile() }).subscribe();

    const request = http.expectOne({ method: 'POST', url: '/api/books' });
    const form = request.request.body as FormData;
    expect(form.get('title')).toBe('Учебник');
    expect(form.get('file')).toBeInstanceOf(File);
    request.flush(book);

    expect(service.books()[0].title).toBe('Учебник');
    expect(service.books()[0].size).toBe(10);
  });

  it('loads the list of books', () => {
    service.load().subscribe();

    http
      .expectOne((request) => request.method === 'GET' && request.url === '/api/books')
      .flush({ items: [book], page: 1, pageSize: 100, totalCount: 1 });

    expect(service.books()).toHaveLength(1);
  });

  it('removes a book', () => {
    service.remove(1).subscribe();

    http.expectOne({ method: 'DELETE', url: '/api/books/1' }).flush(null);
    // Вместе со списком книг заново загружается история занятий.
    http
      .expectOne((request) => request.method === 'GET' && request.url === '/api/sessions')
      .flush({ items: [], page: 1, pageSize: 10, totalCount: 0 });
    http.expectOne('/api/sessions/active').flush(null);
    http
      .expectOne((request) => request.url === '/api/sessions/stats')
      .flush({ periodSeconds: 0, totalSeconds: 0, finishedCount: 0 });

    expect(service.books()).toHaveLength(0);
  });
});

describe('validateBook', () => {
  it('returns no errors for correct input', () => {
    const errors = validateBook({
      title: 'Учебник',
      author: 'Иванов',
      file: new File(['abc'], 'book.pdf'),
    });

    expect(errors).toEqual({});
  });

  it('requires a title, an author and a file', () => {
    const errors = validateBook({ title: ' ', author: '', file: null });

    expect(Object.keys(errors).sort()).toEqual(['author', 'file', 'title']);
  });

  it('rejects an unsupported file type', () => {
    const errors = validateBook({
      title: 'Учебник',
      author: 'Иванов',
      file: new File(['abc'], 'book.exe'),
    });

    expect(errors['file']).toContain('Поддерживаются файлы');
  });

  it('rejects a file that is too large', () => {
    const file = { name: 'book.pdf', size: MAX_BOOK_SIZE + 1 } as File;
    const errors = validateBook({ title: 'Учебник', author: 'Иванов', file });

    expect(errors['file']).toBe('Файл больше 20 МБ');
  });
});
