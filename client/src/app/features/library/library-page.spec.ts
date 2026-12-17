import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { Book } from '../../models';
import { LibraryPage } from './library-page';

describe('LibraryPage', () => {
  const book: Book = {
    id: 1,
    title: 'Учебник',
    author: 'Иванов',
    fileName: 'book.txt',
    contentType: 'text/plain',
    size: 10,
    uploadedAt: '2026-12-17T10:00:00.000Z',
  };

  let fixture: ComponentFixture<LibraryPage>;
  let page: HTMLElement;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [LibraryPage],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    fixture = TestBed.createComponent(LibraryPage);
    page = fixture.nativeElement;
    http = TestBed.inject(HttpTestingController);
    // Первый показ страницы отправляет запрос к серверу.
    fixture.detectChanges();
  });

  afterEach(() => http.verify());

  // Заполняет форму загрузки книги.
  function fillForm(): void {
    const title = page.querySelector<HTMLInputElement>('#title')!;
    title.value = 'Учебник';
    title.dispatchEvent(new Event('input'));
    const author = page.querySelector<HTMLInputElement>('#author')!;
    author.value = 'Иванов';
    author.dispatchEvent(new Event('input'));
    const file = page.querySelector<HTMLInputElement>('.file-picker__input')!;
    Object.defineProperty(file, 'files', {
      value: [new File(['abc'], 'book.txt', { type: 'text/plain' })],
    });
    file.dispatchEvent(new Event('change'));
    fixture.detectChanges();
  }

  it('shows the books from the server', () => {
    http
      .expectOne((request) => request.method === 'GET' && request.url === '/api/books')
      .flush({ items: [book], page: 1, pageSize: 100, totalCount: 1 });
    fixture.detectChanges();

    expect(page.textContent).toContain('Учебник');
  });

  it('sends the upload form to the server', () => {
    http
      .expectOne((request) => request.method === 'GET' && request.url === '/api/books')
      .flush({ items: [], page: 1, pageSize: 100, totalCount: 0 });
    fixture.detectChanges();

    fillForm();
    page.querySelector<HTMLFormElement>('form')!.dispatchEvent(new Event('submit'));

    const request = http.expectOne((req) => req.method === 'POST' && req.url === '/api/books');
    const form = request.request.body as FormData;
    expect(form.get('title')).toBe('Учебник');
    expect(form.get('file')).toBeInstanceOf(File);
    request.flush(book);
    fixture.detectChanges();

    expect(page.textContent).toContain('Учебник');
  });

  it('shows the field errors from the server', () => {
    http
      .expectOne((request) => request.method === 'GET' && request.url === '/api/books')
      .flush({ items: [], page: 1, pageSize: 100, totalCount: 0 });
    fixture.detectChanges();

    fillForm();
    page.querySelector<HTMLFormElement>('form')!.dispatchEvent(new Event('submit'));
    http
      .expectOne((request) => request.method === 'POST')
      .flush(
        {
          title: 'Проверка данных не пройдена',
          status: 400,
          errors: { title: ['Введите название книги'] },
        },
        { status: 400, statusText: 'Bad Request' },
      );
    fixture.detectChanges();

    expect(page.querySelector('.field__error')?.textContent).toContain('Введите название книги');
  });

  it('shows a message when the server is unavailable', () => {
    http
      .expectOne((request) => request.method === 'GET' && request.url === '/api/books')
      .error(new ProgressEvent('error'), { status: 0, statusText: 'error' });
    fixture.detectChanges();

    expect(page.querySelector('.notice')?.textContent).toContain('Сервер недоступен');
  });
});
