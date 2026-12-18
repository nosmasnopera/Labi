import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { ActivatedRoute, convertToParamMap } from '@angular/router';
import { Book } from '../../models';
import { ReaderPage } from './reader-page';

describe('ReaderPage', () => {
  const book: Book = {
    id: 1,
    title: 'Конспект',
    author: 'Мои заметки',
    fileName: 'konspekt.txt',
    contentType: 'text/plain',
    size: 10,
    uploadedAt: '2026-12-17T10:00:00.000Z',
  };

  let fixture: ComponentFixture<ReaderPage>;
  let page: HTMLElement;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [ReaderPage],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([]),
        // Страница открыта по адресу /library/1/read.
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { paramMap: convertToParamMap({ id: '1' }) } },
        },
      ],
    });
    fixture = TestBed.createComponent(ReaderPage);
    page = fixture.nativeElement;
    http = TestBed.inject(HttpTestingController);
    // Первый показ страницы отправляет запросы к серверу.
    fixture.detectChanges();
  });

  afterEach(() => http.verify());

  it('opens a text book and starts a session on it', async () => {
    // Читалке нужны сведения о книге, файл книги и список занятий.
    http.expectOne((request) => request.url === '/api/books/1').flush(book);
    http
      .expectOne((request) => request.url === '/api/books/1/file')
      .flush(new Blob(['Текст книги']));
    http
      .expectOne((request) => request.method === 'GET' && request.url === '/api/sessions')
      .flush({ items: [], page: 1, pageSize: 10, totalCount: 0 });
    http.expectOne('/api/sessions/active').flush(null);
    http
      .expectOne((request) => request.url === '/api/sessions/stats')
      .flush({ periodSeconds: 0, totalSeconds: 0, finishedCount: 0 });

    // Занятия не было — по книге начинается новое.
    const request = http.expectOne((req) => req.method === 'POST' && req.url === '/api/sessions');
    expect(request.request.body).toEqual({ note: null, bookId: 1 });
    request.flush({
      id: 1,
      note: null,
      bookId: 1,
      bookTitle: 'Конспект',
      startedAt: '2026-12-17T10:00:00.000Z',
      endedAt: null,
      durationSeconds: 0,
    });
    fixture.detectChanges();

    // Текст файла читается асинхронно — даём этому шагу выполниться.
    await new Promise((resolve) => setTimeout(resolve));
    fixture.detectChanges();

    expect(page.querySelector('.reader__text')?.textContent).toContain('Текст книги');
    // Занятие идёт — на панели есть кнопка «Закончить».
    expect(page.querySelector('.reader__bar .button--stop')?.textContent).toContain('Закончить');
  });
});
