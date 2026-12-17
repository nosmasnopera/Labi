using StudyTracker.Api.Application;
using StudyTracker.Api.Domain;

namespace StudyTracker.Api.Infrastructure;

/// <summary>Заглушка хранилища занятий: данные держатся в памяти приложения.</summary>
public class InMemoryStudySessionRepository(InMemoryStore store) : IStudySessionRepository
{
    public Task<PagedResult<StudySession>> GetPageAsync(PagedQuery query, CancellationToken cancellationToken)
    {
        var ordered = store.Sessions.OrderByDescending(session => session.StartedAt).ToList();
        var items = ordered.Skip(query.Offset).Take(query.PageSize).ToList();
        return Task.FromResult(new PagedResult<StudySession>(items, query.Page, query.PageSize, ordered.Count));
    }

    public Task<StudySession?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        return Task.FromResult(store.Sessions.FirstOrDefault(session => session.Id == id));
    }

    public Task<StudySession?> GetActiveAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(store.Sessions.FirstOrDefault(session => session.IsActive));
    }

    public Task<SessionTotals> GetTotalsAsync(DateTime from, CancellationToken cancellationToken)
    {
        var finished = store.Sessions.Where(session => session.EndedAt is not null).ToList();
        var totals = new SessionTotals(
            finished.Where(session => session.StartedAt >= from).Sum(session => session.DurationSeconds(from)),
            finished.Sum(session => session.DurationSeconds(from)),
            finished.Count);
        return Task.FromResult(totals);
    }

    public Task AddAsync(StudySession session, CancellationToken cancellationToken)
    {
        session.Id = store.NextSessionId++;
        store.Sessions.Add(session);
        return Task.CompletedTask;
    }

    // Объект уже лежит в списке, поэтому менять в хранилище нечего.
    public Task UpdateAsync(StudySession session, CancellationToken cancellationToken) => Task.CompletedTask;

    public Task DeleteAsync(StudySession session, CancellationToken cancellationToken)
    {
        store.Sessions.Remove(session);
        return Task.CompletedTask;
    }
}
