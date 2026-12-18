namespace StudyTracker.Api.Domain;

/// <summary>Собирает ошибки проверки данных по полям.</summary>
public sealed class FieldErrors
{
    private readonly Dictionary<string, List<string>> errors = [];

    /// <summary>Добавляет ошибку для поля.</summary>
    public void Add(string field, string message)
    {
        if (!errors.TryGetValue(field, out var messages))
            errors[field] = messages = [];
        messages.Add(message);
    }

    /// <summary>Бросает ValidationException, если есть хоть одна ошибка.</summary>
    public void ThrowIfAny()
    {
        if (errors.Count == 0) return;
        throw new ValidationException(errors.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()));
    }
}
