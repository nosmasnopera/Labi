using StudyTracker.Api.Application;
using StudyTracker.Api.Domain;

namespace StudyTracker.Api.Infrastructure;

/// <summary>Заглушка хранилища записей плана: данные держатся в памяти приложения.</summary>
public class InMemoryPlanRepository(InMemoryStore store) : IPlanRepository
{
    public Task<PagedResult<PlanEntry>> GetPageAsync(DateOnly from, DateOnly to, PagedQuery query, CancellationToken cancellationToken)
    {
        var ordered = store.PlanEntries
            .Where(entry => entry.Date >= from && entry.Date <= to)
            .OrderBy(entry => entry.Date)
            .ThenBy(entry => entry.Id)
            .ToList();
        var items = ordered.Skip(query.Offset).Take(query.PageSize).ToList();
        return Task.FromResult(new PagedResult<PlanEntry>(items, query.Page, query.PageSize, ordered.Count));
    }

    public Task<PlanEntry?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        return Task.FromResult(store.PlanEntries.FirstOrDefault(entry => entry.Id == id));
    }

    public Task AddAsync(PlanEntry entry, CancellationToken cancellationToken)
    {
        entry.Id = store.NextPlanEntryId++;
        store.PlanEntries.Add(entry);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(PlanEntry entry, CancellationToken cancellationToken) => Task.CompletedTask;

    public Task DeleteAsync(PlanEntry entry, CancellationToken cancellationToken)
    {
        store.PlanEntries.Remove(entry);
        return Task.CompletedTask;
    }
}
