using Microsoft.EntityFrameworkCore;
using StudyTracker.Api.Domain;

namespace StudyTracker.Api.Infrastructure;

/// <summary>
/// Контекст Entity Framework Core для занятий и записей плана.
/// Имена таблиц и столбцов совпадают со схемой базы данных из api/db/01-schema.sql.
/// </summary>
public class StudyTrackerDbContext(DbContextOptions<StudyTrackerDbContext> options) : DbContext(options)
{
    public DbSet<StudySession> Sessions => Set<StudySession>();

    public DbSet<PlanEntry> PlanEntries => Set<PlanEntry>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<StudySession>(entity =>
        {
            entity.ToTable("study_sessions");
            entity.HasKey(session => session.Id);
            entity.Property(session => session.Id).HasColumnName("id");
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
            entity.Property(entry => entry.Date).HasColumnName("date");
            entity.Property(entry => entry.Text).HasColumnName("text");
        });
    }
}
