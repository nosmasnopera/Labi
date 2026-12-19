using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Microsoft.IdentityModel.Tokens;
using StudyTracker.Api.Domain;
using StudyTracker.Api.Infrastructure;

namespace StudyTracker.Api.Tests;

/// <summary>Хеш пароля и токен входа.</summary>
public class PasswordAndTokenTests
{
    private const string Key = "Ключ для подписи токенов в тестах: не короче 32 символов";
    private static readonly DateTime Now = new(2026, 12, 17, 10, 0, 0, DateTimeKind.Utc);

    private readonly JwtOptions options = new() { Key = Key };

    [Fact]
    public void Hash_IsDifferentForSamePassword()
    {
        // Соль случайная, поэтому одинаковые пароли дают разные хеши.
        var first = PasswordHasher.Hash("parol-123");
        var second = PasswordHasher.Hash("parol-123");

        Assert.NotEqual(first, second);
        Assert.DoesNotContain("parol-123", first);
    }

    [Theory]
    [InlineData("demo123", "pbkdf2-sha256$100000$7VvdehKUYZArpZp4J6fseQ==$HhvP4FRg7lHEhBG9YsEwNJM5T/MkWzhsg+7yL+Koli8=")]
    [InlineData("admin123", "pbkdf2-sha256$100000$w1WiEQwoZ4n9bRpTFwCSrA==$CPJCc3vEVzgiHzFypMkVdWpoEtdMOdXD78bzYCy96fc=")]
    public void Verify_AcceptsHashFromInitialData(string password, string hash)
    {
        Assert.True(PasswordHasher.Verify(password, hash));
        Assert.False(PasswordHasher.Verify("другой пароль", hash));
    }

    [Fact]
    public void Verify_AcceptsOnlyCorrectPassword()
    {
        var hash = PasswordHasher.Hash("parol-123");

        Assert.True(PasswordHasher.Verify("parol-123", hash));
        Assert.False(PasswordHasher.Verify("parol-124", hash));
    }

    [Fact]
    public void Token_ContainsUserAndIsSigned()
    {
        var clock = new FakeTimeProvider(Now);
        var service = new TokenService(Options.Create(options), clock);
        var user = new User { Id = 7, Login = "oleg", Role = new Role { Name = Role.Admin } };

        var principal = Validate(service.Create(user));

        Assert.Equal("7", principal.FindFirst(ClaimTypes.NameIdentifier)!.Value);
        Assert.Equal("oleg", principal.FindFirst("login")!.Value);
        Assert.Equal(Role.Admin, principal.FindFirst(ClaimTypes.Role)!.Value);
    }

    // Проверяет подпись токена тем же ключом, каким приложение проверяет токены в запросах.
    private ClaimsPrincipal Validate(string token)
    {
        var parameters = new TokenValidationParameters
        {
            ValidateIssuer = false,
            ValidateAudience = false,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.Key))
        };
        return new JwtSecurityTokenHandler().ValidateToken(token, parameters, out _);
    }
}
