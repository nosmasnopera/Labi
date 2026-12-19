using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using StudyTracker.Api.Application;
using StudyTracker.Api.Application.Contracts;
using StudyTracker.Api.Controllers;
using StudyTracker.Api.Domain;
using StudyTracker.Api.Tests.Fakes;

namespace StudyTracker.Api.Tests.Controllers;

/// <summary>Методы контроллера плана: коды ответов и данные.</summary>
public class PlanControllerTests
{
    private static readonly DateOnly Day = new(2026, 12, 17);

    private PlanController CreateController() =>
        new(new PlanService(new InMemoryPlanRepository(new InMemoryStore()), new FakeCurrentUser(1)));

    // Добавляет запись и возвращает её из ответа контроллера.
    private static async Task<PlanEntryDto> AddAsync(PlanController controller, DateOnly date, string text)
    {
        var result = await controller.Create(new CreatePlanEntryRequest(date, text), CancellationToken.None);
        return Assert.IsType<PlanEntryDto>(Assert.IsType<CreatedAtActionResult>(result.Result).Value);
    }

    [Fact]
    public async Task Create_Returns201AndSavesEntry()
    {
        var controller = CreateController();

        var result = await controller.Create(new CreatePlanEntryRequest(Day, "Глава 3"), CancellationToken.None);

        var created = Assert.IsType<CreatedAtActionResult>(result.Result);
        Assert.Equal(StatusCodes.Status201Created, created.StatusCode);
        Assert.Equal(nameof(PlanController.Get), created.ActionName);
        Assert.Equal(1, created.RouteValues?["id"]);
        var entry = Assert.IsType<PlanEntryDto>(created.Value);
        Assert.Equal(Day, entry.Date);
        Assert.Equal("Глава 3", entry.Text);
    }

    [Fact]
    public async Task Create_WithoutDate_ReturnsFieldError()
    {
        var controller = CreateController();

        var error = await Assert.ThrowsAsync<ValidationException>(
            () => controller.Create(new CreatePlanEntryRequest(null, "Глава 3"), CancellationToken.None));

        Assert.Contains("date", error.Errors.Keys);
    }

    [Fact]
    public async Task Create_WithEmptyText_ReturnsFieldError()
    {
        var controller = CreateController();

        var error = await Assert.ThrowsAsync<ValidationException>(
            () => controller.Create(new CreatePlanEntryRequest(Day, "  "), CancellationToken.None));

        Assert.Contains("text", error.Errors.Keys);
    }

    [Fact]
    public async Task GetList_ReturnsEntriesOfPeriod()
    {
        var controller = CreateController();
        await AddAsync(controller, Day, "Глава 3");
        await AddAsync(controller, Day.AddDays(10), "Глава 4");

        var page = await controller.GetList(Day, Day, page: 1, pageSize: 10, CancellationToken.None);

        Assert.Equal(1, page.TotalCount);
        Assert.Equal("Глава 3", Assert.Single(page.Items).Text);
    }

    [Fact]
    public async Task GetList_WithReversedPeriod_ReturnsFieldError()
    {
        var controller = CreateController();

        var error = await Assert.ThrowsAsync<ValidationException>(
            () => controller.GetList(Day, Day.AddDays(-1), page: 1, pageSize: 10, CancellationToken.None));

        Assert.Contains("to", error.Errors.Keys);
    }

    [Fact]
    public async Task Update_ChangesText()
    {
        var controller = CreateController();
        var entry = await AddAsync(controller, Day, "Глава 3");

        var updated = await controller.Update(entry.Id, new UpdatePlanEntryRequest("Главы 3 и 4"), CancellationToken.None);

        Assert.Equal(entry.Id, updated.Id);
        Assert.Equal("Главы 3 и 4", updated.Text);
    }

    [Fact]
    public async Task Update_OfUnknownEntry_ThrowsNotFound()
    {
        var controller = CreateController();

        await Assert.ThrowsAsync<NotFoundException>(
            () => controller.Update(42, new UpdatePlanEntryRequest("Глава 3"), CancellationToken.None));
    }

    [Fact]
    public async Task Delete_RemovesEntryAndReturns204()
    {
        var controller = CreateController();
        var entry = await AddAsync(controller, Day, "Глава 3");

        var result = await controller.Delete(entry.Id, CancellationToken.None);

        Assert.IsType<NoContentResult>(result);
        await Assert.ThrowsAsync<NotFoundException>(() => controller.Get(entry.Id, CancellationToken.None));
    }

    [Fact]
    public async Task Delete_OfUnknownEntry_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => CreateController().Delete(42, CancellationToken.None));
    }
}
