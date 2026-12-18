import { TestBed } from '@angular/core/testing';
import { PlanService } from './plan.service';

describe('PlanService', () => {
  const storageKey = 'study-tracker.plan';

  beforeEach(() => localStorage.clear());

  it('adds an entry to a day and loads it by month', () => {
    const service = TestBed.inject(PlanService);

    service.add('2026-12-17', 'Глава 3, задачи 1–10');
    service.load(2026, 11);

    expect(service.entries()).toHaveLength(1);
    expect(service.entries()[0].text).toBe('Глава 3, задачи 1–10');
  });

  it('loads only the requested month', () => {
    const service = TestBed.inject(PlanService);
    service.add('2026-12-17', 'Декабрьская запись');
    service.add('2027-01-05', 'Январская запись');

    service.load(2026, 0);
    expect(service.entries()).toHaveLength(0);

    service.load(2027, 0);
    expect(service.entries()[0].text).toBe('Январская запись');
  });

  it('keeps entries of other months in storage', () => {
    const service = TestBed.inject(PlanService);
    service.add('2026-11-20', 'Ноябрьская запись');
    service.load(2026, 11);
    service.add('2026-12-17', 'Декабрьская запись');

    expect(JSON.parse(localStorage.getItem(storageKey) ?? '[]')).toHaveLength(2);
  });

  it('removes an entry', () => {
    const service = TestBed.inject(PlanService);
    service.add('2026-12-17', 'Глава 3');
    const id = service.entries()[0].id;

    service.remove(id);

    expect(service.entries()).toHaveLength(0);
  });
});
