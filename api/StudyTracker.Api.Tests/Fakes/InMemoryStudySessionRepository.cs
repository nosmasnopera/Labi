using StudyTracker.Api.Application;
using StudyTracker.Api.Domain;

namespace StudyTracker.Api.Tests.Fakes;

/// <summary>Хранилище занятий в памяти — заменяет базу данных в тестах.</summary>
public class InMemoryStudySessionRepository(InMemoryStore store) : IStudySessionRepository
{
    // Занятия одного пользователя: как в базе данных, каждый запрос выбирает только их.
    private IEnumerable<StudySession> OfUser(int userId) => store.Sessions.Where(session => session.UserId == userId);

    public Task<PagedResult<StudySession>> GetPageAsync(int userId, PagedQuery query, CancellationToken cancellationToken)
    {
        var ordered = OfUser(userId).OrderByDescending(session => session.StartedAt).ThenBy(session => session.Id).ToList();
        var items = ordered.Skip(query.Offset).Take(query.PageSize).ToList();
        return Task.FromResult(new PagedResult<StudySession>(items, query.Page, query.PageSize, ordered.Count));
    }

    public Task<StudySession?> GetByIdAsync(int userId, int id, CancellationToken cancellationToken)
    {
        return Task.FromResult(OfUser(userId).FirstOrDefault(session => session.Id == id));
    }

    public Task<StudySession?> GetActiveAsync(int userId, CancellationToken cancellationToken)
    {
        return Task.FromResult(OfUser(userId).FirstOrDefault(session => session.IsActive));
    }

    public Task<SessionTotals> GetTotalsAsync(int userId, DateTime from, CancellationToken cancellationToken)
    {
        var finished = OfUser(userId).Where(session => session.EndedAt is not null).ToList();
        var totals = new SessionTotals(
            finished.Where(session => session.StartedAt >= from).Sum(session => session.DurationSeconds(from)),
            finished.Sum(session => session.DurationSeconds(from)),
            finished.Count);
        return Task.FromResult(totals);
    }

    public Task<IReadOnlyDictionary<int, UserTotals>> GetTotalsByUserAsync(CancellationToken cancellationToken)
    {
        IReadOnlyDictionary<int, UserTotals> totals = store.Sessions
            .Where(session => session.EndedAt is not null)
            .GroupBy(session => session.UserId)
            .ToDictionary(
                group => group.Key,
                group => new UserTotals(group.Sum(session => session.DurationSeconds(DateTime.UtcNow)), group.Count()));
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
