using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using StudyTracker.Api.Application;
using StudyTracker.Api.Application.Contracts;
using StudyTracker.Api.Domain;
using StudyTracker.Api.Infrastructure;
using StudyTracker.Api.Tests.Fakes;

namespace StudyTracker.Api.Tests;

/// <summary>Вход и регистрация.</summary>
public class AuthServiceTests
{
    private const string Key = "Ключ для подписи токенов в тестах: не короче 32 символов";
    private static readonly DateTime Now = new(2026, 12, 17, 10, 0, 0, DateTimeKind.Utc);

    private readonly FakeTimeProvider clock = new(Now);
    private readonly InMemoryStore store = InMemoryStore.WithDemoData(Now);

    private AuthService CreateService()
    {
        return new AuthService(
            new InMemoryUserRepository(store),
            new TokenService(Options.Create(new JwtOptions { Key = Key }), clock),
            clock,
            new FakeCurrentUser(1));
    }

    [Fact]
    public async Task Register_SavesUserWithUserRole()
    {
        var result = await CreateService().RegisterAsync(new RegisterRequest(" Oleg ", "parol-123"), CancellationToken.None);

        // Логин приводится к нижнему регистру, а пароль сохраняется только в виде хеша.
        var user = Assert.Single(store.Users, user => user.Login == "oleg");
        Assert.Equal(user.Id, result.User.Id);
        Assert.Equal(Role.User, result.User.Role);
        Assert.True(PasswordHasher.Verify("parol-123", user.PasswordHash));
        Assert.False(string.IsNullOrEmpty(result.Token));
    }

    [Fact]
    public async Task Register_WithTakenLoginAndWrongPassword_ReportsPassword()
    {
        // Сначала проверяются данные формы и только затем — занятость логина.
        var error = await Assert.ThrowsAsync<ValidationException>(
            () => CreateService().RegisterAsync(new RegisterRequest("demo", "123"), CancellationToken.None));

        Assert.Contains("password", error.Errors.Keys);
    }

    [Fact]
    public async Task Register_WithTakenLogin_IgnoresCase()
    {
        await Assert.ThrowsAsync<ConflictException>(
            () => CreateService().RegisterAsync(new RegisterRequest("DEMO", "parol-123"), CancellationToken.None));
    }

    [Theory]
    [InlineData("", "Пароль — не меньше 6 символов")]
    [InlineData("12345", "Пароль — не меньше 6 символов")]
    public async Task Register_WithShortPassword_ThrowsValidation(string password, string message)
    {
        var error = await Assert.ThrowsAsync<ValidationException>(
            () => CreateService().RegisterAsync(new RegisterRequest("oleg", password), CancellationToken.None));

        Assert.Equal(message, Assert.Single(error.Errors["password"]));
    }

    [Theory]
    [InlineData("ab")]
    [InlineData("иван")]
    [InlineData("oleg!")]
    public async Task Register_WithWrongLogin_ThrowsValidation(string login)
    {
        var error = await Assert.ThrowsAsync<ValidationException>(
            () => CreateService().RegisterAsync(new RegisterRequest(login, "parol-123"), CancellationToken.None));

        Assert.Contains("login", error.Errors.Keys);
    }

    [Fact]
    public async Task Login_WithCorrectPassword_ReturnsToken()
    {
        var result = await CreateService().LoginAsync(new LoginRequest("demo", "demo123"), CancellationToken.None);

        Assert.Equal("demo", result.User.Login);
        Assert.False(string.IsNullOrEmpty(result.Token));
    }

    [Fact]
    public async Task Login_WithWrongPassword_ThrowsUnauthorized()
    {
        await Assert.ThrowsAsync<UnauthorizedException>(
            () => CreateService().LoginAsync(new LoginRequest("demo", "неверный"), CancellationToken.None));
    }

    [Fact]
    public async Task Login_WithUnknownLogin_ThrowsUnauthorized()
    {
        await Assert.ThrowsAsync<UnauthorizedException>(
            () => CreateService().LoginAsync(new LoginRequest("никто", "demo123"), CancellationToken.None));
    }

    [Fact]
    public async Task GetCurrentUser_ReturnsUserOfToken()
    {
        var user = await CreateService().GetCurrentUserAsync(CancellationToken.None);

        Assert.Equal("demo", user.Login);
        Assert.Equal(Role.User, user.Role);
    }
}
