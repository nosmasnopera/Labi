namespace StudyTracker.Api.Domain;

/// <summary>Загруженная пользователем книга.</summary>
public class Book
{
    public const int MaxTitleLength = 200;
    public const int MaxAuthorLength = 200;
    public const int MaxFileNameLength = 255;
    public const long MaxFileSize = 20 * 1024 * 1024;

    /// <summary>Форматы файлов, которые можно загрузить.</summary>
    public static readonly string[] AllowedExtensions = [".pdf", ".epub", ".fb2", ".djvu", ".txt"];

    public int Id { get; set; }

    /// <summary>Кому принадлежит запись.</summary>
    public int UserId { get; set; }
    public string Title { get; set; } = null!;

    public string Author { get; set; } = null!;

    /// <summary>Имя файла, которое дал пользователь.</summary>
    public string FileName { get; set; } = null!;

    public string ContentType { get; set; } = null!;

    /// <summary>Размер файла в байтах.</summary>
    public long Size { get; set; }

    /// <summary>Содержимое файла. Загружается из хранилища только для скачивания и чтения.</summary>
    public byte[] Content { get; set; } = [];

    public DateTime UploadedAt { get; set; }

    /// <summary>Создаёт книгу с проверкой данных.</summary>
    public static Book Create(string? title, string? author, string fileName, string contentType, long size, DateTime now)
    {
        var errors = new FieldErrors();

        title = title?.Trim();
        if (string.IsNullOrEmpty(title)) errors.Add("title", "Введите название книги");
        else if (title.Length > MaxTitleLength) errors.Add("title", $"Название — не длиннее {MaxTitleLength} символов");

        author = author?.Trim();
        if (string.IsNullOrEmpty(author)) errors.Add("author", "Введите автора");
        else if (author.Length > MaxAuthorLength) errors.Add("author", $"Автор — не длиннее {MaxAuthorLength} символов");

        // Из имени файла оставляем только само имя: без папок.
        fileName = string.IsNullOrEmpty(fileName) ? "" : Path.GetFileName(fileName);
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        if (fileName.Length == 0) errors.Add("file", "Выберите файл книги");
        else if (!AllowedExtensions.Contains(extension))
            errors.Add("file", $"Поддерживаются файлы: {string.Join(", ", AllowedExtensions)}");
        else if (fileName.Length > MaxFileNameLength)
            errors.Add("file", $"Имя файла — не длиннее {MaxFileNameLength} символов");

        if (size <= 0) errors.Add("file", "Файл пуст");
        else if (size > MaxFileSize) errors.Add("file", $"Файл больше {MaxFileSize / 1024 / 1024} МБ");

        errors.ThrowIfAny();

        return new Book
        {
            Title = title!,
            Author = author!,
            FileName = fileName,
            ContentType = string.IsNullOrEmpty(contentType) ? "application/octet-stream" : contentType,
            Size = size,
            UploadedAt = now
        };
    }

    /// <summary>Изменить название и автора.</summary>
    public void Rename(string? title, string? author)
    {
        var errors = new FieldErrors();

        title = title?.Trim();
        if (string.IsNullOrEmpty(title)) errors.Add("title", "Введите название книги");
        else if (title.Length > MaxTitleLength) errors.Add("title", $"Название — не длиннее {MaxTitleLength} символов");

        author = author?.Trim();
        if (string.IsNullOrEmpty(author)) errors.Add("author", "Введите автора");
        else if (author.Length > MaxAuthorLength) errors.Add("author", $"Автор — не длиннее {MaxAuthorLength} символов");

        errors.ThrowIfAny();

        Title = title!;
        Author = author!;
    }
}
