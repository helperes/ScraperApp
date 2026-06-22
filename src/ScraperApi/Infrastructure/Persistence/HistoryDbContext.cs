using Microsoft.EntityFrameworkCore;

namespace ScraperApi.Infrastructure.Persistence;

/// <summary>
/// EF Core context for search history. Defaults to the in-memory provider for
/// zero-config running; swap the provider in Program.cs (e.g. UseSqlServer)
/// without changing any consumer because access goes through
/// <see cref="ISearchHistoryStore"/>.
/// </summary>
public sealed class HistoryDbContext : DbContext
{
    public HistoryDbContext(DbContextOptions<HistoryDbContext> options)
        : base(options)
    {
    }

    public DbSet<SolicitorSnapshot> Snapshots => Set<SolicitorSnapshot>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<SolicitorSnapshot>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => new { e.Location, e.NameKey });
            entity.HasIndex(e => e.CapturedAt);
            entity.Property(e => e.Location).IsRequired();
            entity.Property(e => e.NameKey).IsRequired();
            entity.Property(e => e.DisplayName).IsRequired();
        });
    }
}
