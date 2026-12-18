import { formatLongDate, formatMonthTitle, monthGrid, toDateKey } from './calendar';

describe('calendar', () => {
  // 1 декабря 2026 — вторник.
  const december = new Date(2026, 11, 1);

  it('makes a date key in the "YYYY-MM-DD" form', () => {
    expect(toDateKey(new Date(2026, 11, 5))).toBe('2026-12-05');
  });

  it('starts each week on Monday', () => {
    const grid = monthGrid(december);

    expect(grid[0][0].getDay()).toBe(1);
    expect(grid[0][0].getDate()).toBe(30);
    expect(grid[0][1].getDate()).toBe(1);
    expect(grid.flat().filter((day) => day.getMonth() === 11)).toHaveLength(31);
  });

  it('formats a month title and a long date', () => {
    expect(formatMonthTitle(december)).toBe('декабрь 2026 г.');
    expect(formatLongDate(new Date(2026, 11, 17))).toBe('17 декабря, четверг');
  });
});
