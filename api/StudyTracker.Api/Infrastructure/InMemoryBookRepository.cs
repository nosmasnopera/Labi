using StudyTracker.Api.Application;
using StudyTracker.Api.Domain;

namespace StudyTracker.Api.Infrastructure;

/// <summary>Заглушка хранилища книг: данные держатся в памяти приложения.</summary>
public class InMemoryBookRepository(InMemoryStore store) : IBookRepository
{
    public Task<PagedResult<Book>> GetPageAsync(PagedQuery query, CancellationToken cancellationToken)
    {
        var ordered = store.Books.OrderByDescending(book => book.UploadedAt).ToList();
        var items = ordered.Skip(query.Offset).Take(query.PageSize).ToList();
        return Task.FromResult(new PagedResult<Book>(items, query.Page, query.PageSize, ordered.Count));
    }

    public Task<Book?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        return Task.FromResult(store.Books.FirstOrDefault(book => book.Id == id));
    }

    public Task<Book?> GetWithContentAsync(int id, CancellationToken cancellationToken)
    {
        return Task.FromResult(store.Books.FirstOrDefault(book => book.Id == id));
    }

    public Task<IReadOnlyDictionary<int, string>> GetTitlesAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken)
    {
        IReadOnlyDictionary<int, string> titles = store.Books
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
