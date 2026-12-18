import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { PlanEntry } from '../models';
import { PlanService } from './plan.service';

describe('PlanService', () => {
  const entry: PlanEntry = { id: 1, date: '2026-12-17', text: 'Глава 3' };

  let service: PlanService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(PlanService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('adds an entry with a request to the server', () => {
    service.add('2026-12-17', 'Глава 3').subscribe();

    const request = http.expectOne({ method: 'POST', url: '/api/plan' });
    expect(request.request.body).toEqual({ date: '2026-12-17', text: 'Глава 3' });
    request.flush(entry);

    expect(service.entries()[0].text).toBe('Глава 3');
  });

  it('loads the entries of the requested month', () => {
    service.load(2026, 11).subscribe();

    const request = http.expectOne((req) => req.method === 'GET' && req.url === '/api/plan');
    expect(request.request.params.get('from')).toBe('2026-12-01');
    expect(request.request.params.get('to')).toBe('2026-12-31');
    request.flush({ items: [entry], page: 1, pageSize: 100, totalCount: 1 });

    expect(service.entries()).toHaveLength(1);
  });

  it('removes an entry', () => {
    service.remove(1).subscribe();

    http.expectOne({ method: 'DELETE', url: '/api/plan/1' }).flush(null);
  });
});
