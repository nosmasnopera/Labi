using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudyTracker.Api.Application;
using StudyTracker.Api.Application.Contracts;
using StudyTracker.Api.Domain;

namespace StudyTracker.Api.Controllers;

/// <summary>Действия администратора: доступны только с ролью admin.</summary>
[Authorize(Roles = Role.Admin)]
[ApiController]
[Route("api/admin")]
public class AdminController(AdminService admin) : ControllerBase
{
    /// <summary>Все пользователи со статистикой занятий.</summary>
    [HttpGet("users")]
    public Task<IReadOnlyList<UserSummaryDto>> GetUsers(CancellationToken cancellationToken)
    {
        return admin.GetUsersAsync(cancellationToken);
    }
}
