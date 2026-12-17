using StudyTracker.Api.Domain;

namespace StudyTracker.Api.Application;

/// <summary>Хранилище книг.</summary>
public interface IBookRepository
{
    /// <summary>Одна страница списка книг — без содержимого файлов.</summary>
    Task<PagedResult<Book>> GetPageAsync(PagedQuery query, CancellationToken cancellationToken);

    /// <summary>Сведения о книге без содержимого файла.</summary>
    Task<Book?> GetByIdAsync(int id, CancellationToken cancellationToken);

    /// <summary>Книга вместе с содержимым файла — для скачивания и чтения.</summary>
    Task<Book?> GetWithContentAsync(int id, CancellationToken cancellationToken);

    /// <summary>Названия книг по их идентификаторам.</summary>
    Task<IReadOnlyDictionary<int, string>> GetTitlesAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken);

    Task AddAsync(Book book, CancellationToken cancellationToken);

    Task UpdateAsync(Book book, CancellationToken cancellationToken);

    Task DeleteAsync(Book book, CancellationToken cancellationToken);
}
