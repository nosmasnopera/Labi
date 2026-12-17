using StudyTracker.Api.Domain;

namespace StudyTracker.Api.Application.Contracts;

/// <summary>Книга в ответе API.</summary>
public record BookDto(
    int Id,
    string Title,
    string Author,
    string FileName,
    string ContentType,
    long Size,
    DateTime UploadedAt)
{
    public static BookDto From(Book book)
    {
        return new BookDto(book.Id, book.Title, book.Author, book.FileName, book.ContentType, book.Size, book.UploadedAt);
    }
}

/// <summary>Файл книги для скачивания.</summary>
public record BookFile(string FileName, string ContentType, byte[] Content);

/// <summary>Загруженный пользователем файл книги.</summary>
public record BookUpload(string FileName, string ContentType, long Size, Stream Content);

/// <summary>Данные для изменения сведений о книге.</summary>
public record UpdateBookRequest(string? Title, string? Author);
