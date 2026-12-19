using Npgsql;
using StudyTracker.Api.Application;
using StudyTracker.Api.Domain;

namespace StudyTracker.Api.Infrastructure;

/// <summary>
/// Хранилище книг в PostgreSQL: запросы написаны на чистом SQL и выполняются через Npgsql.
/// Каждый запрос выбирает и меняет только книги указанного пользователя.
/// Содержимое файла читается из базы только для чтения и скачивания книги.
/// </summary>
public class BookRepository(NpgsqlDataSource dataSource) : IBookRepository
{
    // Сведения о книге без содержимого файла. Размер файла база данных вычисляет из содержимого.
    private const string SummaryColumns =
        "user_id, id, title, author, file_name, content_type, octet_length(content) AS size, uploaded_at";

    // То же самое вместе с содержимым файла.
    private const string FileColumns =
        "user_id, id, title, author, file_name, content_type, content, octet_length(content) AS size, uploaded_at";

    public async Task<PagedResult<Book>> GetPageAsync(
        int userId,
        PagedQuery query,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);

        var books = new List<Book>();
        await using (var command = new NpgsqlCommand(
            $"""
             SELECT {SummaryColumns} FROM books
             WHERE user_id = @user_id
             ORDER BY uploaded_at DESC, id DESC
             LIMIT @limit OFFSET @offset
             """,
            connection))
        {
            command.Parameters.AddWithValue("user_id", userId);
            command.Parameters.AddWithValue("limit", query.PageSize);
            command.Parameters.AddWithValue("offset", query.Offset);

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken)) books.Add(ReadBook(reader, withContent: false));
        }

        await using var count = new NpgsqlCommand("SELECT count(*) FROM books WHERE user_id = @user_id", connection);
        count.Parameters.AddWithValue("user_id", userId);
        var totalCount = (int)(long)(await count.ExecuteScalarAsync(cancellationToken))!;

        return new PagedResult<Book>(books, query.Page, query.PageSize, totalCount);
    }

    public Task<Book?> GetByIdAsync(int userId, int id, CancellationToken cancellationToken)
    {
        return FindAsync(userId, id, withContent: false, cancellationToken);
    }

    public Task<Book?> GetWithContentAsync(int userId, int id, CancellationToken cancellationToken)
    {
        return FindAsync(userId, id, withContent: true, cancellationToken);
    }

    public async Task<IReadOnlyDictionary<int, string>> GetTitlesAsync(
        int userId,
        IReadOnlyCollection<int> ids,
        CancellationToken cancellationToken)
    {
        var titles = new Dictionary<int, string>();
        if (ids.Count == 0) return titles;

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            "SELECT id, title FROM books WHERE user_id = @user_id AND id = ANY(@ids)",
            connection);
        command.Parameters.AddWithValue("user_id", userId);
        command.Parameters.AddWithValue("ids", ids.ToArray());

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken)) titles[reader.GetInt32(0)] = reader.GetString(1);
        return titles;
    }

    public async Task AddAsync(Book book, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            """
            INSERT INTO books (user_id, title, author, file_name, content_type, content, uploaded_at)
            VALUES (@user_id, @title, @author, @file_name, @content_type, @content, @uploaded_at)
            RETURNING id
            """,
            connection);
        command.Parameters.AddWithValue("user_id", book.UserId);
        command.Parameters.AddWithValue("title", book.Title);
        command.Parameters.AddWithValue("author", book.Author);
        command.Parameters.AddWithValue("file_name", book.FileName);
        command.Parameters.AddWithValue("content_type", book.ContentType);
        command.Parameters.AddWithValue("content", book.Content);
        command.Parameters.AddWithValue("uploaded_at", book.UploadedAt);

        // База данных сама назначает идентификатор новой книге.
        book.Id = (int)(await command.ExecuteScalarAsync(cancellationToken))!;
    }

    public async Task UpdateAsync(Book book, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            "UPDATE books SET title = @title, author = @author WHERE id = @id AND user_id = @user_id",
            connection);
        command.Parameters.AddWithValue("title", book.Title);
        command.Parameters.AddWithValue("author", book.Author);
        command.Parameters.AddWithValue("id", book.Id);
        command.Parameters.AddWithValue("user_id", book.UserId);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task DeleteAsync(Book book, CancellationToken cancellationToken)
    {
        // Занятия по книге остаются в истории: база данных очищает в них ссылку на удалённую книгу.
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            "DELETE FROM books WHERE id = @id AND user_id = @user_id",
            connection);
        command.Parameters.AddWithValue("id", book.Id);
        command.Parameters.AddWithValue("user_id", book.UserId);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    /// <summary>Ищет книгу пользователя по идентификатору — вместе с файлом или без него.</summary>
    private async Task<Book?> FindAsync(int userId, int id, bool withContent, CancellationToken cancellationToken)
    {
        var columns = withContent ? FileColumns : SummaryColumns;

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = new NpgsqlCommand(
            $"SELECT {columns} FROM books WHERE id = @id AND user_id = @user_id",
            connection);
        command.Parameters.AddWithValue("id", id);
        command.Parameters.AddWithValue("user_id", userId);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadBook(reader, withContent) : null;
    }

    /// <summary>Читает книгу из строки результата — вместе с содержимым файла или без него.</summary>
    private static Book ReadBook(NpgsqlDataReader reader, bool withContent)
    {
        return new Book
        {
            Id = Column<int>(reader, "id"),
            UserId = Column<int>(reader, "user_id"),
            Title = Column<string>(reader, "title"),
            Author = Column<string>(reader, "author"),
            FileName = Column<string>(reader, "file_name"),
            ContentType = Column<string>(reader, "content_type"),
            Size = Column<long>(reader, "size"),
            UploadedAt = Column<DateTime>(reader, "uploaded_at"),
            Content = withContent ? Column<byte[]>(reader, "content") : []
        };
    }

    private static T Column<T>(NpgsqlDataReader reader, string name)
    {
        return reader.GetFieldValue<T>(reader.GetOrdinal(name));
    }
}
