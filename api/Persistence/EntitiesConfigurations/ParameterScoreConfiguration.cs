using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using api.Entities;

namespace api.Persistence.EntitiesConfigurations;

public class ParameterScoreConfiguration : IEntityTypeConfiguration<ParameterScore>
{
    public void Configure(EntityTypeBuilder<ParameterScore> builder)
    {
        builder.HasKey(ps => ps.Id);
        builder.Property(ps => ps.Id).ValueGeneratedOnAdd();
        builder.Property(ps => ps.Parameter).IsRequired().HasMaxLength(10);

        builder.HasOne(ps => ps.JournalEntry)
               .WithMany(j => j.ParameterScores)
               .HasForeignKey(ps => ps.JournalEntryId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}
