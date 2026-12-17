using StudyTracker.Api.Domain;

namespace StudyTracker.Api.Application;

/// <summary>Хранилище книг.</summary>
public interface IBookRepository
{
    /// <summary>Одна страница списка книг пользователя — без содержимого файлов.</summary>
    Task<PagedResult<Book>> GetPageAsync(int userId, PagedQuery query, CancellationToken cancellationToken);

    /// <summary>Сведения о книге пользователя без содержимого файла.</summary>
    Task<Book?> GetByIdAsync(int userId, int id, CancellationToken cancellationToken);

    /// <summary>Книга пользователя вместе с содержимым файла — для скачивания и чтения.</summary>
    Task<Book?> GetWithContentAsync(int userId, int id, CancellationToken cancellationToken);

    /// <summary>Названия книг пользователя по их идентификаторам.</summary>
    Task<IReadOnlyDictionary<int, string>> GetTitlesAsync(int userId, IReadOnlyCollection<int> ids, CancellationToken cancellationToken);

    Task AddAsync(Book book, CancellationToken cancellationToken);

    Task UpdateAsync(Book book, CancellationToken cancellationToken);

    Task DeleteAsync(Book book, CancellationToken cancellationToken);
}
