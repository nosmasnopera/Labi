// Функции для календаря плана: сетка месяца и работа с датами.

// Первый день месяца.
export function startOfMonth(date: Date): Date {
  return new Date(date.getFullYear(), date.getMonth(), 1);
}

// Ключ дня — «2026-12-17». По нему записи плана группируются по дням.
export function toDateKey(date: Date): string {
  const month = String(date.getMonth() + 1).padStart(2, '0');
  const day = String(date.getDate()).padStart(2, '0');
  return `${date.getFullYear()}-${month}-${day}`;
}

export function isSameDay(a: Date, b: Date): boolean {
  return toDateKey(a) === toDateKey(b);
}

// Сетка месяца: недели по семь дней, начиная с понедельника.
// Первый элемент month — первое число месяца.
export function monthGrid(month: Date): Date[][] {
  // Сколько дней предыдущего месяца идёт перед первым числом.
  const offset = (month.getDay() + 6) % 7;
  const daysInMonth = new Date(month.getFullYear(), month.getMonth() + 1, 0).getDate();
  const weeks = Math.ceil((offset + daysInMonth) / 7);

  return Array.from({ length: weeks }, (_, week) =>
    Array.from(
      { length: 7 },
      (_, day) => new Date(month.getFullYear(), month.getMonth(), 1 - offset + week * 7 + day),
    ),
  );
}

// «декабрь 2026 г.»
export function formatMonthTitle(month: Date): string {
  return month.toLocaleDateString('ru-RU', { month: 'long', year: 'numeric' });
}

// «17 декабря, четверг»
export function formatLongDate(date: Date): string {
  const day = date.toLocaleDateString('ru-RU', { day: 'numeric', month: 'long' });
  const weekday = date.toLocaleDateString('ru-RU', { weekday: 'long' });
  return `${day}, ${weekday}`;
}
