using StudyTracker.Api.Application;
using StudyTracker.Api.Domain;

namespace StudyTracker.Api.Tests.Fakes;

/// <summary>Хранилище пользователей в памяти — заменяет базу данных в тестах.</summary>
public class InMemoryUserRepository(InMemoryStore store) : IUserRepository
{
    public Task<User?> FindByLoginAsync(string login, CancellationToken cancellationToken)
    {
        return Task.FromResult(store.Users.FirstOrDefault(user => user.Login == login));
    }

    public Task<User?> FindByIdAsync(int id, CancellationToken cancellationToken)
    {
        return Task.FromResult(store.Users.FirstOrDefault(user => user.Id == id));
    }

    public Task<IReadOnlyList<User>> GetAllAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult<IReadOnlyList<User>>(store.Users.OrderBy(user => user.Id).ToList());
    }

    public Task AddAsync(User user, string role, CancellationToken cancellationToken)
    {
        var item = store.Roles.Single(item => item.Name == role);
        user.Role = item;
        user.RoleId = item.Id;
        user.Id = store.NextUserId++;
        store.Users.Add(user);
        return Task.CompletedTask;
    }
}
