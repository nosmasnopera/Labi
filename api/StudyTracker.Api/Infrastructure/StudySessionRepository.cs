using Microsoft.EntityFrameworkCore;
using StudyTracker.Api.Application;
using StudyTracker.Api.Domain;

namespace StudyTracker.Api.Infrastructure;

/// <summary>Хранилище занятий в PostgreSQL через Entity Framework Core.</summary>
public class StudySessionRepository(StudyTrackerDbContext db) : IStudySessionRepository
{
    public async Task<PagedResult<StudySession>> GetPageAsync(PagedQuery query, CancellationToken cancellationToken)
    {
        var ordered = db.Sessions.OrderByDescending(session => session.StartedAt).ThenBy(session => session.Id);
        var totalCount = await ordered.CountAsync(cancellationToken);
        var items = await ordered
            .Skip(query.Offset)
            .Take(query.PageSize)
            .AsNoTracking()
            .ToListAsync(cancellationToken);
        return new PagedResult<StudySession>(items, query.Page, query.PageSize, totalCount);
    }

    public Task<StudySession?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        return db.Sessions.FirstOrDefaultAsync(session => session.Id == id, cancellationToken);
    }

    public Task<StudySession?> GetActiveAsync(CancellationToken cancellationToken)
    {
        return db.Sessions.AsNoTracking().FirstOrDefaultAsync(session => session.EndedAt == null, cancellationToken);
    }

    public async Task<SessionTotals> GetTotalsAsync(DateTime from, CancellationToken cancellationToken)
    {
        // Длительность не хранится в базе: для статистики достаточно времени начала и окончания занятий.
        var finished = await db.Sessions
            .Where(session => session.EndedAt != null)
            .Select(session => new { session.StartedAt, session.EndedAt })
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        long periodSeconds = 0, totalSeconds = 0;
        foreach (var session in finished)
        {
            var seconds = (long)(session.EndedAt!.Value - session.StartedAt).TotalSeconds;
            if (session.StartedAt >= from) periodSeconds += seconds;
            totalSeconds += seconds;
        }
        return new SessionTotals(periodSeconds, totalSeconds, finished.Count);
    }

    public async Task AddAsync(StudySession session, CancellationToken cancellationToken)
    {
        db.Sessions.Add(session);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(StudySession session, CancellationToken cancellationToken)
    {
        db.Sessions.Update(session);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(StudySession session, CancellationToken cancellationToken)
    {
        db.Sessions.Remove(session);
        await db.SaveChangesAsync(cancellationToken);
    }
}
