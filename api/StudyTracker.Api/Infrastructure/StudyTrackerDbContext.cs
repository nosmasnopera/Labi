using Microsoft.EntityFrameworkCore;
using StudyTracker.Api.Domain;

namespace StudyTracker.Api.Infrastructure;

/// <summary>
/// Контекст Entity Framework Core для занятий, записей плана и пользователей.
/// Имена таблиц и столбцов совпадают со схемой базы данных из папки api/db.
/// </summary>
public class StudyTrackerDbContext(DbContextOptions<StudyTrackerDbContext> options) : DbContext(options)
{
    public DbSet<StudySession> Sessions => Set<StudySession>();

    public DbSet<PlanEntry> PlanEntries => Set<PlanEntry>();

    public DbSet<User> Users => Set<User>();

    public DbSet<Role> Roles => Set<Role>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<StudySession>(entity =>
        {
            entity.ToTable("study_sessions");
            entity.HasKey(session => session.Id);
            entity.Property(session => session.Id).HasColumnName("id");
            entity.Property(session => session.UserId).HasColumnName("user_id");
            entity.Property(session => session.Note).HasColumnName("note");
            entity.Property(session => session.BookId).HasColumnName("book_id");
            entity.Property(session => session.StartedAt).HasColumnName("started_at");
            entity.Property(session => session.EndedAt).HasColumnName("ended_at");
        });

        model.Entity<PlanEntry>(entity =>
        {
            entity.ToTable("plan_entries");
            entity.HasKey(entry => entry.Id);
            entity.Property(entry => entry.Id).HasColumnName("id");
            entity.Property(entry => entry.UserId).HasColumnName("user_id");
            entity.Property(entry => entry.Date).HasColumnName("date");
            entity.Property(entry => entry.Text).HasColumnName("text");
        });

        model.Entity<Role>(entity =>
        {
            entity.ToTable("roles");
            entity.HasKey(role => role.Id);
            entity.Property(role => role.Id).HasColumnName("id");
            entity.Property(role => role.Name).HasColumnName("name");
        });

        model.Entity<User>(entity =>
        {
            entity.ToTable("users");
            entity.HasKey(user => user.Id);
            entity.Property(user => user.Id).HasColumnName("id");
            entity.Property(user => user.Login).HasColumnName("login");
            entity.Property(user => user.PasswordHash).HasColumnName("password_hash");
            entity.Property(user => user.RoleId).HasColumnName("role_id");
            entity.Property(user => user.CreatedAt).HasColumnName("created_at");
            entity.HasOne(user => user.Role).WithMany().HasForeignKey(user => user.RoleId);
        });
    }
}
