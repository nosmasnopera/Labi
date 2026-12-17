using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudyTracker.Api.Application;
using StudyTracker.Api.Application.Contracts;
using StudyTracker.Api.Domain;

namespace StudyTracker.Api.Controllers;

/// <summary>План: записи о том, что планируется изучить в определённый день.</summary>
[Authorize]
[ApiController]
[Route("api/plan")]
public class PlanController(PlanService plan) : ControllerBase
{
    /// <summary>Записи за период постранично.</summary>
    [HttpGet]
    public Task<PagedResult<PlanEntryDto>> GetList(
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        [FromQuery] int? page,
        [FromQuery] int? pageSize,
        CancellationToken cancellationToken)
    {
        return plan.GetPageAsync(from, to, PagedQuery.From(page, pageSize), cancellationToken);
    }

    /// <summary>Одна запись.</summary>
    [HttpGet("{id:int}")]
    public Task<PlanEntryDto> Get(int id, CancellationToken cancellationToken)
    {
        return plan.GetAsync(id, cancellationToken);
    }

    /// <summary>Добавить запись на день.</summary>
    [HttpPost]
    public async Task<ActionResult<PlanEntryDto>> Create(
        [FromBody] CreatePlanEntryRequest request,
        CancellationToken cancellationToken)
    {
        var entry = await plan.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = entry.Id }, entry);
    }

    /// <summary>Изменить текст записи.</summary>
    [HttpPut("{id:int}")]
    public Task<PlanEntryDto> Update(int id, [FromBody] UpdatePlanEntryRequest request, CancellationToken cancellationToken)
    {
        return plan.UpdateAsync(id, request.Text, cancellationToken);
    }

    /// <summary>Удалить запись.</summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await plan.RemoveAsync(id, cancellationToken);
        return NoContent();
    }
}
