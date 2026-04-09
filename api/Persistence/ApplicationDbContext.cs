using System.Reflection;
using Microsoft.EntityFrameworkCore;
using api.Entities;

namespace api.Persistence;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
{
    public DbSet<User>                  Users                  { get; set; } = null!;
    public DbSet<JournalEntry>          JournalEntries         { get; set; } = null!;
    public DbSet<MatchedItem>           MatchedItems           { get; set; } = null!;
    public DbSet<ParameterScore>        ParameterScores        { get; set; } = null!;
    public DbSet<Exercise>              Exercises              { get; set; } = null!;
    public DbSet<SuggestedExercise>     SuggestedExercises     { get; set; } = null!;
    public DbSet<UserParameterSnapshot> UserParameterSnapshots { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
        base.OnModelCreating(modelBuilder);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        foreach (var entry in ChangeTracker.Entries<AuditableEntity>())
        {
            if (entry.State == EntityState.Added)
                entry.Entity.CreatedAt = DateTime.UtcNow;

            if (entry.State == EntityState.Modified)
                entry.Entity.UpdatedAt = DateTime.UtcNow;
        }

        return base.SaveChangesAsync(cancellationToken);
    }
}
