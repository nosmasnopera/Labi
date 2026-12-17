using StudyTracker.Api.Application;
using StudyTracker.Api.Application.Contracts;
using StudyTracker.Api.Domain;
using StudyTracker.Api.Tests.Fakes;

namespace StudyTracker.Api.Tests;

public class PlanServiceTests
{
    private readonly InMemoryStore store = new();

    private PlanService CreateService(int userId = 1) =>
        new(new InMemoryPlanRepository(store), new FakeCurrentUser(userId));

    private static readonly DateOnly December = new(2026, 12, 1);

    [Fact]
    public async Task Create_SavesEntry()
    {
        var service = CreateService();

        var entry = await service.CreateAsync(new CreatePlanEntryRequest(new DateOnly(2026, 12, 17), "Глава 3"), CancellationToken.None);

        Assert.Equal(new DateOnly(2026, 12, 17), entry.Date);
        Assert.Equal("Глава 3", entry.Text);
    }

    [Fact]
    public async Task Create_SavesOwnerOfEntry()
    {
        var service = CreateService();

        await service.CreateAsync(new CreatePlanEntryRequest(December, "Глава 3"), CancellationToken.None);

        Assert.Equal(1, Assert.Single(store.PlanEntries).UserId);
    }

    [Fact]
    public async Task Update_EntryOfAnotherUser_ThrowsNotFound()
    {
        var service = CreateService();
        var entry = await service.CreateAsync(new CreatePlanEntryRequest(December, "Глава 3"), CancellationToken.None);

        await Assert.ThrowsAsync<NotFoundException>(
            () => CreateService(userId: 2).UpdateAsync(entry.Id, "Новый текст", CancellationToken.None));
    }

    [Fact]
    public async Task Create_WithoutDate_ThrowsValidation()
    {
        var service = CreateService();

        var error = await Assert.ThrowsAsync<ValidationException>(
            () => service.CreateAsync(new CreatePlanEntryRequest(null, "Глава 3"), CancellationToken.None));

        Assert.Contains("date", error.Errors.Keys);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public async Task Create_WithEmptyText_ThrowsValidation(string? text)
    {
        var service = CreateService();

        var error = await Assert.ThrowsAsync<ValidationException>(
            () => service.CreateAsync(new CreatePlanEntryRequest(December, text), CancellationToken.None));

        Assert.Contains("text", error.Errors.Keys);
    }

    [Theory]
    [InlineData(null, null, new[] { "from", "to" })]
    [InlineData("2026-12-31", "2026-12-01", new[] { "to" })]
    public async Task GetPage_WithInvalidRange_ThrowsValidation(string? from, string? to, string[] expectedFields)
    {
        var service = CreateService();

        var error = await Assert.ThrowsAsync<ValidationException>(() => service.GetPageAsync(
            from is null ? null : DateOnly.Parse(from),
            to is null ? null : DateOnly.Parse(to),
            PagedQuery.From(1, 10),
            CancellationToken.None));

        Assert.Equal(expectedFields, error.Errors.Keys.Order());
    }

    [Fact]
    public async Task GetPage_ReturnsOnlyEntriesOfRange()
    {
        var service = CreateService();
        await service.CreateAsync(new CreatePlanEntryRequest(new DateOnly(2026, 12, 17), "В декабре"), CancellationToken.None);
        await service.CreateAsync(new CreatePlanEntryRequest(new DateOnly(2027, 1, 5), "В январе"), CancellationToken.None);

        var page = await service.GetPageAsync(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31), PagedQuery.From(1, 10), CancellationToken.None);

        Assert.Equal(new[] { "В декабре" }, page.Items.Select(entry => entry.Text).ToList());
    }

    [Fact]
    public async Task Update_ChangesText()
    {
        var service = CreateService();
        var entry = await service.CreateAsync(new CreatePlanEntryRequest(December, "Старый текст"), CancellationToken.None);

        var updated = await service.UpdateAsync(entry.Id, "Новый текст", CancellationToken.None);

        Assert.Equal("Новый текст", updated.Text);
    }

    [Fact]
    public async Task Update_UnknownEntry_ThrowsNotFound()
    {
        var service = CreateService();

        await Assert.ThrowsAsync<NotFoundException>(
            () => service.UpdateAsync(42, "Новый текст", CancellationToken.None));
    }

    [Fact]
    public async Task Remove_DeletesEntry()
    {
        var service = CreateService();
        var entry = await service.CreateAsync(new CreatePlanEntryRequest(December, "Глава 3"), CancellationToken.None);

        await service.RemoveAsync(entry.Id, CancellationToken.None);

        await Assert.ThrowsAsync<NotFoundException>(() => service.GetAsync(entry.Id, CancellationToken.None));
    }
}
