using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using StudyTracker.Api.Application;
using StudyTracker.Api.Domain;

namespace StudyTracker.Api.Infrastructure;

/// <summary>Параметры токенов входа. Задаются в разделе Jwt настроек приложения.</summary>
public record JwtOptions
{
    public const string SectionName = "Jwt";

    /// <summary>Секрет, которым подписывается каждый токен. Должен быть не короче 32 символов.</summary>
    public string Key { get; init; } = "";

    /// <summary>Кто выпускает токены.</summary>
    public string Issuer { get; init; } = "StudyTracker";

    /// <summary>Для кого выпускаются токены.</summary>
    public string Audience { get; init; } = "StudyTracker";

    /// <summary>Сколько дней действует токен.</summary>
    public int LifetimeDays { get; init; } = 7;
}

/// <summary>Выпускает токены входа (JWT): в токен записаны идентификатор, логин и роль пользователя.</summary>
public sealed class TokenService(IOptions<JwtOptions> options, TimeProvider clock) : ITokenService
{
    public string Create(User user)
    {
        var jwt = options.Value;
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim("login", user.Login),
            new Claim(ClaimTypes.Role, user.Role.Name)
        };

        var token = new JwtSecurityToken(
            issuer: jwt.Issuer,
            audience: jwt.Audience,
            claims: claims,
            expires: clock.GetUtcNow().UtcDateTime.AddDays(jwt.LifetimeDays),
            signingCredentials: new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
                SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
