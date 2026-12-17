namespace StudyTracker.Api.Domain;

/// <summary>Параметры страницы списка.</summary>
public readonly record struct PagedQuery(int Page, int PageSize)
{
    public const int DefaultPageSize = 10;
    public const int MaxPageSize = 100;

    /// <summary>Проверяет параметры. Если они не заданы, берутся значения по умолчанию.</summary>
    public static PagedQuery From(int? page, int? pageSize)
    {
        var errors = new FieldErrors();
        if (page < 1) errors.Add("page", "Номер страницы должен быть не меньше 1");
        if (pageSize < 1) errors.Add("pageSize", "Размер страницы должен быть не меньше 1");
        else if (pageSize > MaxPageSize) errors.Add("pageSize", $"Размер страницы должен быть не больше {MaxPageSize}");
        errors.ThrowIfAny();

        return new PagedQuery(page ?? 1, pageSize ?? DefaultPageSize);
    }

    /// <summary>Сколько записей нужно пропустить перед текущей страницей.</summary>
    public int Offset => (Page - 1) * PageSize;
}

/// <summary>Одна страница списка.</summary>
public record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);
