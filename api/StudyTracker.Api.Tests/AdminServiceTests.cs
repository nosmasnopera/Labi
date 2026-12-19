using StudyTracker.Api.Application;
using StudyTracker.Api.Tests.Fakes;

namespace StudyTracker.Api.Tests;

/// <summary>Сценарии администратора.</summary>
public class AdminServiceTests
{
    private static readonly DateTime Now = new(2026, 12, 17, 10, 0, 0, DateTimeKind.Utc);

    // В демонстрационных данных у пользователя demo шесть завершённых занятий: 45 + 30 + 60 + 40 + 90 + 25 минут.
    private readonly InMemoryStore store = InMemoryStore.WithDemoData(Now);

    private AdminService CreateService() =>
        new(new InMemoryUserRepository(store), new InMemoryStudySessionRepository(store));

    [Fact]
    public async Task GetUsers_ReturnsAllUsersWithTotals()
    {
        var users = await CreateService().GetUsersAsync(CancellationToken.None);

        Assert.Equal(["demo", "admin"], users.Select(user => user.Login));
        Assert.Equal(290 * 60, users[0].TotalSeconds);
        Assert.Equal(6, users[0].FinishedCount);
        Assert.Equal(0, users[1].TotalSeconds);
        Assert.Equal(0, users[1].FinishedCount);
    }
}
