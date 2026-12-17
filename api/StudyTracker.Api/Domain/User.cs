using System.Text.RegularExpressions;

namespace StudyTracker.Api.Domain;

/// <summary>Роль пользователя. Обычные пользователи видят только свои записи, администратор — всех пользователей.</summary>
public class Role
{
    public const string User = "user";
    public const string Admin = "admin";

    public int Id { get; set; }

    public string Name { get; set; } = null!;
}

/// <summary>Учётная запись пользователя.</summary>
public class User
{
    public const int MinLoginLength = 3;
    public const int MaxLoginLength = 32;
    public const int MinPasswordLength = 6;
    public const int MaxPasswordLength = 100;

    private static readonly Regex LoginPattern = new("^[a-z0-9_-]+$", RegexOptions.Compiled);

    public int Id { get; set; }

    /// <summary>Логин в нижнем регистре.</summary>
    public string Login { get; set; } = null!;

    /// <summary>Хеш пароля. Сам пароль нигде не хранится.</summary>
    public string PasswordHash { get; set; } = null!;

    public int RoleId { get; set; }

    public Role Role { get; set; } = null!;

    public DateTime CreatedAt { get; set; }

    /// <summary>Создаёт пользователя с проверкой логина и пароля. Вместо пароля сохраняется его хеш.</summary>
    public static User Create(string? login, string? password, DateTime now)
    {
        var errors = new FieldErrors();

        login = login?.Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(login)) errors.Add("login", "Введите логин");
        else if (login.Length < MinLoginLength || login.Length > MaxLoginLength)
            errors.Add("login", $"Логин — от {MinLoginLength} до {MaxLoginLength} символов");
        else if (!LoginPattern.IsMatch(login))
            errors.Add("login", "Логин: латинские буквы, цифры, знак «_» или «-»");

        if (string.IsNullOrEmpty(password) || password.Length < MinPasswordLength)
            errors.Add("password", $"Пароль — не меньше {MinPasswordLength} символов");
        else if (password.Length > MaxPasswordLength)
            errors.Add("password", $"Пароль — не длиннее {MaxPasswordLength} символов");

        errors.ThrowIfAny();

        return new User
        {
            Login = login!,
            PasswordHash = PasswordHasher.Hash(password!),
            CreatedAt = now
        };
    }
}
