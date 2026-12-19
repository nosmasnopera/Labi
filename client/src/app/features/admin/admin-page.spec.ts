import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { AdminPage } from './admin-page';

describe('AdminPage', () => {
  let fixture: ComponentFixture<AdminPage>;
  let page: HTMLElement;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      imports: [AdminPage],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    fixture = TestBed.createComponent(AdminPage);
    page = fixture.nativeElement;
    http = TestBed.inject(HttpTestingController);
    // Первый показ страницы отправляет запрос к серверу.
    fixture.detectChanges();
  });

  afterEach(() => http.verify());

  it('shows all users with their study time', () => {
    http.expectOne({ method: 'GET', url: '/api/admin/users' }).flush([
      {
        id: 1,
        login: 'demo',
        role: 'user',
        registeredAt: '2026-12-07T10:00:00.000Z',
        totalSeconds: 17400,
        finishedCount: 6,
      },
      {
        id: 2,
        login: 'admin',
        role: 'admin',
        registeredAt: '2026-12-07T10:00:00.000Z',
        totalSeconds: 0,
        finishedCount: 0,
      },
    ]);
    fixture.detectChanges();

    const items = Array.from(page.querySelectorAll('.list__item')).map((node) => node.textContent);
    expect(items).toHaveLength(2);
    expect(items[0]).toContain('demo');
    expect(items[0]).toContain('4 ч 50 мин');
    expect(items[0]).toContain('занятий: 6');
    // Администратор отмечается в списке.
    expect(items[1]).toContain('администратор');
    expect(items[0]).not.toContain('администратор');
  });

  it('shows a message when the server rejects the request', () => {
    http
      .expectOne({ method: 'GET', url: '/api/admin/users' })
      .flush(null, { status: 403, statusText: 'Forbidden' });
    fixture.detectChanges();

    expect(page.querySelector('.notice')?.textContent).toContain('код 403');
  });
});
