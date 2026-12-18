import { HttpErrorResponse } from '@angular/common/http';
import { ProblemDetails } from '../models';

// Наибольший размер страницы, который отдаёт сервер.
export const MAX_PAGE_SIZE = 100;

// Ошибки формы: имя поля → текст ошибки. Для ошибки, которая не относится к полю, используется ключ form.
export type FieldErrors = Record<string, string>;

// Превращает ошибку запроса в ошибки по полям. Ошибки берутся из ответа сервера,
// а если ответа нет (сервер не запущен), составляется общее сообщение.
export function fieldErrorsOf(error: HttpErrorResponse): FieldErrors {
  const problem = error.error as ProblemDetails | null;
  if (problem?.errors) {
    return Object.fromEntries(
      Object.entries(problem.errors).map(([field, messages]) => [field, messages.join(' ')]),
    );
  }
  if (error.status === 0) return { form: 'Сервер недоступен. Проверьте, запущен ли бэкенд' };
  return { form: problem?.title ?? `Запрос не выполнен (код ${error.status})` };
}

// Сообщение для показа на странице: первая ошибка из ответа сервера или общее сообщение.
export function messageOf(error: HttpErrorResponse): string {
  return Object.values(fieldErrorsOf(error))[0];
}
