using Microsoft.EntityFrameworkCore;
using StudyTracker.Api.Application;
using StudyTracker.Api.Domain;

namespace StudyTracker.Api.Infrastructure;

/// <summary>Хранилище занятий в PostgreSQL через Entity Framework Core.</summary>
public class StudySessionRepository(StudyTrackerDbContext db) : IStudySessionRepository
{
    // Занятия одного пользователя: чужие занятия в запросы не попадают.
    private IQueryable<StudySession> OfUser(int userId) => db.Sessions.Where(session => session.UserId == userId);

    public async Task<PagedResult<StudySession>> GetPageAsync(
        int userId,
        PagedQuery query,
        CancellationToken cancellationToken)
    {
        var ordered = OfUser(userId).OrderByDescending(session => session.StartedAt).ThenBy(session => session.Id);
        var totalCount = await ordered.CountAsync(cancellationToken);
        var items = await ordered
            .Skip(query.Offset)
            .Take(query.PageSize)
            .AsNoTracking()
            .ToListAsync(cancellationToken);
        return new PagedResult<StudySession>(items, query.Page, query.PageSize, totalCount);
    }

    public Task<StudySession?> GetByIdAsync(int userId, int id, CancellationToken cancellationToken)
    {
        return OfUser(userId).FirstOrDefaultAsync(session => session.Id == id, cancellationToken);
    }

    public Task<StudySession?> GetActiveAsync(int userId, CancellationToken cancellationToken)
    {
        return OfUser(userId).AsNoTracking().FirstOrDefaultAsync(session => session.EndedAt == null, cancellationToken);
    }

    public async Task<SessionTotals> GetTotalsAsync(int userId, DateTime from, CancellationToken cancellationToken)
    {
        // Длительность не хранится в базе: для статистики достаточно времени начала и окончания занятий.
        var finished = await OfUser(userId)
            .Where(session => session.EndedAt != null)
            .Select(session => new { session.StartedAt, session.EndedAt })
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        long periodSeconds = 0, totalSeconds = 0;
        foreach (var session in finished)
        {
            var seconds = Seconds(session.StartedAt, session.EndedAt!.Value);
            if (session.StartedAt >= from) periodSeconds += seconds;
            totalSeconds += seconds;
        }
        return new SessionTotals(periodSeconds, totalSeconds, finished.Count);
    }

    public async Task<IReadOnlyDictionary<int, UserTotals>> GetTotalsByUserAsync(CancellationToken cancellationToken)
    {
        var finished = await db.Sessions
            .Where(session => session.EndedAt != null)
            .Select(session => new { session.UserId, session.StartedAt, session.EndedAt })
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        var totals = new Dictionary<int, UserTotals>();
        foreach (var session in finished)
        {
            var previous = totals.GetValueOrDefault(session.UserId) ?? new UserTotals(0, 0);
            totals[session.UserId] = new UserTotals(
                previous.TotalSeconds + Seconds(session.StartedAt, session.EndedAt!.Value),
                previous.FinishedCount + 1);
        }
        return totals;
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

    private static long Seconds(DateTime startedAt, DateTime endedAt) => (long)(endedAt - startedAt).TotalSeconds;
}
