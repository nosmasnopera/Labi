import { formatClock, formatDate, formatDuration, formatFileSize } from './time';

describe('time', () => {
  it('formats seconds as a clock', () => {
    expect(formatClock(0)).toBe('00:00:00');
    expect(formatClock(3725)).toBe('01:02:05');
  });

  it('formats a duration in hours and minutes', () => {
    expect(formatDuration(8100)).toBe('2 ч 15 мин');
    expect(formatDuration(3600)).toBe('1 ч');
    expect(formatDuration(2700)).toBe('45 мин');
    expect(formatDuration(20)).toBe('меньше минуты');
  });

  it('formats a date without the time', () => {
    expect(formatDate('2026-12-17T10:00:00.000Z')).toBe('17 декабря 2026 г.');
  });

  it('formats a file size', () => {
    expect(formatFileSize(512)).toBe('512 Б');
    expect(formatFileSize(2048)).toBe('2 КБ');
    expect(formatFileSize(2.5 * 1024 * 1024)).toBe('2,5 МБ');
  });
});
