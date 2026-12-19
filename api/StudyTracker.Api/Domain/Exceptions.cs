namespace StudyTracker.Api.Domain;

/// <summary>Данные не прошли проверку. Ошибки сгруппированы по полям.</summary>
public sealed class ValidationException : Exception
{
    public ValidationException(string field, string message)
        : this(new Dictionary<string, string[]> { [field] = [message] })
    {
    }

    public ValidationException(Dictionary<string, string[]> errors)
        : base("Проверка данных не пройдена")
    {
        Errors = errors;
    }

    /// <summary>Ошибки: имя поля — список сообщений.</summary>
    public Dictionary<string, string[]> Errors { get; }
}

/// <summary>Объект не найден.</summary>
public sealed class NotFoundException(string message) : Exception(message);

/// <summary>Запрос противоречит текущему состоянию данных.</summary>
public sealed class ConflictException(string message) : Exception(message);

/// <summary>Пользователь не вошёл в приложение или ввёл неверные данные для входа.</summary>
public sealed class UnauthorizedException(string message) : Exception(message);
