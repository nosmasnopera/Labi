import { TestBed } from '@angular/core/testing';
import { StudySession } from '../models';
import { StudySessionService } from './study-session.service';

describe('StudySessionService', () => {
  const storageKey = 'study-tracker.sessions';

  beforeEach(() => localStorage.clear());

  // Создаёт новый сервис. Если не очистить localStorage, он возьмёт данные из него.
  function createService(): StudySessionService {
    return TestBed.inject(StudySessionService);
  }

  it('starts a session and saves it', () => {
    const service = createService();

    service.start('Математика');

    expect(service.activeSession()?.note).toBe('Математика');
    expect(service.activeSession()?.endedAt).toBeNull();
    expect(JSON.parse(localStorage.getItem(storageKey) ?? '[]')).toHaveLength(1);
  });

  it('moves a finished session to the history', () => {
    const service = createService();
    service.start('Математика');
    const id = service.activeSession()!.id;

    service.finish(id);

    expect(service.activeSession()).toBeNull();
    expect(service.sessions()[0].endedAt).not.toBeNull();
  });

  it('starts the elapsed time from zero', () => {
    const service = createService();

    service.start(null, 7);

    expect(service.elapsedSeconds()).toBe(0);
    expect(service.activeSession()?.bookId).toBe(7);
  });

  it('does not count an unfinished session in the total time', () => {
    const service = createService();

    service.start(null);

    expect(service.totalSeconds(0)).toBe(0);
  });

  it('restores an unfinished session after a page reload', () => {
    const session: StudySession = {
      id: 1,
      note: null,
      bookId: null,
      startedAt: new Date().toISOString(),
      endedAt: null,
    };
    localStorage.setItem(storageKey, JSON.stringify([session]));

    const service = createService();

    expect(service.activeSession()?.id).toBe(1);
  });

  it('removes a session', () => {
    const service = createService();
    service.start(null);
    const id = service.activeSession()!.id;

    service.remove(id);

    expect(service.sessions()).toHaveLength(0);
  });

  it('forgets a deleted book', () => {
    const service = createService();
    service.start(null, 7);

    service.forgetBook(7);

    expect(service.sessions()[0].bookId).toBeNull();
  });
});
