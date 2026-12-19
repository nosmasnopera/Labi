using System.Globalization;
using System.Security.Claims;
using StudyTracker.Api.Application;

namespace StudyTracker.Api.Hosting;

/// <summary>Пользователь текущего запроса. Его идентификатор записан в токене входа.</summary>
public sealed class CurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    private ClaimsPrincipal Principal => accessor.HttpContext?.User
        ?? throw new InvalidOperationException("Нет текущего запроса");

    public int Id => int.Parse(Principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? "", CultureInfo.InvariantCulture);
}
