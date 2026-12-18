using StudyTracker.Api.Domain;

namespace StudyTracker.Api.Application.Contracts;

/// <summary>Занятие в ответе API.</summary>
public record StudySessionDto(
    int Id,
    string? Note,
    int? BookId,
    string? BookTitle,
    DateTime StartedAt,
    DateTime? EndedAt,
    long DurationSeconds)
{
    public static StudySessionDto From(StudySession session, string? bookTitle, DateTime now)
    {
        return new StudySessionDto(
            session.Id,
            session.Note,
            session.BookId,
            bookTitle,
            session.StartedAt,
            session.EndedAt,
            session.DurationSeconds(now));
    }
}

/// <summary>Статистика по завершённым занятиям.</summary>
public record SessionStatsDto(long PeriodSeconds, long TotalSeconds, long FinishedCount);

/// <summary>Данные для начала занятия.</summary>
public record StartSessionRequest(string? Note, int? BookId);
