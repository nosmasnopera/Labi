using Microsoft.EntityFrameworkCore;
using StudyTracker.Api.Application;
using StudyTracker.Api.Domain;

namespace StudyTracker.Api.Infrastructure;

/// <summary>Хранилище пользователей в PostgreSQL через Entity Framework Core.</summary>
public class UserRepository(StudyTrackerDbContext db) : IUserRepository
{
    public Task<User?> FindByLoginAsync(string login, CancellationToken cancellationToken)
    {
        return db.Users
            .Include(user => user.Role)
            .AsNoTracking()
            .FirstOrDefaultAsync(user => user.Login == login, cancellationToken);
    }

    public async Task<IReadOnlyList<User>> GetAllAsync(CancellationToken cancellationToken)
    {
        return await db.Users
            .Include(user => user.Role)
            .AsNoTracking()
            .OrderBy(user => user.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<User?> FindByIdAsync(int id, CancellationToken cancellationToken)
    {
        return db.Users
            .Include(user => user.Role)
            .AsNoTracking()
            .FirstOrDefaultAsync(user => user.Id == id, cancellationToken);
    }

    public async Task AddAsync(User user, string role, CancellationToken cancellationToken)
    {
        user.Role = await db.Roles.SingleAsync(item => item.Name == role, cancellationToken);
        db.Users.Add(user);
        await db.SaveChangesAsync(cancellationToken);
    }
}
