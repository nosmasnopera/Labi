using StudyTracker.Api.Application.Contracts;

namespace StudyTracker.Api.Application;

/// <summary>Сценарии администратора.</summary>
public class AdminService(IUserRepository users, IStudySessionRepository sessions)
{
    /// <summary>Все пользователи со статистикой занятий.</summary>
    public async Task<IReadOnlyList<UserSummaryDto>> GetUsersAsync(CancellationToken cancellationToken)
    {
        var totals = await sessions.GetTotalsByUserAsync(cancellationToken);
        var all = await users.GetAllAsync(cancellationToken);

        return all
            .Select(user =>
            {
                var total = totals.GetValueOrDefault(user.Id) ?? new UserTotals(0, 0);
                return new UserSummaryDto(
                    user.Id, user.Login, user.Role.Name, user.CreatedAt, total.TotalSeconds, total.FinishedCount);
            })
            .ToList();
    }
}
