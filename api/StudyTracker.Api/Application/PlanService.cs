using StudyTracker.Api.Application.Contracts;
using StudyTracker.Api.Domain;

namespace StudyTracker.Api.Application;

/// <summary>Сценарии работы с планом: записи на дни месяца.</summary>
public class PlanService(IPlanRepository plan, ICurrentUser user)
{
    /// <summary>Записи пользователя за период — одна страница.</summary>
    public async Task<PagedResult<PlanEntryDto>> GetPageAsync(
        DateOnly? from,
        DateOnly? to,
        PagedQuery query,
        CancellationToken cancellationToken)
    {
        var errors = new FieldErrors();
        if (from is null) errors.Add("from", "Укажите начало периода");
        if (to is null) errors.Add("to", "Укажите конец периода");
        errors.ThrowIfAny();
        if (from > to) throw new ValidationException("to", "Конец периода не может быть раньше начала");

        var page = await plan.GetPageAsync(user.Id, from!.Value, to!.Value, query, cancellationToken);
        return new PagedResult<PlanEntryDto>(page.Items.Select(PlanEntryDto.From).ToList(), page.Page, page.PageSize, page.TotalCount);
    }

    /// <summary>Одна запись пользователя по идентификатору.</summary>
    public async Task<PlanEntryDto> GetAsync(int id, CancellationToken cancellationToken)
    {
        return PlanEntryDto.From(await FindAsync(id, cancellationToken));
    }

    /// <summary>Добавить запись на день.</summary>
    public async Task<PlanEntryDto> CreateAsync(CreatePlanEntryRequest request, CancellationToken cancellationToken)
    {
        if (request.Date is null) throw new ValidationException("date", "Укажите день");

        var entry = PlanEntry.Create(request.Date.Value, request.Text);
        entry.UserId = user.Id;
        await plan.AddAsync(entry, cancellationToken);
        return PlanEntryDto.From(entry);
    }

    /// <summary>Изменить текст записи.</summary>
    public async Task<PlanEntryDto> UpdateAsync(int id, string? text, CancellationToken cancellationToken)
    {
        var entry = await FindAsync(id, cancellationToken);
        entry.ChangeText(text);
        await plan.UpdateAsync(entry, cancellationToken);
        return PlanEntryDto.From(entry);
    }

    /// <summary>Удалить запись.</summary>
    public async Task RemoveAsync(int id, CancellationToken cancellationToken)
    {
        var entry = await FindAsync(id, cancellationToken);
        await plan.DeleteAsync(entry, cancellationToken);
    }

    // Запись ищется только среди записей пользователя: чужие записи для него не существуют.
    private async Task<PlanEntry> FindAsync(int id, CancellationToken cancellationToken)
    {
        return await plan.GetByIdAsync(user.Id, id, cancellationToken)
            ?? throw new NotFoundException($"Запись плана #{id} не найдена");
    }
}
