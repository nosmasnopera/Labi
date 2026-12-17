using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Time.Testing;
using StudyTracker.Api.Application;
using StudyTracker.Api.Application.Contracts;
using StudyTracker.Api.Controllers;
using StudyTracker.Api.Domain;
using StudyTracker.Api.Tests.Fakes;

namespace StudyTracker.Api.Tests.Controllers;

/// <summary>Методы контроллера занятий: коды ответов и данные.</summary>
public class StudySessionsControllerTests
{
    private readonly FakeTimeProvider clock = new(new DateTime(2026, 12, 17, 10, 0, 0, DateTimeKind.Utc));
    private readonly InMemoryStore store = new();

    private StudySessionsController CreateController()
    {
        return new StudySessionsController(
            new StudySessionService(
                new InMemoryStudySessionRepository(store),
                new InMemoryBookRepository(store),
                clock,
                new FakeCurrentUser(1)));
    }

    // Начинает занятие и возвращает его из ответа контроллера.
    private static async Task<StudySessionDto> StartAsync(StudySessionsController controller, string note)
    {
        var result = await controller.Create(new StartSessionRequest(note, null), CancellationToken.None);
        return Assert.IsType<StudySessionDto>(Assert.IsType<CreatedAtActionResult>(result.Result).Value);
    }

    [Fact]
    public async Task Create_Returns201WithNewSession()
    {
        var controller = CreateController();

        var result = await controller.Create(new StartSessionRequest("Математика", null), CancellationToken.None);

        var created = Assert.IsType<CreatedAtActionResult>(result.Result);
        Assert.Equal(StatusCodes.Status201Created, created.StatusCode);
        // По этим сведениям формируется заголовок Location — адрес нового занятия.
        Assert.Equal(nameof(StudySessionsController.Get), created.ActionName);
        Assert.Equal(1, created.RouteValues?["id"]);
        var session = Assert.IsType<StudySessionDto>(created.Value);
        Assert.Equal("Математика", session.Note);
        Assert.Null(session.EndedAt);
    }

    [Fact]
    public async Task Create_WithUnknownBook_ReturnsFieldError()
    {
        var controller = CreateController();

        var error = await Assert.ThrowsAsync<ValidationException>(
            () => controller.Create(new StartSessionRequest(null, 42), CancellationToken.None));

        Assert.Contains("bookId", error.Errors.Keys);
    }

    [Fact]
    public async Task Create_WhenSessionIsRunning_ThrowsConflict()
    {
        var controller = CreateController();
        await StartAsync(controller, "Математика");

        await Assert.ThrowsAsync<ConflictException>(
            () => controller.Create(new StartSessionRequest("Физика", null), CancellationToken.None));
    }

    [Fact]
    public async Task GetActive_WithoutRunningSession_Returns204()
    {
        var result = await CreateController().GetActive(CancellationToken.None);

        Assert.IsType<NoContentResult>(result.Result);
    }

    [Fact]
    public async Task GetActive_WithRunningSession_Returns200AndSession()
    {
        var controller = CreateController();
        await StartAsync(controller, "Математика");

        var result = await controller.GetActive(CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(StatusCodes.Status200OK, ok.StatusCode);
        Assert.Equal("Математика", Assert.IsType<StudySessionDto>(ok.Value).Note);
    }

    [Fact]
    public async Task Update_SetsEndTime()
    {
        var controller = CreateController();
        var started = await StartAsync(controller, "Математика");
        clock.Advance(TimeSpan.FromMinutes(45));

        var finished = await controller.Update(started.Id, CancellationToken.None);

        Assert.Equal(clock.GetUtcNow().UtcDateTime, finished.EndedAt);
        Assert.Equal(45 * 60, finished.DurationSeconds);
    }

    [Fact]
    public async Task Update_OfUnknownSession_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => CreateController().Update(42, CancellationToken.None));
    }

    [Fact]
    public async Task Update_OfFinishedSession_ThrowsConflict()
    {
        var controller = CreateController();
        var started = await StartAsync(controller, "Математика");
        await controller.Update(started.Id, CancellationToken.None);

        await Assert.ThrowsAsync<ConflictException>(() => controller.Update(started.Id, CancellationToken.None));
    }

    [Fact]
    public async Task Delete_RemovesSessionAndReturns204()
    {
        var controller = CreateController();
        var started = await StartAsync(controller, "Математика");

        var result = await controller.Delete(started.Id, CancellationToken.None);

        Assert.IsType<NoContentResult>(result);
        Assert.Empty(store.Sessions);
    }

    [Fact]
    public async Task Delete_OfUnknownSession_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => CreateController().Delete(42, CancellationToken.None));
    }

    [Fact]
    public async Task GetList_WithInvalidPage_ThrowsValidation()
    {
        var error = await Assert.ThrowsAsync<ValidationException>(
            () => CreateController().GetList(page: 0, pageSize: 10, CancellationToken.None));

        Assert.Contains("page", error.Errors.Keys);
    }

    [Fact]
    public async Task GetStats_ReturnsSecondsOfFinishedSessions()
    {
        var controller = CreateController();
        var started = await StartAsync(controller, "Математика");
        clock.Advance(TimeSpan.FromMinutes(45));
        await controller.Update(started.Id, CancellationToken.None);

        var stats = await controller.GetStats(new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero), CancellationToken.None);

        Assert.Equal(45 * 60, stats.PeriodSeconds);
        Assert.Equal(45 * 60, stats.TotalSeconds);
        Assert.Equal(1, stats.FinishedCount);
    }

    [Fact]
    public async Task GetStats_WithoutStartOfPeriod_ThrowsValidation()
    {
        var error = await Assert.ThrowsAsync<ValidationException>(
            () => CreateController().GetStats(from: null, CancellationToken.None));

        Assert.Contains("from", error.Errors.Keys);
    }
}
