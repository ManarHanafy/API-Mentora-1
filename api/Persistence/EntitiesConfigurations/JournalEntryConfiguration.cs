using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using api.Entities;

namespace api.Persistence.EntitiesConfigurations;

public class JournalEntryConfiguration : IEntityTypeConfiguration<JournalEntry>
{
    public void Configure(EntityTypeBuilder<JournalEntry> builder)
    {
        builder.HasKey(j => j.Id);
        builder.Property(j => j.Id).ValueGeneratedOnAdd();
        builder.Property(j => j.Content).IsRequired();
        builder.Property(j => j.RiskLevel).IsRequired().HasMaxLength(50);
        builder.Property(j => j.Tags).HasConversion(
            v => string.Join(",", v),
            v => v.Length == 0
                 ? new List<string>()
                 : v.Split(",", StringSplitOptions.RemoveEmptyEntries).ToList(),
            new ValueComparer<List<string>>(
                (c1, c2) => c1!.SequenceEqual(c2!),
                c => c.Aggregate(0, (a, v) => HashCode.Combine(a, v.GetHashCode())),
                c => c.ToList()));

        builder.HasIndex(j => j.UserId);
        builder.HasIndex(j => j.CreatedAt);

        builder.HasOne(j => j.User)
               .WithMany(u => u.JournalEntries)
               .HasForeignKey(j => j.UserId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}
