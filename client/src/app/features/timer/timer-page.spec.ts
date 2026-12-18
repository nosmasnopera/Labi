import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { SessionStats, StudySession } from '../../models';
import { TimerPage } from './timer-page';

describe('TimerPage', () => {
  const finished: StudySession = {
    id: 1,
    note: 'Математика',
    bookId: null,
    bookTitle: null,
    startedAt: '2026-12-17T10:00:00.000Z',
    endedAt: '2026-12-17T10:45:00.000Z',
    durationSeconds: 2700,
  };
  const stats: SessionStats = { periodSeconds: 2700, totalSeconds: 2700, finishedCount: 1 };

  let fixture: ComponentFixture<TimerPage>;
  let page: HTMLElement;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [TimerPage],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    fixture = TestBed.createComponent(TimerPage);
    page = fixture.nativeElement;
    http = TestBed.inject(HttpTestingController);
    // Первый показ страницы отправляет запросы к серверу.
    fixture.detectChanges();
  });

  afterEach(() => http.verify());

  // Отвечает на загрузку данных: история, текущее занятие и суммарное время.
  function flushData(): void {
    http
      .expectOne((request) => request.method === 'GET' && request.url === '/api/sessions')
      .flush({ items: [finished], page: 1, pageSize: 10, totalCount: 1 });
    http.expectOne('/api/sessions/active').flush(null);
    http.expectOne((request) => request.url === '/api/sessions/stats').flush(stats);
    fixture.detectChanges();
  }

  it('shows the history and the total time from the server', () => {
    flushData();

    expect(page.textContent).toContain('Математика');
    expect(page.textContent).toContain('45 мин');
  });

  it('starts a session after a click on the button', () => {
    flushData();

    const input = page.querySelector<HTMLInputElement>('.timer__form input')!;
    input.value = 'Физика';
    input.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    page.querySelector<HTMLButtonElement>('.button--start')!.click();

    const request = http.expectOne((req) => req.method === 'POST' && req.url === '/api/sessions');
    expect(request.request.body).toEqual({ note: 'Физика', bookId: null });
    request.flush({ ...finished, id: 2, note: 'Физика', endedAt: null, durationSeconds: 0 });
    fixture.detectChanges();

    expect(page.textContent).toContain('Занятие идёт');
  });

  it('shows the error message from the server', () => {
    flushData();

    page.querySelector<HTMLButtonElement>('.button--start')!.click();
    http
      .expectOne((request) => request.method === 'POST')
      .flush(
        { title: 'Уже есть незавершённое занятие. Сначала завершите его', status: 409 },
        { status: 409, statusText: 'Conflict' },
      );
    fixture.detectChanges();

    expect(page.querySelector('.notice')?.textContent).toContain('Уже есть незавершённое занятие');
  });

  it('shows a message when the server is unavailable', () => {
    const requests = http.match((request) => request.url.startsWith('/api/sessions'));
    expect(requests).toHaveLength(3);

    // После сбоя первого запроса остальные два отменяются.
    requests[0].error(new ProgressEvent('error'), { status: 0, statusText: 'error' });
    fixture.detectChanges();

    expect(page.querySelector('.notice')?.textContent).toContain('Сервер недоступен');
  });
});
