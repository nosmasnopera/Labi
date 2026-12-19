namespace StudyTracker.Api.Domain;

/// <summary>Запись в плане на день: что планируется изучить.</summary>
public class PlanEntry
{
    public const int MaxTextLength = 200;

    public int Id { get; set; }

    /// <summary>Кому принадлежит запись.</summary>
    public int UserId { get; set; }
    /// <summary>День, на который составлена запись.</summary>
    public DateOnly Date { get; set; }

    public string Text { get; set; } = null!;

    /// <summary>Создаёт запись с проверкой текста.</summary>
    public static PlanEntry Create(DateOnly date, string? text)
    {
        var entry = new PlanEntry { Date = date };
        entry.ChangeText(text);
        return entry;
    }

    /// <summary>Изменить текст записи.</summary>
    public void ChangeText(string? text)
    {
        text = text?.Trim();
        if (string.IsNullOrEmpty(text)) throw new ValidationException("text", "Введите текст записи");
        if (text.Length > MaxTextLength)
            throw new ValidationException("text", $"Текст записи — не длиннее {MaxTextLength} символов");

        Text = text;
    }
}
