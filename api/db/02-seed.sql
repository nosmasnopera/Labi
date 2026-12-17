-- Начальные данные: по пять записей и больше в каждой таблице.
-- Скрипт выполняется один раз — на пустой базе данных.
-- Даты заданы относительно текущего момента, поэтому демонстрационные данные всегда свежие.

BEGIN;

-- Книги — обычные тексты, их можно открыть в читалке приложения.
INSERT INTO books (id, title, author, file_name, content_type, content, uploaded_at) VALUES
    (1, 'Конспект: государство и его признаки', 'Мои заметки', 'gosudarstvo-i-priznaki.txt', 'text/plain',
        convert_to(
            'Государство — организация политической власти, которая управляет обществом на определённой территории.' || E'\n\n' ||
            'Признаки: территория, население, публичная власть, право, налоги.' || E'\n\n' ||
            'Функции делятся на внутренние (экономика, образование, порядок) и внешние (оборона, международные отношения).' || E'\n',
            'UTF8'),
        now() - interval '10 days'),
    (2, 'Шпаргалка: производные', 'Мои заметки', 'shpargalka-proizvodnye.txt', 'text/plain',
        convert_to(
            '(x^n)'' = n·x^(n−1)' || E'\n' ||
            '(a^x)'' = a^x·ln(a)' || E'\n' ||
            '(sin x)'' = cos x' || E'\n' ||
            '(cos x)'' = −sin x' || E'\n' ||
            '(u·v)'' = u''·v + u·v''' || E'\n' ||
            '(f(g(x)))'' = f''(g(x))·g''(x)' || E'\n',
            'UTF8'),
        now() - interval '9 days'),
    (3, 'Английский: 30 слов для чтения текстов', 'Мои заметки', 'angliyskie-slova.txt', 'text/plain',
        convert_to(
            'government — правительство' || E'\n' ||
            'policy — политика' || E'\n' ||
            'management — управление' || E'\n' ||
            'citizen — гражданин' || E'\n' ||
            'law — закон' || E'\n' ||
            'power — власть' || E'\n' ||
            'society — общество' || E'\n' ||
            'service — служба' || E'\n' ||
            'budget — бюджет' || E'\n' ||
            'region — регион' || E'\n',
            'UTF8'),
        now() - interval '8 days'),
    (4, 'Как конспектировать лекции', 'Мои заметки', 'kak-konspektirovat.txt', 'text/plain',
        convert_to(
            '1. Записывайте только новые мысли, а не каждое слово.' || E'\n' ||
            '2. Оставляйте поля для вопросов и дополнений.' || E'\n' ||
            '3. В конце лекции выделите три главные идеи.' || E'\n' ||
            '4. Через день перечитайте конспект и дополните его.' || E'\n',
            'UTF8'),
        now() - interval '7 days'),
    (5, 'Цели на семестр', 'Мои заметки', 'tseli-na-semestr.txt', 'text/plain',
        convert_to(
            '— Закрыть все сессии без пересдач.' || E'\n' ||
            '— Прочитать пять книг из списка кафедры.' || E'\n' ||
            '— Разобраться в статистике.' || E'\n' ||
            '— Заниматься не меньше часа в день.' || E'\n',
            'UTF8'),
        now() - interval '6 days');

-- Завершённые занятия. Занятие по книге ссылается на книгу; столбца с названием книги здесь нет.
INSERT INTO study_sessions (id, note, book_id, started_at, ended_at) VALUES
    (1, 'Математика', NULL, now() - interval '5 hours', now() - interval '4 hours 15 minutes'),
    (2, NULL, 1, now() - interval '3 hours', now() - interval '2 hours 30 minutes'),
    (3, 'Английский язык', NULL, now() - interval '20 hours', now() - interval '19 hours'),
    (4, NULL, 2, now() - interval '22 hours', now() - interval '21 hours 20 minutes'),
    (5, NULL, 3, now() - interval '4 days', now() - interval '4 days' + interval '90 minutes'),
    (6, 'Физика', NULL, now() - interval '8 days', now() - interval '8 days' + interval '25 minutes');

-- Записи плана на ближайшие дни.
INSERT INTO plan_entries (id, date, text) VALUES
    (1, current_date, 'Глава 3, задачи 1–10'),
    (2, current_date, 'Повторить формулы'),
    (3, current_date + 1, 'Прочитать статью по теме'),
    (4, current_date + 3, 'Подготовиться к семинару'),
    (5, current_date + 7, 'Итоговое повторение');

-- Идентификаторы записаны явно, поэтому счётчики продолжают нумерацию с последней записи.
SELECT setval(pg_get_serial_sequence('books', 'id'), (SELECT max(id) FROM books));
SELECT setval(pg_get_serial_sequence('study_sessions', 'id'), (SELECT max(id) FROM study_sessions));
SELECT setval(pg_get_serial_sequence('plan_entries', 'id'), (SELECT max(id) FROM plan_entries));

COMMIT;
