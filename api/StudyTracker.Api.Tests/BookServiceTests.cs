using Microsoft.Extensions.Time.Testing;
using StudyTracker.Api.Application;
using StudyTracker.Api.Application.Contracts;
using StudyTracker.Api.Domain;
using StudyTracker.Api.Tests.Fakes;

namespace StudyTracker.Api.Tests;

public class BookServiceTests
{
    private readonly FakeTimeProvider clock = new(new DateTime(2026, 12, 17, 10, 0, 0, DateTimeKind.Utc));
    private readonly InMemoryStore store = new();

    private const int UserId = 1;

    private BookService CreateService(int userId = UserId) =>
        new(new InMemoryBookRepository(store), clock, new FakeCurrentUser(userId));

    private static BookUpload PdfUpload(string fileName = "book.pdf", byte[]? content = null)
    {
        content ??= [1, 2, 3, 4];
        return new BookUpload(fileName, "application/pdf", content.Length, new MemoryStream(content));
    }

    [Fact]
    public async Task Upload_SavesBookAndFile()
    {
        var service = CreateService();

        var book = await service.UploadAsync("Учебник", "Иванов", PdfUpload(), CancellationToken.None);

        Assert.Equal("Учебник", book.Title);
        Assert.Equal(4, book.Size);
        var file = await service.GetFileAsync(book.Id, CancellationToken.None);
        Assert.Equal(new byte[] { 1, 2, 3, 4 }, file.Content);
    }

    [Fact]
    public async Task Upload_SavesOwnerOfBook()
    {
        var service = CreateService();

        await service.UploadAsync("Учебник", "Иванов", PdfUpload(), CancellationToken.None);

        Assert.Equal(UserId, Assert.Single(store.Books).UserId);
    }

    [Fact]
    public async Task GetFile_BookOfAnotherUser_ThrowsNotFound()
    {
        var service = CreateService();
        var book = await service.UploadAsync("Учебник", "Иванов", PdfUpload(), CancellationToken.None);

        await Assert.ThrowsAsync<NotFoundException>(
            () => CreateService(userId: 2).GetFileAsync(book.Id, CancellationToken.None));
    }

    [Fact]
    public async Task Upload_WithoutFile_ThrowsValidation()
    {
        var service = CreateService();

        var error = await Assert.ThrowsAsync<ValidationException>(
            () => service.UploadAsync("Учебник", "Иванов", null, CancellationToken.None));

        Assert.Contains("file", error.Errors.Keys);
    }

    [Theory]
    [InlineData("book.exe")]
    [InlineData("book.pdf.exe")]
    public async Task Upload_WithWrongExtension_ThrowsValidation(string fileName)
    {
        var service = CreateService();

        var error = await Assert.ThrowsAsync<ValidationException>(
            () => service.UploadAsync("Учебник", "Иванов", PdfUpload(fileName), CancellationToken.None));

        Assert.Contains("file", error.Errors.Keys);
    }

    [Theory]
    [InlineData("", "Иванов", "title")]
    [InlineData("Учебник", " ", "author")]
    public async Task Upload_WithEmptyField_ThrowsValidation(string title, string author, string field)
    {
        var service = CreateService();

        var error = await Assert.ThrowsAsync<ValidationException>(
            () => service.UploadAsync(title, author, PdfUpload(), CancellationToken.None));

        Assert.Contains(field, error.Errors.Keys);
    }

    [Fact]
    public async Task Update_ChangesTitleAndAuthor()
    {
        var service = CreateService();
        var book = await service.UploadAsync("Учебник", "Иванов", PdfUpload(), CancellationToken.None);

        var updated = await service.UpdateAsync(book.Id, new UpdateBookRequest("Новый учебник", "Петров"), CancellationToken.None);

        Assert.Equal("Новый учебник", updated.Title);
        Assert.Equal("Петров", updated.Author);
    }

    [Fact]
    public async Task Update_UnknownBook_ThrowsNotFound()
    {
        var service = CreateService();

        await Assert.ThrowsAsync<NotFoundException>(
            () => service.UpdateAsync(42, new UpdateBookRequest("Название", "Автор"), CancellationToken.None));
    }

    [Fact]
    public async Task Remove_ForgetsBookInSessions()
    {
        store.Books.Add(new Book { Id = 1, UserId = UserId, Title = "Учебник", Author = "Иванов", FileName = "book.pdf", ContentType = "application/pdf", Size = 10 });
        store.Sessions.Add(new StudySession { Id = 1, BookId = 1, StartedAt = clock.GetUtcNow().UtcDateTime, EndedAt = clock.GetUtcNow().UtcDateTime.AddMinutes(5) });
        var service = CreateService();

        await service.RemoveAsync(1, CancellationToken.None);

        Assert.Empty(await new InMemoryBookRepository(store).GetTitlesAsync(UserId, [1], CancellationToken.None));
        Assert.Null(store.Sessions[0].BookId);
    }

    [Fact]
    public async Task Get_UnknownBook_ThrowsNotFound()
    {
        var service = CreateService();

        await Assert.ThrowsAsync<NotFoundException>(
            () => service.GetAsync(42, CancellationToken.None));
    }
}
