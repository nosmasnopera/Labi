using StudyTracker.Api.Domain;

namespace StudyTracker.Api.Application;

/// <summary>Хранилище занятий.</summary>
public interface IStudySessionRepository
{
    /// <summary>Одна страница истории занятий пользователя: новые наверху.</summary>
    Task<PagedResult<StudySession>> GetPageAsync(int userId, PagedQuery query, CancellationToken cancellationToken);

    Task<StudySession?> GetByIdAsync(int userId, int id, CancellationToken cancellationToken);

    /// <summary>Незавершённое занятие пользователя. Одновременно может идти только одно.</summary>
    Task<StudySession?> GetActiveAsync(int userId, CancellationToken cancellationToken);

    /// <summary>Суммарная длительность завершённых занятий пользователя.</summary>
    Task<SessionTotals> GetTotalsAsync(int userId, DateTime from, CancellationToken cancellationToken);

    /// <summary>Суммарная длительность завершённых занятий — по каждому пользователю.</summary>
    Task<IReadOnlyDictionary<int, UserTotals>> GetTotalsByUserAsync(CancellationToken cancellationToken);

    Task AddAsync(StudySession session, CancellationToken cancellationToken);

    Task UpdateAsync(StudySession session, CancellationToken cancellationToken);

    Task DeleteAsync(StudySession session, CancellationToken cancellationToken);
}

/// <summary>Суммарная длительность завершённых занятий.</summary>
/// <param name="PeriodSeconds">Сколько секунд длились занятия, начавшиеся не раньше указанного момента.</param>
/// <param name="TotalSeconds">Сколько секунд длились все занятия.</param>
/// <param name="FinishedCount">Сколько занятий завершено.</param>
public record SessionTotals(long PeriodSeconds, long TotalSeconds, long FinishedCount);

/// <summary>Сколько времени занимался пользователь: для списка пользователей.</summary>
/// <param name="TotalSeconds">Суммарная длительность завершённых занятий.</param>
/// <param name="FinishedCount">Сколько занятий завершено.</param>
public record UserTotals(long TotalSeconds, int FinishedCount);
