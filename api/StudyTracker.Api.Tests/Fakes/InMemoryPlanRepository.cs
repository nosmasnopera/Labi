using StudyTracker.Api.Application;
using StudyTracker.Api.Domain;

namespace StudyTracker.Api.Tests.Fakes;

/// <summary>Хранилище записей плана в памяти — заменяет базу данных в тестах.</summary>
public class InMemoryPlanRepository(InMemoryStore store) : IPlanRepository
{
    public Task<PagedResult<PlanEntry>> GetPageAsync(
        int userId,
        DateOnly from,
        DateOnly to,
        PagedQuery query,
        CancellationToken cancellationToken)
    {
        // Записи одного пользователя: как в базе данных, каждый запрос выбирает только их.
        var ordered = store.PlanEntries
            .Where(entry => entry.UserId == userId && entry.Date >= from && entry.Date <= to)
            .OrderBy(entry => entry.Date)
            .ThenBy(entry => entry.Id)
            .ToList();
        var items = ordered.Skip(query.Offset).Take(query.PageSize).ToList();
        return Task.FromResult(new PagedResult<PlanEntry>(items, query.Page, query.PageSize, ordered.Count));
    }

    public Task<PlanEntry?> GetByIdAsync(int userId, int id, CancellationToken cancellationToken)
    {
        return Task.FromResult(store.PlanEntries.FirstOrDefault(entry => entry.UserId == userId && entry.Id == id));
    }

    public Task AddAsync(PlanEntry entry, CancellationToken cancellationToken)
    {
        entry.Id = store.NextPlanEntryId++;
        store.PlanEntries.Add(entry);
        return Task.CompletedTask;
    }

    // Объект уже лежит в списке, поэтому менять в хранилище нечего.
    public Task UpdateAsync(PlanEntry entry, CancellationToken cancellationToken) => Task.CompletedTask;

    public Task DeleteAsync(PlanEntry entry, CancellationToken cancellationToken)
    {
        store.PlanEntries.Remove(entry);
        return Task.CompletedTask;
    }
}
