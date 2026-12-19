using System.Globalization;
using System.Security.Cryptography;

namespace StudyTracker.Api.Domain;

/// <summary>
/// Хеш пароля по алгоритму PBKDF2 (SHA-256, 100 000 итераций) со случайной солью.
/// По хешу нельзя восстановить пароль — можно только проверить, подходит ли пароль.
/// </summary>
public static class PasswordHasher
{
    private const int Iterations = 100_000;
    private const int SaltLength = 16;
    private const int HashLength = 32;

    /// <summary>Вычисляет хеш пароля. Каждый раз с новой случайной солью.</summary>
    public static string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltLength);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, HashLength);
        return $"pbkdf2-sha256${Iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }

    /// <summary>Проверяет пароль по сохранённому хешу.</summary>
    public static bool Verify(string password, string hash)
    {
        // Хеш записан в виде: pbkdf2-sha256$итерации$соль$хеш.
        var parts = hash.Split('$');
        var salt = Convert.FromBase64String(parts[2]);
        var expected = Convert.FromBase64String(parts[3]);
        var iterations = int.Parse(parts[1], CultureInfo.InvariantCulture);

        var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, expected.Length);
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }
}
