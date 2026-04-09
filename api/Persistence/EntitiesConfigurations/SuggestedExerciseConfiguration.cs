using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using api.Entities;

namespace api.Persistence.EntitiesConfigurations;

public class SuggestedExerciseConfiguration : IEntityTypeConfiguration<SuggestedExercise>
{
    public void Configure(EntityTypeBuilder<SuggestedExercise> builder)
    {
        builder.HasKey(se => se.Id);
        builder.Property(se => se.Id).ValueGeneratedOnAdd();
        builder.Property(se => se.Parameter).IsRequired().HasMaxLength(10);
        builder.Property(se => se.ScoreRange).IsRequired().HasMaxLength(20);

        builder.HasOne(se => se.JournalEntry)
               .WithMany(j => j.SuggestedExercises)
               .HasForeignKey(se => se.JournalEntryId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(se => se.Exercise)
               .WithMany(x => x.Suggestions)
               .HasForeignKey(se => se.ExerciseId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}
