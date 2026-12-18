import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { Book } from '../../models';
import { toDateKey } from '../../shared/calendar';
import { PlanPage } from './plan-page';

describe('PlanPage', () => {
  const today = toDateKey(new Date());
  const entry = { id: 1, date: today, text: 'Глава 3' };

  let fixture: ComponentFixture<PlanPage>;
  let page: HTMLElement;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [PlanPage],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    });
    fixture = TestBed.createComponent(PlanPage);
    page = fixture.nativeElement;
    http = TestBed.inject(HttpTestingController);
    // Первый показ страницы отправляет запрос к серверу.
    fixture.detectChanges();
  });

  afterEach(() => http.verify());

  it('shows the entries of the selected day', () => {
    http
      .expectOne((request) => request.method === 'GET' && request.url === '/api/plan')
      .flush({ items: [entry], page: 1, pageSize: 100, totalCount: 1 });
    fixture.detectChanges();

    expect(page.textContent).toContain('Глава 3');
  });

  it('sends a new entry to the server', () => {
    http
      .expectOne((request) => request.url === '/api/plan')
      .flush({ items: [], page: 1, pageSize: 100, totalCount: 0 });
    fixture.detectChanges();

    const input = page.querySelector<HTMLInputElement>('.plan-form input')!;
    input.value = 'Повторить формулы';
    input.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    page.querySelector<HTMLButtonElement>('.plan-form button')!.click();

    const request = http.expectOne((req) => req.method === 'POST' && req.url === '/api/plan');
    expect(request.request.body).toEqual({ date: today, text: 'Повторить формулы' });
    request.flush({ id: 2, date: today, text: 'Повторить формулы' });
    fixture.detectChanges();

    expect(page.textContent).toContain('Повторить формулы');
  });
});
