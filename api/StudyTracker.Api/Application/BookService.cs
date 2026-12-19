using StudyTracker.Api.Application.Contracts;
using StudyTracker.Api.Domain;

namespace StudyTracker.Api.Application;

/// <summary>Сценарии работы с книгами: загрузка, скачивание, изменение сведений.</summary>
public class BookService(IBookRepository books, TimeProvider clock, ICurrentUser user)
{
    /// <summary>Список книг пользователя — одна страница.</summary>
    public async Task<PagedResult<BookDto>> GetPageAsync(PagedQuery query, CancellationToken cancellationToken)
    {
        var page = await books.GetPageAsync(user.Id, query, cancellationToken);
        return new PagedResult<BookDto>(page.Items.Select(BookDto.From).ToList(), page.Page, page.PageSize, page.TotalCount);
    }

    /// <summary>Сведения о книге пользователя по идентификатору.</summary>
    public async Task<BookDto> GetAsync(int id, CancellationToken cancellationToken)
    {
        return BookDto.From(await FindAsync(id, cancellationToken));
    }

    /// <summary>Файл книги для скачивания и чтения.</summary>
    public async Task<BookFile> GetFileAsync(int id, CancellationToken cancellationToken)
    {
        var book = await books.GetWithContentAsync(user.Id, id, cancellationToken)
            ?? throw new NotFoundException($"Книга #{id} не найдена");
        return new BookFile(book.FileName, book.ContentType, book.Content);
    }

    /// <summary>Загрузить книгу: сохранить файл и сведения о ней.</summary>
    public async Task<BookDto> UploadAsync(string? title, string? author, BookUpload? upload, CancellationToken cancellationToken)
    {
        if (upload is null) throw new ValidationException("file", "Выберите файл книги");

        var book = Book.Create(title, author, upload.FileName, upload.ContentType, upload.Size, clock.GetUtcNow().UtcDateTime);
        using var buffer = new MemoryStream();
        await upload.Content.CopyToAsync(buffer, cancellationToken);
        book.Content = buffer.ToArray();
        book.UserId = user.Id;

        await books.AddAsync(book, cancellationToken);
        return BookDto.From(book);
    }

    /// <summary>Изменить название и автора книги.</summary>
    public async Task<BookDto> UpdateAsync(int id, UpdateBookRequest request, CancellationToken cancellationToken)
    {
        var book = await FindAsync(id, cancellationToken);
        book.Rename(request.Title, request.Author);
        await books.UpdateAsync(book, cancellationToken);
        return BookDto.From(book);
    }

    /// <summary>Удалить книгу.</summary>
    public async Task RemoveAsync(int id, CancellationToken cancellationToken)
    {
        var book = await FindAsync(id, cancellationToken);
        await books.DeleteAsync(book, cancellationToken);
    }

    // Книга ищется только среди книг пользователя: чужие книги для него не существуют.
    private async Task<Book> FindAsync(int id, CancellationToken cancellationToken)
    {
        return await books.GetByIdAsync(user.Id, id, cancellationToken)
            ?? throw new NotFoundException($"Книга #{id} не найдена");
    }
}
