import { StudySession } from '../models';

const SECONDS_PER_MINUTE = 60;
const SECONDS_PER_HOUR = 60 * SECONDS_PER_MINUTE;

// Длительность занятия в секундах. Для незавершённого занятия считается до текущего момента.
export function durationSeconds(session: StudySession, now = Date.now()): number {
  const end = session.endedAt ? Date.parse(session.endedAt) : now;
  return Math.max(0, Math.floor((end - Date.parse(session.startedAt)) / 1000));
}

// Часы идущего таймера в виде «ЧЧ:ММ:СС».
export function formatClock(totalSeconds: number): string {
  const seconds = Math.floor(totalSeconds);
  const hours = Math.floor(seconds / SECONDS_PER_HOUR);
  const minutes = Math.floor((seconds % SECONDS_PER_HOUR) / SECONDS_PER_MINUTE);
  return [hours, minutes, seconds % SECONDS_PER_MINUTE]
    .map((part) => String(part).padStart(2, '0'))
    .join(':');
}

// Длительность в виде «1 ч 20 мин» или «45 мин».
export function formatDuration(totalSeconds: number): string {
  const seconds = Math.floor(totalSeconds);
  const hours = Math.floor(seconds / SECONDS_PER_HOUR);
  const minutes = Math.floor((seconds % SECONDS_PER_HOUR) / SECONDS_PER_MINUTE);
  if (hours > 0) return minutes > 0 ? `${hours} ч ${minutes} мин` : `${hours} ч`;
  return minutes > 0 ? `${minutes} мин` : 'меньше минуты';
}

// Дата и время в виде «17 дек, 14:05».
export function formatDateTime(iso: string): string {
  return new Date(iso).toLocaleString('ru-RU', {
    day: 'numeric',
    month: 'short',
    hour: '2-digit',
    minute: '2-digit',
  });
}

// Размер файла в виде «2,4 МБ».
export function formatFileSize(bytes: number): string {
  if (bytes < 1024) return `${bytes} Б`;
  if (bytes < 1024 * 1024) return `${Math.round(bytes / 1024)} КБ`;
  return `${(bytes / (1024 * 1024)).toFixed(1).replace('.', ',')} МБ`;
}

// Начало сегодняшнего дня в часовом поясе пользователя (в миллисекундах).
export function startOfToday(): number {
  const date = new Date();
  date.setHours(0, 0, 0, 0);
  return date.getTime();
}
