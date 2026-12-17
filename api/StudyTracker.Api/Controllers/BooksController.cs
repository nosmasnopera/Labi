using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudyTracker.Api.Application;
using StudyTracker.Api.Application.Contracts;
using StudyTracker.Api.Domain;

namespace StudyTracker.Api.Controllers;

/// <summary>Библиотека: загрузка, чтение и скачивание книг.</summary>
[Authorize]
[ApiController]
[Route("api/books")]
public class BooksController(BookService books) : ControllerBase
{
    /// <summary>Список книг постранично.</summary>
    [HttpGet]
    public Task<PagedResult<BookDto>> GetList(
        [FromQuery] int? page,
        [FromQuery] int? pageSize,
        CancellationToken cancellationToken)
    {
        return books.GetPageAsync(PagedQuery.From(page, pageSize), cancellationToken);
    }

    /// <summary>Сведения о книге.</summary>
    [HttpGet("{id:int}")]
    public Task<BookDto> Get(int id, CancellationToken cancellationToken)
    {
        return books.GetAsync(id, cancellationToken);
    }

    /// <summary>Скачать файл книги.</summary>
    [HttpGet("{id:int}/file")]
    public async Task<IActionResult> Download(int id, CancellationToken cancellationToken)
    {
        var file = await books.GetFileAsync(id, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    /// <summary>Загрузить книгу. Данные передаются в виде формы: поля title, author и файл file.</summary>
    [HttpPost]
    public async Task<ActionResult<BookDto>> Create(
        [FromForm] string? title,
        [FromForm] string? author,
        IFormFile? file,
        CancellationToken cancellationToken)
    {
        var book = await books.UploadAsync(title, author, ToUpload(file), cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = book.Id }, book);
    }

    /// <summary>Изменить название и автора книги.</summary>
    [HttpPut("{id:int}")]
    public Task<BookDto> Update(int id, [FromBody] UpdateBookRequest request, CancellationToken cancellationToken)
    {
        return books.UpdateAsync(id, request, cancellationToken);
    }

    /// <summary>Удалить книгу.</summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await books.RemoveAsync(id, cancellationToken);
        return NoContent();
    }

    private static BookUpload? ToUpload(IFormFile? file)
    {
        return file is null ? null : new BookUpload(file.FileName, file.ContentType, file.Length, file.OpenReadStream());
    }
}
