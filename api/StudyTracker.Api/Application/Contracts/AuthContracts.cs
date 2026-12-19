using StudyTracker.Api.Domain;

namespace StudyTracker.Api.Application.Contracts;

/// <summary>Данные для входа.</summary>
public record LoginRequest(string? Login, string? Password);

/// <summary>Данные для регистрации.</summary>
public record RegisterRequest(string? Login, string? Password);

/// <summary>Пользователь в ответе API.</summary>
public record UserDto(int Id, string Login, string Role)
{
    public static UserDto From(User user) => new(user.Id, user.Login, user.Role.Name);
}

/// <summary>Ответ на вход и регистрацию: токен и сведения о пользователе.</summary>
public record AuthResultDto(string Token, UserDto User);

/// <summary>Пользователь со статистикой занятий — для администратора.</summary>
public record UserSummaryDto(
    int Id,
    string Login,
    string Role,
    DateTime RegisteredAt,
    long TotalSeconds,
    int FinishedCount);
