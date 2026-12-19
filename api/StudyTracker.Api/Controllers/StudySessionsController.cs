using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudyTracker.Api.Application;
using StudyTracker.Api.Application.Contracts;
using StudyTracker.Api.Domain;

namespace StudyTracker.Api.Controllers;

/// <summary>Занятия: таймер учёбы, история и статистика.</summary>
[Authorize]
[ApiController]
[Route("api/sessions")]
public class StudySessionsController(StudySessionService sessions) : ControllerBase
{
    /// <summary>История занятий постранично.</summary>
    [HttpGet]
    public Task<PagedResult<StudySessionDto>> GetList(
        [FromQuery] int? page,
        [FromQuery] int? pageSize,
        CancellationToken cancellationToken)
    {
        return sessions.GetPageAsync(PagedQuery.From(page, pageSize), cancellationToken);
    }

    /// <summary>Статистика по завершённым занятиям с указанного момента времени.</summary>
    [HttpGet("stats")]
    public Task<SessionStatsDto> GetStats([FromQuery] DateTimeOffset? from, CancellationToken cancellationToken)
    {
        return sessions.GetStatsAsync(from, cancellationToken);
    }

    /// <summary>Незавершённое занятие. Если занятия не идёт, ответ 204.</summary>
    [HttpGet("active")]
    public async Task<ActionResult<StudySessionDto>> GetActive(CancellationToken cancellationToken)
    {
        var session = await sessions.GetActiveAsync(cancellationToken);
        return session is null ? NoContent() : Ok(session);
    }

    /// <summary>Одно занятие.</summary>
    [HttpGet("{id:int}")]
    public Task<StudySessionDto> Get(int id, CancellationToken cancellationToken)
    {
        return sessions.GetAsync(id, cancellationToken);
    }

    /// <summary>Начать занятие: создаёт новую запись.</summary>
    [HttpPost]
    public async Task<ActionResult<StudySessionDto>> Create(
        [FromBody] StartSessionRequest? request,
        CancellationToken cancellationToken)
    {
        var session = await sessions.StartAsync(request ?? new StartSessionRequest(null, null), cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = session.Id }, session);
    }

    /// <summary>Завершить занятие: обновляет запись временем окончания.</summary>
    [HttpPut("{id:int}")]
    public Task<StudySessionDto> Update(int id, CancellationToken cancellationToken)
    {
        return sessions.FinishAsync(id, cancellationToken);
    }

    /// <summary>Удалить запись о занятии.</summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await sessions.RemoveAsync(id, cancellationToken);
        return NoContent();
    }
}
