using Microsoft.EntityFrameworkCore;
using StudyTracker.Api.Application;
using StudyTracker.Api.Domain;

namespace StudyTracker.Api.Infrastructure;

/// <summary>Хранилище записей плана в PostgreSQL через Entity Framework Core.</summary>
public class PlanRepository(StudyTrackerDbContext db) : IPlanRepository
{
    public async Task<PagedResult<PlanEntry>> GetPageAsync(
        DateOnly from,
        DateOnly to,
        PagedQuery query,
        CancellationToken cancellationToken)
    {
        var inPeriod = db.PlanEntries.Where(entry => entry.Date >= from && entry.Date <= to)
            .OrderBy(entry => entry.Date)
            .ThenBy(entry => entry.Id);
        var totalCount = await inPeriod.CountAsync(cancellationToken);
        var items = await inPeriod
            .Skip(query.Offset)
            .Take(query.PageSize)
            .AsNoTracking()
            .ToListAsync(cancellationToken);
        return new PagedResult<PlanEntry>(items, query.Page, query.PageSize, totalCount);
    }

    public Task<PlanEntry?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        return db.PlanEntries.FirstOrDefaultAsync(entry => entry.Id == id, cancellationToken);
    }

    public async Task AddAsync(PlanEntry entry, CancellationToken cancellationToken)
    {
        db.PlanEntries.Add(entry);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(PlanEntry entry, CancellationToken cancellationToken)
    {
        db.PlanEntries.Update(entry);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(PlanEntry entry, CancellationToken cancellationToken)
    {
        db.PlanEntries.Remove(entry);
        await db.SaveChangesAsync(cancellationToken);
    }
}
