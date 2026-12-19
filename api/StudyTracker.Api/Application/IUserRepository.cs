using StudyTracker.Api.Domain;

namespace StudyTracker.Api.Application;

/// <summary>Хранилище пользователей.</summary>
public interface IUserRepository
{
    /// <summary>Пользователь по логину. Логин не различает регистр.</summary>
    Task<User?> FindByLoginAsync(string login, CancellationToken cancellationToken);

    /// <summary>Пользователь по идентификатору.</summary>
    Task<User?> FindByIdAsync(int id, CancellationToken cancellationToken);

    /// <summary>Все пользователи — для администратора.</summary>
    Task<IReadOnlyList<User>> GetAllAsync(CancellationToken cancellationToken);

    /// <summary>Сохраняет нового пользователя с указанной ролью.</summary>
    Task AddAsync(User user, string role, CancellationToken cancellationToken);
}

/// <summary>Пользователь, от имени которого выполнен запрос. Берётся из токена входа.</summary>
public interface ICurrentUser
{
    int Id { get; }
}

/// <summary>Создаёт токен входа.</summary>
public interface ITokenService
{
    /// <summary>Токен для пользователя: приложение передаёт его в каждом запросе.</summary>
    string Create(User user);
}
