import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { SessionStats, StudySession } from '../models';
import { StudySessionService } from './study-session.service';

describe('StudySessionService', () => {
  const started: StudySession = {
    id: 1,
    note: 'Математика',
    bookId: null,
    bookTitle: null,
    startedAt: new Date().toISOString(),
    endedAt: null,
    durationSeconds: 0,
  };
  const finished: StudySession = { ...started, endedAt: started.startedAt, durationSeconds: 1800 };
  const stats: SessionStats = { periodSeconds: 1800, totalSeconds: 1800, finishedCount: 1 };

  let service: StudySessionService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(StudySessionService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('starts a session with a request to the server', () => {
    service.start('Математика').subscribe();

    const request = http.expectOne({ method: 'POST', url: '/api/sessions' });
    expect(request.request.body).toEqual({ note: 'Математика', bookId: null });
    request.flush(started);

    expect(service.activeSession()?.note).toBe('Математика');
    expect(service.sessions()[0].id).toBe(1);
  });

  it('starts the elapsed time from zero', () => {
    service.start(null, 7).subscribe();
    http
      .expectOne({ method: 'POST', url: '/api/sessions' })
      .flush({ ...started, note: null, bookId: 7, bookTitle: 'Учебник' });

    expect(service.elapsedSeconds()).toBe(0);
    expect(service.activeSession()?.bookId).toBe(7);
  });

  it('finishes a session and refreshes the total time', () => {
    service.start('Математика').subscribe();
    http.expectOne({ method: 'POST', url: '/api/sessions' }).flush(started);
    service.finish(1).subscribe();

    http.expectOne({ method: 'PUT', url: '/api/sessions/1' }).flush(finished);
    http.expectOne((request) => request.url === '/api/sessions/stats').flush(stats);

    expect(service.activeSession()).toBeNull();
    expect(service.sessions()[0].endedAt).not.toBeNull();
    expect(service.stats().totalSeconds).toBe(1800);
  });

  it('removes a session', () => {
    service.remove(1).subscribe();

    http.expectOne({ method: 'DELETE', url: '/api/sessions/1' }).flush(null);
    http
      .expectOne((request) => request.url === '/api/sessions/stats')
      .flush({ ...stats, totalSeconds: 0 });

    expect(service.stats().totalSeconds).toBe(0);
  });

  it('loads the history, the active session and the total time', () => {
    service.load().subscribe();

    http
      .expectOne((request) => request.method === 'GET' && request.url === '/api/sessions')
      .flush({ items: [finished], page: 1, pageSize: 10, totalCount: 11 });
    http.expectOne('/api/sessions/active').flush(started);
    http.expectOne((request) => request.url === '/api/sessions/stats').flush(stats);

    expect(service.loaded()).toBe(true);
    expect(service.hasMore()).toBe(true);
    expect(service.activeSession()?.id).toBe(1);
    expect(service.stats().periodSeconds).toBe(1800);
  });

  it('loads the next page of the history', () => {
    const firstPage = Array.from({ length: 10 }, (_, index) => ({ ...finished, id: index + 1 }));
    const lastPage = [{ ...finished, id: 11 }];

    service.load().subscribe();
    http
      .expectOne((request) => request.method === 'GET' && request.url === '/api/sessions')
      .flush({ items: firstPage, page: 1, pageSize: 10, totalCount: 11 });
    http.expectOne('/api/sessions/active').flush(null);
    http.expectOne((request) => request.url === '/api/sessions/stats').flush(stats);

    service.loadMore().subscribe();
    const request = http.expectOne(
      (req) => req.url === '/api/sessions' && req.params.get('page') === '2',
    );
    request.flush({ items: lastPage, page: 2, pageSize: 10, totalCount: 11 });

    expect(service.sessions()).toHaveLength(11);
    expect(service.hasMore()).toBe(false);
  });
});
