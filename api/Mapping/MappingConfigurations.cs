using Mapster;
using api.Entities;
using api.Contracts.Users;
using api.Contracts.Journals;
using api.Contracts.AI;
using api.Contracts.Exercises;

namespace api.Mapping;

public class MappingConfigurations : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        // User → UserResponse
        config.NewConfig<User, UserResponse>()
            .Map(dest => dest.Parameters,
                 src  => src.ParameterSnapshot != null ? src.ParameterSnapshot.ToParametersDictionary() : null)
            .Map(dest => dest.ParametersUpdatedAt,
                 src  => src.ParameterSnapshot != null ? (DateTime?)src.ParameterSnapshot.UpdatedAt : null)
            .Map(dest => dest.TotalJournalEntries, src => 0); // populated by service

        // JournalEntry → JournalSummaryResponse
        config.NewConfig<JournalEntry, JournalSummaryResponse>()
            .Map(dest => dest.Tags, src => src.Tags.ToArray());

        // MatchedItem → MatchedItemResponse
        config.NewConfig<MatchedItem, MatchedItemResponse>()
            .Map(dest => dest.Parameter, src => src.Parameter.ToLowerInvariant());

        // SuggestedExercise → SuggestedExerciseResponse
        config.NewConfig<SuggestedExercise, SuggestedExerciseResponse>()
            .Map(dest => dest.Parameter, src => src.Parameter.ToLowerInvariant())
            .Map(dest => dest.Level,     src => src.ScoreRange);

        // Exercise → ExerciseResponse
        config.NewConfig<Exercise, ExerciseResponse>()
            .Map(dest => dest.Parameter,
                 src  => src.ApplicableParameters.FirstOrDefault() ?? string.Empty)
            .Map(dest => dest.Level, src => src.Difficulty);
    }
}
