using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Net.Http.Headers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Time.Testing;
using StudyTracker.Api.Application;
using StudyTracker.Api.Application.Contracts;
using StudyTracker.Api.Controllers;
using StudyTracker.Api.Domain;
using StudyTracker.Api.Tests.Fakes;

namespace StudyTracker.Api.Tests.Controllers;

/// <summary>Методы контроллера книг: коды ответов, файл книги и данные.</summary>
public class BooksControllerTests
{
    private static readonly byte[] FileContent = [1, 2, 3, 4];

    private readonly FakeTimeProvider clock = new(new DateTime(2026, 12, 17, 10, 0, 0, DateTimeKind.Utc));
    private readonly InMemoryStore store = new();

    private BooksController CreateController() =>
        new(new BookService(new InMemoryBookRepository(store), clock, new FakeCurrentUser(1)));

    // Файл, который приходит в форме на странице библиотеки.
    private static IFormFile CreateFile(string fileName = "book.pdf", string contentType = "application/pdf")
    {
        var stream = new MemoryStream(FileContent);
        return new FormFile(stream, 0, stream.Length, "file", fileName)
        {
            Headers = new HeaderDictionary { [HeaderNames.ContentType] = contentType }
        };
    }

    // Загружает книгу и возвращает её из ответа контроллера.
    private async Task<BookDto> UploadAsync(BooksController controller, string title)
    {
        var result = await controller.Create(title, "Иванов", CreateFile(), CancellationToken.None);
        return Assert.IsType<BookDto>(Assert.IsType<CreatedAtActionResult>(result.Result).Value);
    }

    [Fact]
    public async Task Create_Returns201AndStoresFile()
    {
        var controller = CreateController();

        var result = await controller.Create("Учебник", "Иванов", CreateFile(), CancellationToken.None);

        var created = Assert.IsType<CreatedAtActionResult>(result.Result);
        Assert.Equal(StatusCodes.Status201Created, created.StatusCode);
        Assert.Equal(1, created.RouteValues?["id"]);
        var book = Assert.IsType<BookDto>(created.Value);
        Assert.Equal("Учебник", book.Title);

        var stored = Assert.Single(store.Books);
        Assert.Equal(book.Id, stored.Id);
        Assert.Equal(FileContent, stored.Content);
    }

    [Fact]
    public async Task Create_WithoutFile_ReturnsFieldError()
    {
        var controller = CreateController();

        var error = await Assert.ThrowsAsync<ValidationException>(
            () => controller.Create("Учебник", "Иванов", null, CancellationToken.None));

        Assert.Contains("file", error.Errors.Keys);
    }

    [Fact]
    public async Task Create_WithWrongExtension_ReturnsFieldError()
    {
        var controller = CreateController();

        var error = await Assert.ThrowsAsync<ValidationException>(
            () => controller.Create("Учебник", "Иванов", CreateFile("book.exe"), CancellationToken.None));

        Assert.Contains("file", error.Errors.Keys);
        Assert.Empty(store.Books);
    }

    [Fact]
    public async Task GetList_ReturnsPageOfBooks()
    {
        var controller = CreateController();
        await UploadAsync(controller, "Первый");
        clock.Advance(TimeSpan.FromMinutes(1));
        await UploadAsync(controller, "Второй");

        var page = await controller.GetList(page: 2, pageSize: 1, CancellationToken.None);

        // Новые книги идут первыми, поэтому на второй странице — первая загруженная книга.
        Assert.Equal(2, page.TotalCount);
        Assert.Equal(2, page.Page);
        Assert.Equal("Первый", Assert.Single(page.Items).Title);
    }

    [Fact]
    public async Task Get_ReturnsBook()
    {
        var controller = CreateController();
        var book = await UploadAsync(controller, "Учебник");

        var found = await controller.Get(book.Id, CancellationToken.None);

        Assert.Equal(book.Id, found.Id);
        Assert.Equal(FileContent.Length, found.Size);
    }

    [Fact]
    public async Task Get_OfUnknownBook_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => CreateController().Get(42, CancellationToken.None));
    }

    [Fact]
    public async Task Download_ReturnsFileWithTypeAndName()
    {
        var controller = CreateController();
        var book = await UploadAsync(controller, "Учебник");

        var result = await controller.Download(book.Id, CancellationToken.None);

        var file = Assert.IsType<FileContentResult>(result);
        Assert.Equal("application/pdf", file.ContentType);
        Assert.Equal("book.pdf", file.FileDownloadName);
        Assert.Equal(FileContent, file.FileContents);
    }

    [Fact]
    public async Task Download_OfUnknownBook_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => CreateController().Download(42, CancellationToken.None));
    }

    [Fact]
    public async Task Update_ChangesTitleAndAuthor()
    {
        var controller = CreateController();
        var book = await UploadAsync(controller, "Учебник");

        var updated = await controller.Update(book.Id, new UpdateBookRequest("Задачник", "Петров"), CancellationToken.None);

        Assert.Equal("Задачник", updated.Title);
        Assert.Equal("Петров", updated.Author);
    }

    [Fact]
    public async Task Update_OfUnknownBook_ThrowsNotFound()
    {
        var controller = CreateController();

        await Assert.ThrowsAsync<NotFoundException>(
            () => controller.Update(42, new UpdateBookRequest("Задачник", "Петров"), CancellationToken.None));
    }

    [Fact]
    public async Task Delete_RemovesBookAndKeepsSession()
    {
        var controller = CreateController();
        var book = await UploadAsync(controller, "Учебник");
        store.Sessions.Add(new StudySession { Id = 1, BookId = book.Id, StartedAt = clock.GetUtcNow().UtcDateTime });

        var result = await controller.Delete(book.Id, CancellationToken.None);

        Assert.IsType<NoContentResult>(result);
        Assert.Empty(store.Books);
        // Занятие по удалённой книге остаётся в истории — уже без ссылки на книгу.
        Assert.Null(Assert.Single(store.Sessions).BookId);
    }

    [Fact]
    public async Task Delete_OfUnknownBook_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => CreateController().Delete(42, CancellationToken.None));
    }
}
