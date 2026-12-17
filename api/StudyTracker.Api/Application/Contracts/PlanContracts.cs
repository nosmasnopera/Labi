using StudyTracker.Api.Domain;

namespace StudyTracker.Api.Application.Contracts;

/// <summary>Запись плана в ответе API.</summary>
public record PlanEntryDto(int Id, DateOnly Date, string Text)
{
    public static PlanEntryDto From(PlanEntry entry) => new(entry.Id, entry.Date, entry.Text);
}

/// <summary>Данные для новой записи плана.</summary>
public record CreatePlanEntryRequest(DateOnly? Date, string? Text);

/// <summary>Данные для изменения текста записи.</summary>
public record UpdatePlanEntryRequest(string? Text);
