// Одно занятие: от нажатия «Начать» до нажатия «Закончить».
export interface StudySession {
  id: number;
  // Что изучали. Поле необязательное.
  note: string | null;
  // По какой книге занимались, если книга была открыта.
  bookId: number | null;
  // Название книги занятия. Считается на сервере.
  bookTitle: string | null;
  // Дата и время начала занятия в формате ISO.
  startedAt: string;
  // Дата и время окончания. Пока занятие идёт — null.
  endedAt: string | null;
  // Длительность занятия в секундах.
  durationSeconds: number;
}

// Страница списка из ответа API.
export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  // Сколько всего записей, а не только на этой странице.
  totalCount: number;
}

// Суммарное время завершённых занятий.
export interface SessionStats {
  // Сколько секунд занимались с начала указанного периода.
  periodSeconds: number;
  totalSeconds: number;
  finishedCount: number;
}

// Книга, загруженная пользователем.
export interface Book {
  id: number;
  title: string;
  author: string;
  // Имя файла, которое дал пользователь.
  fileName: string;
  // Тип файла, например application/pdf.
  contentType: string;
  // Размер файла в байтах.
  size: number;
  // Дата и время загрузки в формате ISO.
  uploadedAt: string;
}

// Пользователь, который вошёл в приложение.
export interface User {
  id: number;
  login: string;
  // Роль: user — обычный пользователь, admin — администратор.
  role: string;
}

// Ответ сервера на вход и регистрацию.
export interface AuthResult {
  // Токен входа. Его клиент передаёт в каждом запросе.
  token: string;
  user: User;
}

// Пользователь со статистикой занятий — из списка для администратора.
export interface UserSummary extends User {
  // Дата и время регистрации в формате ISO.
  registeredAt: string;
  totalSeconds: number;
  finishedCount: number;
}

// Данные формы загрузки книги.
export interface BookUpload {
  title: string;
  author: string;
  file: File;
}

// Запись в плане на день: что планируется изучить.
export interface PlanEntry {
  id: number;
  // День в формате «ГГГГ-ММ-ДД».
  date: string;
  text: string;
}

// Ответ API с описанием ошибки.
export interface ProblemDetails {
  title: string;
  status: number;
  // Ошибки по полям: имя поля → список сообщений.
  errors?: Record<string, string[]>;
}
