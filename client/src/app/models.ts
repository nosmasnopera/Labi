// Одно занятие: от нажатия «Начать» до нажатия «Закончить».
export interface StudySession {
  id: number;
  // Что изучали. Поле необязательное.
  note: string | null;
  // По какой книге занимались, если книга была открыта.
  bookId: number | null;
  // Дата и время начала занятия в формате ISO.
  startedAt: string;
  // Дата и время окончания. Пока занятие идёт — null.
  endedAt: string | null;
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
