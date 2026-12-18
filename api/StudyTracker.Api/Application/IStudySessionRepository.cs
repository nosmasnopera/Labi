using StudyTracker.Api.Domain;

namespace StudyTracker.Api.Application;

/// <summary>Хранилище занятий.</summary>
public interface IStudySessionRepository
{
    /// <summary>Одна страница истории занятий: новые наверху.</summary>
    Task<PagedResult<StudySession>> GetPageAsync(PagedQuery query, CancellationToken cancellationToken);

    Task<StudySession?> GetByIdAsync(int id, CancellationToken cancellationToken);

    /// <summary>Незавершённое занятие. Одновременно может идти только одно.</summary>
    Task<StudySession?> GetActiveAsync(CancellationToken cancellationToken);

    /// <summary>Суммарная длительность завершённых занятий.</summary>
    Task<SessionTotals> GetTotalsAsync(DateTime from, CancellationToken cancellationToken);

    Task AddAsync(StudySession session, CancellationToken cancellationToken);

    Task UpdateAsync(StudySession session, CancellationToken cancellationToken);

    Task DeleteAsync(StudySession session, CancellationToken cancellationToken);
}

/// <summary>Суммарная длительность завершённых занятий.</summary>
/// <param name="PeriodSeconds">Сколько секунд длились занятия, начавшиеся не раньше указанного момента.</param>
/// <param name="TotalSeconds">Сколько секунд длились все занятия.</param>
/// <param name="FinishedCount">Сколько занятий завершено.</param>
public record SessionTotals(long PeriodSeconds, long TotalSeconds, long FinishedCount);
