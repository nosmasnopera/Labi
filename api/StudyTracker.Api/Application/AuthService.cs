using StudyTracker.Api.Application.Contracts;
using StudyTracker.Api.Domain;

namespace StudyTracker.Api.Application;

/// <summary>Вход в приложение и регистрация.</summary>
public class AuthService(
    IUserRepository users,
    ITokenService tokens,
    TimeProvider clock,
    ICurrentUser user)
{
    /// <summary>Регистрирует нового пользователя с ролью обычного пользователя и сразу выполняет вход.</summary>
    public async Task<AuthResultDto> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
    {
        // Сначала проверяются данные формы и только затем — занятость логина.
        var account = User.Create(request.Login, request.Password, clock.GetUtcNow().UtcDateTime);
        if (await users.FindByLoginAsync(account.Login, cancellationToken) is not null)
            throw new ConflictException("Такой логин уже занят");

        await users.AddAsync(account, Role.User, cancellationToken);
        return new AuthResultDto(tokens.Create(account), UserDto.From(account));
    }

    /// <summary>Проверяет логин и пароль и выдаёт токен.</summary>
    public async Task<AuthResultDto> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var user = await users.FindByLoginAsync(NormalizeLogin(request.Login), cancellationToken);
        // При неверном логине и при неверном пароле ответ один и тот же.
        if (user is null || !PasswordHasher.Verify(request.Password ?? "", user.PasswordHash))
            throw new UnauthorizedException("Неверный логин или пароль");

        return new AuthResultDto(tokens.Create(user), UserDto.From(user));
    }

    /// <summary>Пользователь, чей токен передан в запросе.</summary>
    public async Task<UserDto> GetCurrentUserAsync(CancellationToken cancellationToken)
    {
        var current = await users.FindByIdAsync(user.Id, cancellationToken)
            ?? throw new UnauthorizedException("Пользователь не найден");
        return UserDto.From(current);
    }

    private static string NormalizeLogin(string? login) => login?.Trim().ToLowerInvariant() ?? "";
}
