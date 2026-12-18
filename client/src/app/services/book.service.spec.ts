import { TestBed } from '@angular/core/testing';
import { BookService, MAX_BOOK_SIZE, validateBook } from './book.service';

describe('BookService', () => {
  function pdfFile(name = 'book.pdf', size = 10): File {
    return new File([new Uint8Array(size)], name, { type: 'application/pdf' });
  }

  it('adds an uploaded book', () => {
    const service = TestBed.inject(BookService);
    const before = service.books().length;

    service.upload({ title: 'Учебник', author: 'Иванов', file: pdfFile() });

    const book = service.books()[0];
    expect(service.books().length).toBe(before + 1);
    expect(book.title).toBe('Учебник');
    expect(book.size).toBe(10);
  });

  it('removes a book', () => {
    const service = TestBed.inject(BookService);
    const id = service.books()[0].id;

    service.remove(id);

    expect(service.books().some((book) => book.id === id)).toBe(false);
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
