using StudyTracker.Api.Domain;

namespace StudyTracker.Api.Application;

/// <summary>Хранилище записей плана.</summary>
public interface IPlanRepository
{
    /// <summary>Одна страница записей пользователя за период.</summary>
    Task<PagedResult<PlanEntry>> GetPageAsync(
        int userId,
        DateOnly from,
        DateOnly to,
        PagedQuery query,
        CancellationToken cancellationToken);

    Task<PlanEntry?> GetByIdAsync(int userId, int id, CancellationToken cancellationToken);

    Task AddAsync(PlanEntry entry, CancellationToken cancellationToken);

    Task UpdateAsync(PlanEntry entry, CancellationToken cancellationToken);

    Task DeleteAsync(PlanEntry entry, CancellationToken cancellationToken);
}
