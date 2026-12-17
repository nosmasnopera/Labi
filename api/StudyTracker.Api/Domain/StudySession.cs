namespace StudyTracker.Api.Domain;

/// <summary>
/// Одно занятие: от момента начала до момента завершения.
/// Пока занятие идёт, поле EndedAt пустое.
/// </summary>
public class StudySession
{
    public const int MaxNoteLength = 100;

    public int Id { get; set; }

    /// <summary>Кому принадлежит запись.</summary>
    public int UserId { get; set; }
    /// <summary>Что изучали. Поле необязательное.</summary>
    public string? Note { get; set; }

    /// <summary>По какой книге шло занятие, если книга была открыта.</summary>
    public int? BookId { get; set; }

    public DateTime StartedAt { get; set; }

    public DateTime? EndedAt { get; set; }

    public bool IsActive => EndedAt is null;

    /// <summary>Длительность занятия в секундах. Для незавершённого занятия считается до момента now.</summary>
    public long DurationSeconds(DateTime now)
    {
        return Math.Max(0, (long)((EndedAt ?? now) - StartedAt).TotalSeconds);
    }

    /// <summary>Начать новое занятие в момент now.</summary>
    public static StudySession Start(string? note, int? bookId, DateTime now)
    {
        note = note?.Trim();
        if (note?.Length > MaxNoteLength)
            throw new ValidationException("note", $"Максимум {MaxNoteLength} символов");

        return new StudySession
        {
            Note = string.IsNullOrEmpty(note) ? null : note,
            BookId = bookId,
            StartedAt = now
        };
    }

    /// <summary>Завершить занятие в момент now.</summary>
    public void Finish(DateTime now)
    {
        if (!IsActive) throw new ConflictException("Занятие уже завершено");
        // Если часы на сервере отстали от момента начала, занятие считается мгновенным:
        // длительность не может получиться отрицательной.
        EndedAt = now > StartedAt ? now : StartedAt;
    }
}
