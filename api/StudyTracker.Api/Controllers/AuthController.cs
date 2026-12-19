using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StudyTracker.Api.Application;
using StudyTracker.Api.Application.Contracts;

namespace StudyTracker.Api.Controllers;

/// <summary>Вход в приложение и регистрация. Токен для этих действий не нужен.</summary>
[ApiController]
[Route("api/auth")]
public class AuthController(AuthService auth) : ControllerBase
{
    /// <summary>Войти: проверить логин и пароль и получить токен.</summary>
    [HttpPost("login")]
    public Task<AuthResultDto> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        return auth.LoginAsync(request, cancellationToken);
    }

    /// <summary>Зарегистрироваться и сразу войти.</summary>
    [HttpPost("register")]
    public async Task<ActionResult<AuthResultDto>> Register(
        [FromBody] RegisterRequest request,
        CancellationToken cancellationToken)
    {
        var result = await auth.RegisterAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Me), new { }, result);
    }

    /// <summary>Пользователь, чей токен передан в запросе.</summary>
    [Authorize]
    [HttpGet("me")]
    public Task<UserDto> Me(CancellationToken cancellationToken)
    {
        return auth.GetCurrentUserAsync(cancellationToken);
    }
}
