using Microsoft.Extensions.Time.Testing;
using StudyTracker.Api.Application;
using StudyTracker.Api.Application.Contracts;
using StudyTracker.Api.Domain;
using StudyTracker.Api.Tests.Fakes;

namespace StudyTracker.Api.Tests;

public class StudySessionServiceTests
{
    private readonly FakeTimeProvider clock = new(new DateTime(2026, 12, 17, 10, 0, 0, DateTimeKind.Utc));
    private const int UserId = 1;

    private readonly InMemoryStore store = new();

    private StudySessionService CreateService(int userId = UserId)
    {
        return new StudySessionService(
            new InMemoryStudySessionRepository(store),
            new InMemoryBookRepository(store),
            clock,
            new FakeCurrentUser(userId));
    }

    [Fact]
    public async Task Start_CreatesActiveSession()
    {
        var service = CreateService();

        var session = await service.StartAsync(new StartSessionRequest("Математика", null), CancellationToken.None);

        Assert.Null(session.EndedAt);
        Assert.Equal(new DateTime(2026, 12, 17, 10, 0, 0, DateTimeKind.Utc), session.StartedAt);
        Assert.Equal("Математика", session.Note);
        Assert.NotNull(await service.GetActiveAsync(CancellationToken.None));
    }

    [Fact]
    public async Task Start_WithBook_SavesBookIdAndTitle()
    {
        store.Books.Add(new Book { Id = 1, UserId = UserId, Title = "Учебник", Author = "Иванов", FileName = "book.pdf", ContentType = "application/pdf", Size = 10 });
        var service = CreateService();

        var session = await service.StartAsync(new StartSessionRequest(null, 1), CancellationToken.None);

        Assert.Equal(1, session.BookId);
        Assert.Equal("Учебник", session.BookTitle);
    }

    [Fact]
    public async Task Start_WithUnknownBook_ThrowsValidation()
    {
        var service = CreateService();

        var error = await Assert.ThrowsAsync<ValidationException>(
            () => service.StartAsync(new StartSessionRequest(null, 99), CancellationToken.None));

        Assert.Contains("bookId", error.Errors.Keys);
    }

    [Fact]
    public async Task Start_WhenSessionIsActive_ThrowsConflict()
    {
        var service = CreateService();
        await service.StartAsync(new StartSessionRequest(null, null), CancellationToken.None);

        await Assert.ThrowsAsync<ConflictException>(
            () => service.StartAsync(new StartSessionRequest(null, null), CancellationToken.None));
    }

    [Fact]
    public async Task Start_SavesOwnerOfSession()
    {
        var service = CreateService();

        await service.StartAsync(new StartSessionRequest(null, null), CancellationToken.None);

        Assert.Equal(UserId, Assert.Single(store.Sessions).UserId);
    }

    [Fact]
    public async Task GetActive_ForAnotherUser_DoesNotSeeSession()
    {
        await CreateService().StartAsync(new StartSessionRequest(null, null), CancellationToken.None);

        Assert.Null(await CreateService(userId: 2).GetActiveAsync(CancellationToken.None));
    }

    [Fact]
    public async Task Finish_SessionOfAnotherUser_ThrowsNotFound()
    {
        var started = await CreateService().StartAsync(new StartSessionRequest(null, null), CancellationToken.None);

        await Assert.ThrowsAsync<NotFoundException>(
            () => CreateService(userId: 2).FinishAsync(started.Id, CancellationToken.None));
    }

    [Fact]
    public async Task Start_TrimsNote()
    {
        var service = CreateService();

        var session = await service.StartAsync(new StartSessionRequest("  Математика  ", null), CancellationToken.None);

        Assert.Equal("Математика", session.Note);
    }

    [Fact]
    public async Task Start_WithTooLongNote_ThrowsValidation()
    {
        var service = CreateService();

        var error = await Assert.ThrowsAsync<ValidationException>(
            () => service.StartAsync(new StartSessionRequest(new string('x', StudySession.MaxNoteLength + 1), null), CancellationToken.None));

        Assert.Contains("note", error.Errors.Keys);
    }

    [Fact]
    public async Task Finish_SetsEndTimeAndDuration()
    {
        var service = CreateService();
        var started = await service.StartAsync(new StartSessionRequest(null, null), CancellationToken.None);
        clock.Advance(TimeSpan.FromMinutes(25));

        var finished = await service.FinishAsync(started.Id, CancellationToken.None);

        Assert.Equal(finished.StartedAt.AddMinutes(25), finished.EndedAt);
        Assert.Equal(25 * 60, finished.DurationSeconds);
    }

    [Fact]
    public async Task Finish_UnknownSession_ThrowsNotFound()
    {
        var service = CreateService();

        await Assert.ThrowsAsync<NotFoundException>(
            () => service.FinishAsync(42, CancellationToken.None));
    }

    [Fact]
    public async Task Finish_Twice_ThrowsConflict()
    {
        var service = CreateService();
        var started = await service.StartAsync(new StartSessionRequest(null, null), CancellationToken.None);
        await service.FinishAsync(started.Id, CancellationToken.None);

        await Assert.ThrowsAsync<ConflictException>(
            () => service.FinishAsync(started.Id, CancellationToken.None));
    }

    [Theory]
    [InlineData(0, 10, "page")]
    [InlineData(1, 0, "pageSize")]
    [InlineData(1, 101, "pageSize")]
    public void PagedQuery_WithInvalidValues_ThrowsValidation(int page, int pageSize, string field)
    {
        var error = Assert.Throws<ValidationException>(() => PagedQuery.From(page, pageSize));

        Assert.Contains(field, error.Errors.Keys);
    }

    [Fact]
    public void GetPage_WithoutPaging_UsesDefaults()
    {
        var query = PagedQuery.From(null, null);

        Assert.Equal(new PagedQuery(1, 10), query);
    }

    [Fact]
    public async Task GetStats_ReturnsTotals()
    {
        var service = CreateService();
        // Завершённое занятие на 30 минут.
        var first = await service.StartAsync(new StartSessionRequest(null, null), CancellationToken.None);
        clock.Advance(TimeSpan.FromMinutes(30));
        await service.FinishAsync(first.Id, CancellationToken.None);
        // Незавершённое занятие в статистику не входит.
        await service.StartAsync(new StartSessionRequest(null, null), CancellationToken.None);

        var stats = await service.GetStatsAsync(clock.GetUtcNow().UtcDateTime.AddDays(-1), CancellationToken.None);

        Assert.Equal(30 * 60, stats.PeriodSeconds);
        Assert.Equal(30 * 60, stats.TotalSeconds);
        Assert.Equal(1, stats.FinishedCount);
    }

    [Fact]
    public async Task GetStats_WithoutStart_ThrowsValidation()
    {
        var service = CreateService();

        await Assert.ThrowsAsync<ValidationException>(
            () => service.GetStatsAsync(null, CancellationToken.None));
    }
}
