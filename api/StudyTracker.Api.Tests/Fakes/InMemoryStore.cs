using System.Text;
using StudyTracker.Api.Domain;

namespace StudyTracker.Api.Tests.Fakes;

/// <summary>
/// Общая память подмен хранилищ: пользователи, роли, занятия, книги и записи плана.
/// </summary>
public sealed class InMemoryStore
{
    public List<User> Users { get; } = [];

    public List<Role> Roles { get; } = [new() { Id = 1, Name = Role.User }, new() { Id = 2, Name = Role.Admin }];

    public List<StudySession> Sessions { get; } = [];
    public List<Book> Books { get; } = [];
    public List<PlanEntry> PlanEntries { get; } = [];

    // Счётчики идентификаторов — как генераторы идентификаторов в базе данных.
    public int NextUserId { get; set; } = 1;
    public int NextSessionId { get; set; } = 1;
    public int NextBookId { get; set; } = 1;
    public int NextPlanEntryId { get; set; } = 1;

    /// <summary>Добавляет пользователя с логином, паролем и ролью. Вместо пароля сохраняется его хеш.</summary>
    public User AddUser(string login, string password, string role, DateTime now)
    {
        var user = User.Create(login, password, now);
        user.Id = NextUserId++;
        user.Role = Roles.Single(item => item.Name == role);
        user.RoleId = user.Role.Id;
        Users.Add(user);
        return user;
    }

    /// <summary>Память с демонстрационными данными: 5 книг, 6 занятий и 5 записей плана.</summary>
    public static InMemoryStore WithDemoData(DateTime now)
    {
        var store = new InMemoryStore();

        // Демонстрационные пользователи: demo — обычный пользователь, admin — администратор.
        // Пароли — demo123 и admin123, как в начальных данных базы данных. Записи дневника принадлежат пользователю demo.
        var demo = store.AddUser("demo", "demo123", Role.User, now);
        store.AddUser("admin", "admin123", Role.Admin, now);

        // Демонстрационные книги — обычные тексты, их можно открыть в читалке.
        var books = new (string Title, string Author, string FileName, string Text)[]
        {
            ("Конспект: государство и его признаки", "Мои заметки", "gosudarstvo-i-priznaki.txt",
                "Государство — организация политической власти, которая управляет обществом на определённой территории.\n\n"
                + "Признаки: территория, население, публичная власть, право, налоги.\n\n"
                + "Функции делятся на внутренние (экономика, образование, порядок) и внешние (оборона, международные отношения).\n"),
            ("Шпаргалка: производные", "Мои заметки", "shpargalka-proizvodnye.txt",
                "(x^n)' = n·x^(n−1)\n(a^x)' = a^x·ln(a)\n(sin x)' = cos x\n(cos x)' = −sin x\n"
                + "(u·v)' = u'·v + u·v'\n(f(g(x)))' = f'(g(x))·g'(x)\n"),
            ("Английский: 30 слов для чтения текстов", "Мои заметки", "angliyskie-slova.txt",
                "government — правительство\npolicy — политика\nmanagement — управление\ncitizen — гражданин\n"
                + "law — закон\npower — власть\nsociety — общество\nservice — служба\nbudget — бюджет\nregion — регион\n"),
            ("Как конспектировать лекции", "Мои заметки", "kak-konspektirovat.txt",
                "1. Записывайте только новые мысли, а не каждое слово.\n"
                + "2. Оставляйте поля для вопросов и дополнений.\n"
                + "3. В конце лекции выделите три главные идеи.\n"
                + "4. Через день перечитайте конспект и дополните его.\n"),
            ("Цели на семестр", "Мои заметки", "tseli-na-semestr.txt",
                "— Закрыть все сессии без пересдач.\n— Прочитать пять книг из списка кафедры.\n"
                + "— Разобраться в статистике.\n— Заниматься не меньше часа в день.\n"),
        };
        foreach (var item in books)
        {
            var content = Encoding.UTF8.GetBytes(item.Text);
            var book = Book.Create(item.Title, item.Author, item.FileName, "text/plain", content.Length, now.AddDays(-10));
            book.Id = store.NextBookId++;
            book.UserId = demo.Id;
            book.Content = content;
            store.Books.Add(book);
        }

        // Как давно началось занятие и сколько минут оно длилось.
        var sessions = new (string? Note, int? BookId, TimeSpan StartedAgo, int Minutes)[]
        {
            ("Математика", null, TimeSpan.FromHours(5), 45),
            (null, 1, TimeSpan.FromHours(3), 30),
            ("Английский язык", null, TimeSpan.FromHours(20), 60),
            (null, 2, TimeSpan.FromHours(22), 40),
            (null, 3, TimeSpan.FromDays(4), 90),
            ("Физика", null, TimeSpan.FromDays(8), 25),
        };
        foreach (var item in sessions)
        {
            var startedAt = now - item.StartedAgo;
            store.Sessions.Add(new StudySession
            {
                Id = store.NextSessionId++,
                UserId = demo.Id,
                Note = item.Note,
                BookId = item.BookId,
                StartedAt = startedAt,
                EndedAt = startedAt.AddMinutes(item.Minutes)
            });
        }

        var today = DateOnly.FromDateTime(now);
        var plan = new (int InDays, string Text)[]
        {
            (0, "Глава 3, задачи 1–10"),
            (0, "Повторить формулы"),
            (1, "Прочитать статью по теме"),
            (3, "Подготовиться к семинару"),
            (7, "Итоговое повторение"),
        };
        foreach (var item in plan)
        {
            store.PlanEntries.Add(new PlanEntry { Id = store.NextPlanEntryId++, UserId = demo.Id, Date = today.AddDays(item.InDays), Text = item.Text });
        }

        return store;
    }
}
