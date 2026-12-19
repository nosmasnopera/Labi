using StudyTracker.Api.Application;
using StudyTracker.Api.Domain;

namespace StudyTracker.Api.Tests.Fakes;

/// <summary>Хранилище книг в памяти — заменяет базу данных в тестах.</summary>
public class InMemoryBookRepository(InMemoryStore store) : IBookRepository
{
    // Книги одного пользователя: как в базе данных, каждый запрос выбирает только их.
    private IEnumerable<Book> OfUser(int userId) => store.Books.Where(book => book.UserId == userId);

    public Task<PagedResult<Book>> GetPageAsync(int userId, PagedQuery query, CancellationToken cancellationToken)
    {
        var ordered = OfUser(userId).OrderByDescending(book => book.UploadedAt).ThenBy(book => book.Id).ToList();
        var items = ordered.Skip(query.Offset).Take(query.PageSize).ToList();
        return Task.FromResult(new PagedResult<Book>(items, query.Page, query.PageSize, ordered.Count));
    }

    public Task<Book?> GetByIdAsync(int userId, int id, CancellationToken cancellationToken)
    {
        return Task.FromResult(OfUser(userId).FirstOrDefault(book => book.Id == id));
    }

    public Task<Book?> GetWithContentAsync(int userId, int id, CancellationToken cancellationToken)
    {
        return Task.FromResult(OfUser(userId).FirstOrDefault(book => book.Id == id));
    }

    public Task<IReadOnlyDictionary<int, string>> GetTitlesAsync(
        int userId,
        IReadOnlyCollection<int> ids,
        CancellationToken cancellationToken)
    {
        IReadOnlyDictionary<int, string> titles = OfUser(userId)
            .Where(book => ids.Contains(book.Id))
            .ToDictionary(book => book.Id, book => book.Title);
        return Task.FromResult(titles);
    }

    public Task AddAsync(Book book, CancellationToken cancellationToken)
    {
        book.Id = store.NextBookId++;
        store.Books.Add(book);
        return Task.CompletedTask;
    }

    // Объект уже лежит в списке, поэтому менять в хранилище нечего.
    public Task UpdateAsync(Book book, CancellationToken cancellationToken) => Task.CompletedTask;

    public Task DeleteAsync(Book book, CancellationToken cancellationToken)
    {
        store.Books.Remove(book);
        // Занятия остаются в истории, но уже без ссылки на удалённую книгу.
        foreach (var session in store.Sessions.Where(session => session.BookId == book.Id))
            session.BookId = null;
        return Task.CompletedTask;
    }
}
